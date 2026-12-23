/*
Github: https://github.com/NamPhuThuy/UP-AnimateWithScripts
*/


using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NamPhuThuy.AnimateWithScripts
{
    
    public abstract class AnimationBase : MonoBehaviour
    {
        #region Private Serializable Fields

        protected readonly List<Sequence> tweens = new();
        [SerializeField] protected bool isPlaying;
        
        public bool IsInPool { get; internal set; }

        #endregion

        #region Private Methods
        
        protected void KillTweens()
        {
            for (int i = 0; i < tweens.Count; i++) tweens[i].Stop();
            tweens.Clear();
        }

        protected void KillAutoReturn()
        {
            _autoReturnTween.Stop();
            _autoReturnTween = default;
        }
        
        #endregion

        #region Abstract Methods

        // Generic play method that each VFX implements
        public abstract void Play<T>(T args) where T : struct, IAnimationArgs;

        protected abstract void SetValues();
        protected abstract void ResetValues();

        #endregion

        #region Public Methods
        protected Tween _autoReturnTween;
        
        public virtual void Recycle()
        {
            isPlaying = false;
            KillAutoReturn();
            KillTweens();

            AnimationManager.Ins.Release(this);
        }
        
        public virtual void EndFast()
        {
            isPlaying = false;
            KillAutoReturn();
            KillTweens();
            
            AnimationManager.Ins.Release(this);
        }
        
        #endregion

        #region Protected Methods

        protected void StartAutoReturn(float duration)
        {
            KillAutoReturn();
            // Bound to this animation: if it is destroyed first, the release is skipped silently
            _autoReturnTween = Tween.Delay(this, duration, animation => AnimationManager.Ins.Release(animation), warnIfTargetDestroyed: false);
        }

        #endregion
    }
}