using UnityEngine;
using PrimeTween;
using System;

namespace NamPhuThuy.AnimateWithScripts
{
    /// <summary>
    /// A reusable component for animating a sprite. Designed to be used with an object pool.
    /// It controls movement, fading, and scaling animations using PrimeTween.
    /// </summary>
    public class Anim_SpriteMotion : AnimationBase
    {
        #region Private Serializable Fields

        [Header("Flags")] 
        [SerializeField] private AutoMotion.MotionType motionType;

        [Header("Components")] 
        [SerializeField] private Transform interactTransform;// The transform that this script control
        [SerializeField] private AutoSwing objClockwiseAnimAuto;
        [SerializeField] private AutoRotate objRotateAuto;
        [SerializeField] private AutoScale objScaleAuto;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Stats")] 
        [SerializeField] private float duration = 2f;
        [SerializeField] private Vector3 worldSpaceStartPosi;
        [SerializeField] private SpriteMotionArgs currentArgs;
        [SerializeField] private string sortingLayerName;
        [SerializeField] private int sortingOrder;

        private Sequence _sequence;
        #endregion

        #region MonoBehaviour Callbacks
        
        
        private void OnDestroy()
        {
            // Final cleanup to prevent any tweens from running after destruction.
            _sequence.Stop();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Plays a simple motion from a start to an end position.
        /// </summary>
        public void PlayAnim()
        {
            interactTransform.position = worldSpaceStartPosi;

            _sequence = Sequence.Create();
            if (duration > 0f) _sequence.ChainDelay(duration);
            _sequence.OnComplete(EndFast, warnIfTargetDestroyed: false);

            switch (motionType)
            {
                case AutoMotion.MotionType.CLOCK:
                    objClockwiseAnimAuto.Play();
                    
                    break;
                case AutoMotion.MotionType.ROTATE:
                    objRotateAuto.Play();
                    
                    break;
                case AutoMotion.MotionType.SCALE:
                    objScaleAuto.Play();
                    break;
            }
            
        }

        #endregion


        #region Override Methods

        public override void Play<T>(T args)
        {
            if (args is SpriteMotionArgs spriteMotionArgs)
            {
                currentArgs = spriteMotionArgs;
                gameObject.SetActive(true);
                SetValues();
                KillTweens();
                PlayAnim();
            }
        }

        protected override void SetValues()
        {
            // Must have values
            if (currentArgs.sprite == null)
            {
                DebugLogger.LogError(message:$"Sprite is missing");
            }
            spriteRenderer.sprite = currentArgs.sprite;

            if (currentArgs.customVerticalSize != 0)
            {
                DebugLogger.Log(message:$"currentArgs.customVerticalSize: {currentArgs.customVerticalSize}, spriteRenderer.sprite.textureRect.height: {spriteRenderer.sprite.textureRect.height}, spriteRenderer.sprite.pixelsPerUnit: {spriteRenderer.sprite.pixelsPerUnit}; res = {currentArgs.customVerticalSize / (spriteRenderer.sprite.textureRect.height / spriteRenderer.sprite.pixelsPerUnit)}");
                float multiply = currentArgs.customVerticalSize / (spriteRenderer.sprite.textureRect.height / spriteRenderer.sprite.pixelsPerUnit);
                transform.localScale = new Vector3(multiply, multiply, multiply);
            }

            motionType = currentArgs.motionType;
            worldSpaceStartPosi = currentArgs.worldSpaceStartPosi;
            
            // Custom values
            if (currentArgs.customDuration > 0f)
            {
                duration = currentArgs.customDuration;
            }

            if (currentArgs.customSortingOrder != 0)
            {
                spriteRenderer.sortingOrder = currentArgs.customSortingOrder;
            }

            if (currentArgs.customSortingLayer != null)
            {
                sortingLayerName = currentArgs.customSortingLayer;
                spriteRenderer.sortingLayerName = currentArgs.customSortingLayer;
            }

        }

        protected override void ResetValues()
        {
            gameObject.SetActive(false);
            _sequence.Stop();
            transform.localScale = Vector3.one;
            spriteRenderer.color = Color.white;
            
            objClockwiseAnimAuto.Stop();
            objRotateAuto.Stop();
            objScaleAuto.Stop();
        }
        
        public override void EndFast()
        {
            // DebugLogger.Log();
            base.EndFast();
            _sequence.Stop();
            ResetValues();
        }

        #endregion
    }
}
