using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using Random = UnityEngine.Random;

namespace NamPhuThuy.AnimateWithScripts
{
    /// <summary>
    /// World-space variant of Anim_ItemFly.
    /// Spawns SpriteRenderer items that scatter, then fly along 3D Bezier arcs to a target.
    /// Supports camera billboard, target punch, and per-item arrival callbacks.
    /// </summary>
    public class Anim_ItemFly_WS : AnimationBase
    {
        #region Constants

        private const int DEFAULT_POOL_SIZE = 8;
        // Number of sampled points on each item's flight path (enough for a smooth swerve curve)
        private const int PATH_POINT_COUNT = 12;
        // Scales t*t*(1-t)*(1-t) so the arc lift peaks at exactly arcHeight in the middle of the flight
        private const float ARC_LIFT_PEAK_SCALE = 16f;
        private const float INITIAL_DELAY = 0.2f;
        private const float SCATTER_MIN = 0.8f;
        private const float SCATTER_MAX = 1.2f;
        private const float SCALE_MIN = 0.8f;
        private const float SCALE_MAX = 1.2f;
        private const float PUNCH_SCALE_MULTIPLIER = 0.15f;
        private const float PUNCH_DURATION = 0.25f;
        private const float PUNCH_THROTTLE_INTERVAL = 0.05f;

        #endregion

        #region Serializable Fields

        [Header("Stats")]
        [SerializeField] private float totalVfxDuration = 1.6f;
        [SerializeField] private float bounceDuration = 0.3f;
        [SerializeField] private float pathDuration = 0.4f;
        [SerializeField] private float scatterRadius = 1.0f;
        [SerializeField] private float arcHeight = 1.5f;

        [Header("Swerve Path")]
        [Tooltip("Smallest angle (degrees) between an item's first flight direction and the straight line to the target")]
        [SerializeField] private float minSwerveAngle = 35f;
        [Tooltip("Largest angle (degrees) between an item's first flight direction and the straight line to the target")]
        [SerializeField] private float maxSwerveAngle = 45f;
        [Tooltip("Length of the first, off-target leg, as a part of the start-target distance")]
        [SerializeField] private float swerveLegRatio = 0.45f;
        [Tooltip("Length of the final straight approach to the target, as a part of the start-target distance")]
        [SerializeField] private float approachRatio = 0.25f;

        [Header("Components")]
        [SerializeField] private GameObject itemPrefab; // must have SpriteRenderer

        [Header("Flags")]
        [SerializeField] private bool faceCamera = true;

        #endregion

        #region Private Fields

        private ItemFlyWSArgs _currentArgs;
        private Camera _mainCamera;
        private Transform _transform;

        private readonly List<Transform> _itemPool = new();
        private readonly List<SpriteRenderer> _itemRenderers = new();
        private readonly List<Vector3[]> _pathBuffers = new();
        private readonly List<float[]> _lengthBuffers = new();

        private int _activeItemCount;
        private int _remainingItems;
        private float _spawnStepDelay;

        // Target punch management (static to share across instances)
        private static readonly Dictionary<Transform, Vector3> s_OriginalScales = new();
        private static readonly Dictionary<Transform, float> s_LastPunchTime = new();

        #endregion

        #region MonoBehaviour Callbacks

        private void Awake()
        {
            _transform = transform;
            _mainCamera = Camera.main;
            EnsurePool(DEFAULT_POOL_SIZE);
        }

        private void LateUpdate()
        {
            if (!isPlaying) return;

            bool shouldBillboard = _currentArgs.faceCamera || faceCamera;
            if (!shouldBillboard) return;

            Camera cam = _currentArgs.customCamera ? _currentArgs.customCamera : GetCamera();
            if (!cam) return;

            Quaternion camRot = cam.transform.rotation;
            for (int i = 0; i < _activeItemCount; i++)
            {
                if (_itemPool[i].gameObject.activeSelf)
                {
                    _itemPool[i].rotation = camRot;
                }
            }
        }

        private void OnDisable()
        {
            KillTweens();
        }

        #endregion

        #region Override Methods

        public override void Play<T>(T args)
        {
            if (args is ItemFlyWSArgs wsArgs)
            {
                _currentArgs = wsArgs;
                gameObject.SetActive(true);
                isPlaying = true;
                HandleSpamClick();
                SetValues();
                PlayAnim();
            }
            else
            {
                throw new ArgumentException("Invalid argument type for Anim_ItemFly_WS");
            }
        }

        public void HandleSpamClick()
        {
            KillTweens();
            KillAutoReturn();
            for (int i = 0; i < _itemPool.Count; i++)
            {
                Tween.StopAll(onTarget: _itemPool[i]);
                _itemPool[i].gameObject.SetActive(false);
            }
        }

        protected override void SetValues()
        {
            _activeItemCount = Mathf.Max(1, _currentArgs.itemAmount > 0 ? _currentArgs.itemAmount : DEFAULT_POOL_SIZE);
            _remainingItems = _activeItemCount;

            float totalDur = _currentArgs.totalDuration > 0f ? _currentArgs.totalDuration : totalVfxDuration;
            float flightDur = _currentArgs.pathDuration > 0f ? _currentArgs.pathDuration : pathDuration;

            float spacingBudget = Mathf.Max(0f, totalDur - INITIAL_DELAY - bounceDuration - flightDur);
            _spawnStepDelay = (_activeItemCount > 1) ? spacingBudget / (_activeItemCount - 1) : 0f;

            _transform.position = _currentArgs.startWorldPosition;

            EnsurePool(_activeItemCount);

            float scatter = _currentArgs.scatterRadius > 0f ? _currentArgs.scatterRadius : scatterRadius;
            float baseScale = !Mathf.Approximately(_currentArgs.itemScale, 0f) ? _currentArgs.itemScale : 1f;

            for (int i = 0; i < _activeItemCount; i++)
            {
                var item = _itemPool[i];
                var sr = _itemRenderers[i];

                sr.sprite = _currentArgs.itemSprite;
                sr.color = Color.white;

                // Random scatter offset around start position
                Vector3 offset = new Vector3(
                    Random.Range(-scatter, scatter) * Random.Range(SCATTER_MIN, SCATTER_MAX),
                    Random.Range(-scatter, scatter) * Random.Range(SCATTER_MIN, SCATTER_MAX),
                    Random.Range(-scatter * 0.5f, scatter * 0.5f)
                );
                item.position = _currentArgs.startWorldPosition + offset;
                item.localScale = Vector3.zero;
            }
        }

        protected override void ResetValues()
        {
            isPlaying = false;
            KillTweens();
            for (int i = 0; i < _itemPool.Count; i++)
            {
                Tween.StopAll(onTarget: _itemPool[i]);
                _itemPool[i].gameObject.SetActive(false);
                _itemPool[i].localScale = Vector3.one;
            }
            gameObject.SetActive(false);
        }

        #endregion

        #region Pool Management

        private void EnsurePool(int required)
        {
            while (_itemPool.Count < required)
            {
                var go = Instantiate(itemPrefab, _transform);
                go.SetActive(false);
                var t = go.transform;
                _itemPool.Add(t);
                _itemRenderers.Add(go.GetComponent<SpriteRenderer>());
                _pathBuffers.Add(new Vector3[PATH_POINT_COUNT]);
                _lengthBuffers.Add(new float[CatmullRomPathHelper.GetLengthTableSize(PATH_POINT_COUNT)]);
            }
        }

        #endregion

        #region Animation Flow

        private void PlayAnim()
        {
            float baseScale = !Mathf.Approximately(_currentArgs.itemScale, 0f) ? _currentArgs.itemScale : 1f;

            for (int i = 0; i < _activeItemCount; i++)
            {
                SetupSpawnItem(i, baseScale);
            }
        }

        private void SetupSpawnItem(int index, float baseScale)
        {
            var item = _itemPool[index];
            item.gameObject.SetActive(true);

            float randomScale = Random.Range(SCALE_MIN, SCALE_MAX) * baseScale;

            // Pop-in animation
            var seq = Sequence.Create();
            seq.Chain(Tween.Scale(item, randomScale * 1.2f, 0.3f, Ease.InOutSine));
            seq.Chain(Tween.Scale(item, randomScale, 0.2f, Ease.InOutSine));
            tweens.Add(seq);

            if (index == _activeItemCount - 1)
            {
                seq.OnComplete(OnAllItemsSpawned, warnIfTargetDestroyed: false);
            }
        }

        private void OnAllItemsSpawned()
        {
            float flightDur = _currentArgs.pathDuration > 0f ? _currentArgs.pathDuration : pathDuration;
            float height = _currentArgs.arcHeight > 0f ? _currentArgs.arcHeight : arcHeight;

            for (int i = 0; i < _activeItemCount; i++)
            {
                AnimateFlightItem(i, flightDur, height);
            }
        }

        private void AnimateFlightItem(int index, float flightDur, float height)
        {
            var item = _itemPool[index];
            Vector3 startPos = item.position;
            Vector3 endPos = _currentArgs.targetTransform
                ? _currentArgs.targetTransform.position
                : _currentArgs.targetWorldPosition;

            // Swerve path: first 35-45 degrees off the target, then onto it
            var path = _pathBuffers[index];
            FillCurvePath3D(startPos, endPos, height, path);
            var lengths = _lengthBuffers[index];
            CatmullRomPathHelper.FillLengthTable(startPos, path, lengths);

            float delay = INITIAL_DELAY + _spawnStepDelay * index;

            var seq = Sequence.Create();
            seq.ChainDelay(delay);
            seq.Chain(Tween.Custom(item, 0f, 1f, flightDur,
                (flyingItem, percent) => flyingItem.position = CatmullRomPathHelper.Evaluate(startPos, path, lengths, percent),
                Ease.InOutSine));
            seq.OnComplete(() => OnItemArrived(item), warnIfTargetDestroyed: false);
            tweens.Add(seq);
        }

        private void OnItemArrived(Transform item)
        {
            item.gameObject.SetActive(false);
            _remainingItems--;

            // Per-item callback
            try
            {
                _currentArgs.OnItemArrive?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error in OnItemArrive callback: {ex.Message}\n{ex.StackTrace}");
            }

            // Punch target
            if (_currentArgs.punchTarget && _currentArgs.targetTransform)
            {
                ApplyPunchEffect(_currentArgs.targetTransform);
            }

            // Last item
            if (_remainingItems <= 0)
            {
                try
                {
                    _currentArgs.OnComplete?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error in OnComplete callback: {ex.Message}\n{ex.StackTrace}");
                }

                ResetValues();
                Recycle();
            }
        }

        #endregion

        #region Curve Generation

        /// <summary>
        /// Fills the flight path of one item: it first heads 35-45 degrees off the straight line to the target
        /// (left or right as seen by the camera), then turns and flies straight at the target.
        /// The arc lift rises and falls smoothly, so it changes neither the first nor the last direction.
        /// </summary>
        /// <param name="start">Position the item flies from.</param>
        /// <param name="end">Target position.</param>
        /// <param name="height">Highest lift (world units) in the middle of the flight.</param>
        /// <param name="path">Buffer to fill; the last point is exactly <paramref name="end"/>.</param>
        private void FillCurvePath3D(Vector3 start, Vector3 end, float height, Vector3[] path)
        {
            Camera cam = _currentArgs.customCamera ? _currentArgs.customCamera : GetCamera();
            Vector3 swerveAxis = cam ? cam.transform.forward : Vector3.forward;

            float swerveAngle = BezierCurveHelper.GetRandomSideAngle(minSwerveAngle, maxSwerveAngle);
            BezierCurveHelper.FillSwervePath(start, end, swerveAxis, swerveAngle, swerveLegRatio, approachRatio, path);

            // Lift each point up: 0 at both ends (with zero slope there), arcHeight at the middle
            int pointCount = path.Length;
            for (int i = 0; i < pointCount - 1; i++)
            {
                float t = (float)(i + 1) / pointCount;
                float lift = ARC_LIFT_PEAK_SCALE * t * t * (1f - t) * (1f - t);
                path[i] += Vector3.up * (height * lift);
            }
        }

        #endregion

        #region Punch Effect

        private void ApplyPunchEffect(Transform target)
        {
            float now = Time.time;
            if (s_LastPunchTime.TryGetValue(target, out float lastTime) && (now - lastTime) < PUNCH_THROTTLE_INTERVAL)
            {
                return;
            }
            s_LastPunchTime[target] = now;

            if (!s_OriginalScales.TryGetValue(target, out Vector3 baseScale))
            {
                baseScale = target.localScale;
                s_OriginalScales[target] = baseScale;
            }

            Tween.StopAll(onTarget: target);
            target.localScale = baseScale;

            TweenHelper.PunchScaleOnce(target, baseScale, baseScale * PUNCH_SCALE_MULTIPLIER, PUNCH_DURATION)
                .OnComplete(() =>
                {
                    target.localScale = baseScale;
                    s_OriginalScales.Remove(target);
                    s_LastPunchTime.Remove(target);
                }, warnIfTargetDestroyed: false);
        }

        #endregion

        #region Helpers

        private Camera GetCamera()
        {
            if (!_mainCamera || !_mainCamera.gameObject.activeInHierarchy)
            {
                _mainCamera = Camera.main;
            }
            return _mainCamera;
        }

        #endregion
    }
}
