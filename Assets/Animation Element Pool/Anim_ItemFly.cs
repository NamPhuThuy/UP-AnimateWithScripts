/*
Github: https://github.com/NamPhuThuy/UP-AnimateWithScripts
*/

using System;
using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace NamPhuThuy.AnimateWithScripts
{
    public class Anim_ItemFly : AnimationBase
    {
        // Number of sampled points on each item's flight path (enough for a smooth swerve curve)
        private const int PATH_POINT_COUNT = 12;
        private const float INITIAL_DELAY = 0.2f;
        private const float BOUNCE_MIN = 100f;
        private const float BOUNCE_MAX = 200f;
        private const float SCALE_MIN = 0.8f;
        private const float SCALE_MAX = 1.2f;
        private const float SIZE_RANDOM_MIN = 1.1f;
        private const float SIZE_RANDOM_MAX = 1.3f;
        private const string NUMBER_FORMAT = "{0}";

        [Header("Stats")]
        [SerializeField] private Vector3 targetPosition;
        [SerializeField] private int addValue;
        [SerializeField] private int prevValue;
        [Tooltip("Total duration from first spawn until last item lands")]
        [SerializeField] private float totalVfxDuration = 1.6f;
        [SerializeField] private float bounceDuration = 0.3f;
        [SerializeField] private float pathDuration = 0.4f;

        [Header("Swerve Path")]
        [Tooltip("Smallest angle (degrees) between an item's first flight direction and the straight line to the target")]
        [SerializeField] private float minSwerveAngle = 35f;
        [Tooltip("Largest angle (degrees) between an item's first flight direction and the straight line to the target")]
        [SerializeField] private float maxSwerveAngle = 45f;
        [Tooltip("Length of the first, off-target leg, as a part of the start-target distance")]
        [SerializeField] private float swerveLegRatio = 0.45f;
        [Tooltip("Length of the final straight approach to the target, as a part of the start-target distance")]
        [SerializeField] private float approachRatio = 0.25f;

        [SerializeField] private ItemFlyArgs currentArgs;

        [Header("Native Components")]
        [SerializeField] private GameObject itemContainer;
        [SerializeField] private TextMeshProUGUI fakeResourceText;
        [SerializeField] private GameObject itemPrefab;
        [SerializeField] private List<RectTransform> itemList;

        [Header("External Components")]
        [SerializeField] private Sprite itemSprite;
        [SerializeField] private TextMeshProUGUI realResourceText;
        [SerializeField] private Transform targetInteractTransform;
        
       
        [SerializeField] private RectTransform rippleFxCointainer;
        [SerializeField] private ParticleSystem rippleFx;
        
       

        #region Private Fields

        #region Target Punch Scale Management

        private static readonly Dictionary<Transform, Vector3> s_OriginalScales = new();
        private static readonly Dictionary<Transform, float> s_LastPunchTime = new();
        private const float PUNCH_THROTTLE_INTERVAL = 0.05f;
        private const float PUNCH_SCALE_MULTIPLIER = 0.15f;
        private const float PUNCH_DURATION = 0.25f;

        #endregion

        private readonly int _initialPoolSize = 8;
        private int _activeItemCount;
        private int _unitValue;
        private int _remainingItems;
        private float _spawnStepDelay;
        private readonly List<Vector3[]> _pathBuffers = new();
        private readonly List<float[]> _lengthBuffers = new();
        private readonly List<Image> _itemImages = new();
        
        private bool IsHaveRealText => realResourceText != null;
        
        #endregion

        #region MonoBehaviour Callbacks

        private void Awake()
        {
            CreatePool();
        }

        #endregion

        #region Override Methods

        public override void Play<T>(T args)
        {
            if (args is ItemFlyArgs itemFlyArgs)
            {
                gameObject.SetActive(true); // first activation runs Awake, which builds the item pool
                // Stop the previous flight first, while its text and items are still the current ones
                StopFlight();
                currentArgs = itemFlyArgs;
                isPlaying = true;
                SetValues();
                PlayAnim();
            }
            else
            {
                throw new ArgumentException("Invalid argument type for Anim_ItemFly");
            }
        }

        /// <summary>Ends at once: items stop and hide, the real text comes back with the final value. OnComplete is not called.</summary>
        public override void EndFast()
        {
            ResetValues();
            base.EndFast();
        }

        #endregion

        #region Set up

        protected override void SetValues()
        {
            // COMPONENTS
            // targetText is optional: without it (or without a TextMeshProUGUI on it) the fake/real text swap is off
            realResourceText = currentArgs.targetText ? currentArgs.targetText.GetComponent<TextMeshProUGUI>() : null;
            targetInteractTransform = currentArgs.targetInteractTransform ? currentArgs.targetInteractTransform : null;
            itemSprite = currentArgs.itemSprite ?? itemSprite;

            Transform target = currentArgs.targetInteractTransform ? currentArgs.targetInteractTransform : currentArgs.targetText;
            if (!target)
            {
                throw new ArgumentException("ItemFlyArgs needs targetInteractTransform or targetText: the items fly to it");
            }
            targetPosition = GetCenterWorld(target);
            
            // VALUES
            addValue = currentArgs.addValue;
            prevValue = currentArgs.prevValue;

            if (!Mathf.Approximately(currentArgs.delayBetweenItems, 0))
            {
                pathDuration = currentArgs.delayBetweenItems;
            }
            
            int targetAmount = currentArgs.itemAmount > 0 ? currentArgs.itemAmount : _initialPoolSize;
            int maxAllowed = currentArgs.itemAmount > 0 ? Mathf.Min(_initialPoolSize, currentArgs.itemAmount) : _initialPoolSize;

            if (addValue > 0 && addValue < maxAllowed)
            {
                _activeItemCount = addValue;
            }
            else
            {
                _activeItemCount = Mathf.Max(1, targetAmount);
            }

            _remainingItems = _activeItemCount;
            _unitValue = _activeItemCount > 0 ? addValue / _activeItemCount : 0;
            
            // Compute per-index delay so last item finishes at totalVfxDuration, clamped to normal step delay for low item counts
            float spacingBudget = Mathf.Max(0f, totalVfxDuration - INITIAL_DELAY - bounceDuration - pathDuration);
            float maxStepDelay = (_initialPoolSize > 1) ? spacingBudget / (_initialPoolSize - 1) : 0.1f;
            _spawnStepDelay = (_activeItemCount > 1) ? Mathf.Min(spacingBudget / (_activeItemCount - 1), maxStepDelay) : 0f;
            
            transform.position = currentArgs.startPosition;
            
            EnsurePool(_activeItemCount);
        }

        protected override void ResetValues()
        {
            StopFlight();
            isPlaying = false;
        }

        /// <summary>
        /// Stops every item sequence of the current flight and hides the items. If the fake text is shown,
        /// the real text comes back with the final value (prevValue + addValue).
        /// </summary>
        private void StopFlight()
        {
            KillTweens();
            for (int i = 0; i < itemList.Count; i++)
            {
                Tween.StopAll(onTarget: itemList[i]);
                itemList[i].gameObject.SetActive(false);
            }

            if (IsHaveRealText && fakeResourceText.gameObject.activeSelf)
            {
                ShowRealText();
            }
        }

        private void ShowRealText()
        {
            realResourceText.gameObject.SetActive(true);
            fakeResourceText.gameObject.SetActive(false);
            fakeResourceText.transform.SetParent(transform);
            realResourceText.SetText(NUMBER_FORMAT, prevValue + addValue);
        }

        /// <summary>Centre of the target: the rect centre for a RectTransform (whatever its pivot), else its position.</summary>
        private static Vector3 GetCenterWorld(Transform target)
        {
            if (target is RectTransform rect)
            {
                return rect.TransformPoint(rect.rect.center);
            }
            return target.position;
        }

        private void CreatePool()
        {
            itemList = new List<RectTransform>(_initialPoolSize);
            _pathBuffers.Capacity = _initialPoolSize;
            _lengthBuffers.Capacity = _initialPoolSize;
            _itemImages.Capacity = _initialPoolSize;
            EnsurePool(_initialPoolSize);
        }

        private void EnsurePool(int required)
        {
            while (itemList.Count < required)
            {
                var item = Instantiate(itemPrefab, transform.position, Quaternion.identity).GetComponent<RectTransform>();
                item.SetParent(itemContainer.transform, true);
                var image = item.GetComponent<Image>();
                image.SetNativeSize();
                item.gameObject.SetActive(false);
                itemList.Add(item);
                _itemImages.Add(image);
            }

            while (_itemImages.Count < itemList.Count)
            {
                _itemImages.Add(itemList[_itemImages.Count].GetComponent<Image>());
            }

            while (_pathBuffers.Count < itemList.Count)
            {
                _pathBuffers.Add(new Vector3[PATH_POINT_COUNT]);
                _lengthBuffers.Add(new float[CatmullRomPathHelper.GetLengthTableSize(PATH_POINT_COUNT)]);
            }
        }

        #endregion

        private void PlayAnim()
        {
            int itemSizeX = (int)itemSprite.rect.width;

            for (int i = 0; i < _activeItemCount; i++)
            {
                SetupRewardItem(i, itemSizeX);
            }
        }

        private void SetupRewardItem(int index, int itemSizeX)
        {
            var reward = itemList[index];
            var image = _itemImages[index];

            reward.gameObject.SetActive(true);
            image.sprite = itemSprite;
            image.SetNativeSize();
            reward.sizeDelta *= Random.Range(SIZE_RANDOM_MIN, SIZE_RANDOM_MAX);
            image.color = Color.white;
            
            reward.localPosition = new Vector3(Random.Range(-2 * itemSizeX, 2 * itemSizeX), Random.Range(-2 * itemSizeX, 2 * itemSizeX));
            reward.localScale = Vector3.zero;

            float randomScale = Random.Range(SCALE_MIN, SCALE_MAX);

            var sequence = Sequence.Create();
            sequence.Chain(Tween.Scale(reward, randomScale * 1.2f, 0.3f, Ease.InOutSine));
            sequence.Chain(Tween.Scale(reward, randomScale, 0.2f, Ease.InOutSine));
            tweens.Add(sequence);

            if (index == _activeItemCount - 1)
            {
                sequence.OnComplete(OnAllCoinsSpawned, warnIfTargetDestroyed: false);
            }
        }

        private void OnAllCoinsSpawned()
        {
            AutoFindResourceDisplay();

            if (IsHaveRealText)
            {
                realResourceText.gameObject.SetActive(false);
                fakeResourceText.gameObject.SetActive(true);
                fakeResourceText.SetText(NUMBER_FORMAT, prevValue);
            }

            for (int i = 0; i < _activeItemCount; i++)
            {
                AnimateRewardItem(i);
            }
        }

        /// <summary>
        /// Moves one item: a short bounce down, then the flight to the target, which first heads
        /// 35-45 degrees off the target and then turns onto it.
        /// </summary>
        private void AnimateRewardItem(int index)
        {
            var reward = itemList[index];
            var randomBouncePosition = reward.localPosition - new Vector3(0, Random.Range(BOUNCE_MIN, BOUNCE_MAX), 0);

            // The flight starts where the bounce ends, so the path does not go back up to the spawn point
            var startPosition = reward.parent.TransformPoint(randomBouncePosition);

            // First heads 35-45 degrees off the target (left or right, in the canvas plane), then turns onto the target
            var path = _pathBuffers[index];
            float swerveAngle = BezierCurveHelper.GetRandomSideAngle(minSwerveAngle, maxSwerveAngle);
            BezierCurveHelper.FillSwervePath(startPosition, targetPosition, itemContainer.transform.forward,
                swerveAngle, swerveLegRatio, approachRatio, path);

            var lengths = _lengthBuffers[index];
            CatmullRomPathHelper.FillLengthTable(startPosition, path, lengths);

            var seq = Sequence.Create();
            
            // Delay between items is dynamically spaced to keep total time constant:
            float delay = INITIAL_DELAY + _spawnStepDelay * index;
            
            seq.ChainDelay(delay);
            seq.Chain(Tween.LocalPosition(reward, randomBouncePosition, 0.3f, Ease.InOutSine));
            seq.Chain(Tween.Custom(reward, 0f, 1f, pathDuration,
                (item, percent) => item.position = CatmullRomPathHelper.Evaluate(startPosition, path, lengths, percent),
                Ease.InOutSine));
            tweens.Add(seq);
            seq.OnComplete(() =>
            {
                _remainingItems--;
                // DebugLogger.Log(message:$"remain Items: {_remainingItems}");
                
                // Animate the last item
                if (_remainingItems <= 0)
                {
                    if (IsHaveRealText)
                    {
                        ShowRealText();
                    }
                    
                    try 
                    {
                        currentArgs.OnComplete?.Invoke();
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Error in OnComplete callback: {ex.Message}\n{ex.StackTrace}");
                    }
                    
                    Recycle();
                }

                // DebugLogger.Log(message: $"About trigger some effects");
                
                try 
                {
                    currentArgs.OnItemInteract?.Invoke(); // This will add the methods in events into the call-stack
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error in OnItemInteract callback: {ex.Message}\n{ex.StackTrace}");
                }
                
                // DebugLogger.Log(message: $"About trigger some effects 2");
                ApllyPunchEffect();
                
                UpdateFakeResourceText();

                reward.gameObject.SetActive(false);
            }, warnIfTargetDestroyed: false);
            
        }

        private void UpdateFakeResourceText()
        {
            // DebugLogger.Log();
            if (IsHaveRealText)
            {
                // DebugLogger.Log(message:$"Update fake text: {prevValue + addValue - _remainingItems * _unitValue}");
                fakeResourceText.SetText(NUMBER_FORMAT, prevValue + addValue - _remainingItems * _unitValue);
            }
        }

        private void ApllyPunchEffect()
        {
            // DebugLogger.Log();
            if (targetInteractTransform == null) return;

            float now = Time.time;
            if (s_LastPunchTime.TryGetValue(targetInteractTransform, out float lastTime) && (now - lastTime) < PUNCH_THROTTLE_INTERVAL)
            {
                return;
            }
            s_LastPunchTime[targetInteractTransform] = now;

            if (!s_OriginalScales.TryGetValue(targetInteractTransform, out Vector3 baseScale))
            {
                baseScale = targetInteractTransform.localScale;
                s_OriginalScales[targetInteractTransform] = baseScale;
            }

            Tween.StopAll(onTarget: targetInteractTransform);
            targetInteractTransform.localScale = baseScale;

            TweenHelper.PunchScaleOnce(targetInteractTransform, baseScale, baseScale * PUNCH_SCALE_MULTIPLIER, PUNCH_DURATION)
                .OnComplete(() =>
                {
                    if (targetInteractTransform != null)
                    {
                        targetInteractTransform.localScale = baseScale;
                        s_OriginalScales.Remove(targetInteractTransform);
                        s_LastPunchTime.Remove(targetInteractTransform);
                    }
                }, warnIfTargetDestroyed: false);
        }

        private void AutoFindResourceDisplay()
        {
            if (!IsHaveRealText) return;
    
            fakeResourceText.CopyProperties(realResourceText);
            fakeResourceText.transform.SetParent(realResourceText.transform.parent);
            fakeResourceText.rectTransform.localPosition = realResourceText.rectTransform.localPosition;
            fakeResourceText.rectTransform.sizeDelta = realResourceText.rectTransform.sizeDelta;
            fakeResourceText.transform.localScale = realResourceText.transform.localScale;
        }
    }
}