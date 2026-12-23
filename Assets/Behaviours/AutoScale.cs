using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PrimeTween;


namespace NamPhuThuy.AnimateWithScripts
{
    public class AutoScale : AutoMotion
    {
        [Header("Stats")] 
        [SerializeField] private Vector3 originalScale = Vector3.one;
        [SerializeField] private Vector3 targetScale = Vector3.one * 0.9f;
        
        [SerializeField] private float scaleMultiplier = 0.9f;
        
        [SerializeField] 
        [Tooltip("Scale-up duration")]
        private float time = 0.5f;
        
        
        [SerializeField] 
        [Tooltip("Scale-down duration")]
        private float time2 = 0.5f;

        [Header("Behavior")] 
        private Sequence currentSequence;
        
        [Header("Delay")]
        [SerializeField] private float delayBeforeStart = 0f;
        [SerializeField] private float delayBetweenLoops = 0f;

        public override MotionType Type { get => MotionType.SCALE; }

        protected override void OnEnable()
        {
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
        }

        #region MonoBehaviour

        public override void Play()
        {
            DebugLogger.Log();
            // FIX: Kill existing sequence to prevent stacking animations if Play() is called multiple times
            currentSequence.Stop();

            // Recompute here too: OnValidate skips it in Play Mode, so live multiplier edits would be ignored
            targetScale = originalScale * scaleMultiplier;

            currentSequence = Sequence.Create();
            if (delayBeforeStart > 0f) currentSequence.ChainDelay(delayBeforeStart);
            currentSequence.ChainCallback(CreateLoopSequence, warnIfTargetDestroyed: false);
        }

        public override void Stop()
        {
            currentSequence.Stop();
            transform.localScale = originalScale;
        }

        private void OnValidate()
        {
            // FIX: Prevent overwriting originalScale with the animated value during runtime
            if (Application.isPlaying) return;
            
            originalScale = transform.localScale;
            targetScale = originalScale * scaleMultiplier;
        }

        #endregion

        #region Public Methods

        #endregion

        #region Private Methods
        
        private void CreateLoopSequence()
        {
            DebugLogger.Log();
            // Note: No need to kill currentSequence here if Play() handles it, 
            // but we overwrite the reference to the new loop sequence.
            
            currentSequence = Sequence.Create(cycles: -1, useUnscaledTime: true);
            currentSequence.Chain(Tween.Scale(transform, targetScale, time, Ease.InOutSine));
            currentSequence.Chain(Tween.Scale(transform, originalScale, time2, Ease.InOutSine));
            if (delayBetweenLoops > 0f) currentSequence.ChainDelay(delayBetweenLoops);
        }

        #endregion
    }
}