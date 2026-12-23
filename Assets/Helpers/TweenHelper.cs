using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
using System;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NamPhuThuy.AnimateWithScripts
{
    public class TweenHelper : MonoBehaviour
    {
        // PunchScaleOnce: part of the duration spent going out to the punch scale; the rest goes back
        private const float PUNCH_OUT_PART = 1f / 3f;

        public static void DoPunch(Transform objTransform, Action onCompleteAction = null)
        {
            // Debug.Log($"TweenHelper: PopupScaleSquence - {objTransform.name}");
            objTransform.gameObject.SetActive(true);

            Vector3 originalScale = objTransform.localScale;

            Sequence seq = Sequence.Create();
            seq.Chain(Tween.Scale(objTransform, originalScale * 1.1f, 0.15f));
            seq.Chain(Tween.Scale(objTransform, originalScale * .9f, 0.2f));
            seq.Chain(Tween.Scale(objTransform, originalScale, 0.15f))
                .OnComplete(() =>
                {
                    onCompleteAction?.Invoke();
                }, warnIfTargetDestroyed: false);
        }

        public static void DoPunch(Transform objTransform, float targetScale, Action onCompleteAction = null)
        {
            // Debug.Log($"TweenHelper: PopupScaleSquence - {objTransform.name}");
            objTransform.gameObject.SetActive(true);

            Vector3 originalScale = Vector3.one * targetScale;
            objTransform.localScale = Vector3.zero;

            Sequence seq = Sequence.Create();
            seq.Chain(Tween.Scale(objTransform, originalScale * 1.2f, 0.3f));
            seq.Chain(Tween.Scale(objTransform, originalScale * .8f, 0.3f));
            seq.Chain(Tween.Scale(objTransform, originalScale, 0.3f))
                .OnComplete(() =>
                {
                    onCompleteAction?.Invoke();
                }, warnIfTargetDestroyed: false);
        }

        public static void PunchHide(Transform objTransform)
        {
            Vector3 originalScale = objTransform.localScale;

            Sequence seq = Sequence.Create();
            seq.Chain(Tween.Scale(objTransform, originalScale * 1.1f, 0.1f));
            seq.Chain(Tween.Scale(objTransform, 0f, 0.3f));
            seq.OnComplete(() =>
            {
                objTransform.gameObject.SetActive(false);
            }, warnIfTargetDestroyed: false);
        }

        /// <summary>
        /// One scale bump on <paramref name="target"/>: out to <paramref name="baseScale"/> + <paramref name="punch"/>
        /// in the first third of <paramref name="duration"/>, back to <paramref name="baseScale"/> in the rest,
        /// OutQuad on each leg. Ends exactly on <paramref name="baseScale"/>.
        /// The tween's target is <paramref name="target"/>, so Tween.StopAll(target) stops it.
        /// </summary>
        public static Tween PunchScaleOnce(Transform target, Vector3 baseScale, Vector3 punch, float duration)
        {
            return Tween.Custom(target, 0f, 1f, duration,
                (punchTarget, progress) => punchTarget.localScale = baseScale + punch * GetPunchStrength(progress),
                Ease.Linear);
        }

        /// <summary>Punch offset factor (0..1) at <paramref name="progress"/> (0..1) of PunchScaleOnce.</summary>
        private static float GetPunchStrength(float progress)
        {
            if (progress < PUNCH_OUT_PART)
            {
                float outT = progress / PUNCH_OUT_PART;
                return 1f - (1f - outT) * (1f - outT);
            }

            float backT = (progress - PUNCH_OUT_PART) / (1f - PUNCH_OUT_PART);
            return (1f - backT) * (1f - backT);
        }

        public static Tween Wait1Second(Action onComplete) 
        {
            // Run `onComplete` after 1 second (scaled time)
            return Tween.Delay(1f, () => onComplete?.Invoke());
        }
        
        public static Tween WaitSomeSeconds(float seconds, Action onComplete) 
        {
            // Run `onComplete` after `seconds` (scaled time)
            return Tween.Delay(seconds, () => onComplete?.Invoke());
        }

        public static void PopupScaleSquence(Transform transform1, Action onCompleteAction)
        {
            throw new NotImplementedException();
        }
    }
}