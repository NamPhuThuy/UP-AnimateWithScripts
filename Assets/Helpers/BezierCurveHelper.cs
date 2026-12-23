/*
Github: https://github.com/NamPhuThuy/UP-AnimateWithScripts
*/


using System;
using System.Collections;
using System.Reflection;
using UnityEngine;

namespace NamPhuThuy.AnimateWithScripts
{
    public static class BezierCurveHelper
    {
        // Easing delegate
        public delegate float Ease(float t);

        // Common easings
        public static float Linear(float t) => t;
        public static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);
        public static float EaseInOutQuad(float t) => t < 0.5f ? 2f * t * t : 1f - Mathf.Pow(-2f * t + 2f, 2f) / 2f;

        // --- Evaluate methods (sampling only) ---
        public static Vector3 EvaluateQuadratic(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = 1f - t;
            return (u * u) * p0 + 2f * u * t * p1 + (t * t) * p2;
        }

        public static Vector3 EvaluateCubic(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            float uu = u * u;
            float uuu = uu * u;
            float tt = t * t;
            float ttt = tt * t;
            return uuu * p0 + 3f * uu * t * p1 + 3f * u * tt * p2 + ttt * p3;
        }

        // --- Swerve path (sampled points for CatmullRomPathHelper) ---

        /// <summary>
        /// Fills <paramref name="path"/> with points of a curve that leaves <paramref name="start"/>
        /// heading <paramref name="swerveAngle"/> degrees away from the straight line to <paramref name="end"/>
        /// (rotated around <paramref name="axis"/>), then bends back and reaches <paramref name="end"/>
        /// moving straight at it.
        /// It is a cubic Bezier: P1 sets the first, off-target leg, P2 sits on the straight line before the end,
        /// so the first direction is the swerve and the last direction is the true one.
        /// The start point itself is not written: CatmullRomPathHelper takes it as a separate argument.
        /// The last point is always exactly <paramref name="end"/>.
        /// </summary>
        /// <param name="start">Position the object flies from.</param>
        /// <param name="end">Target position.</param>
        /// <param name="axis">Axis the first direction is rotated around (camera / canvas forward).</param>
        /// <param name="swerveAngle">Signed angle in degrees between the first direction and the straight line.</param>
        /// <param name="swerveLegRatio">Length of the off-target leg, as a part of the start-end distance.</param>
        /// <param name="approachRatio">Length of the final straight approach, as a part of the start-end distance.</param>
        /// <param name="path">Buffer to fill; its length is the number of sampled points.</param>
        public static void FillSwervePath(Vector3 start, Vector3 end, Vector3 axis, float swerveAngle,
            float swerveLegRatio, float approachRatio, Vector3[] path)
        {
            Vector3 toEnd = end - start;
            float distance = toEnd.magnitude;
            Vector3 direction = toEnd.normalized;
            Vector3 swerveDirection = Quaternion.AngleAxis(swerveAngle, axis) * direction;

            Vector3 p1 = start + swerveDirection * (distance * swerveLegRatio);
            Vector3 p2 = end - direction * (distance * approachRatio);

            int pointCount = path.Length;
            for (int i = 0; i < pointCount; i++)
            {
                float t = (float)(i + 1) / pointCount;
                path[i] = EvaluateCubic(start, p1, p2, end, t);
            }

            path[pointCount - 1] = end;
        }

        /// <summary>
        /// Returns a random angle between <paramref name="minAngle"/> and <paramref name="maxAngle"/> degrees,
        /// turned to the left or to the right at random (sign + or -).
        /// </summary>
        public static float GetRandomSideAngle(float minAngle, float maxAngle)
        {
            float angle = UnityEngine.Random.Range(minAngle, maxAngle);
            bool turnLeft = UnityEngine.Random.Range(0, 2) == 0;
            return turnLeft ? angle : -angle;
        }

        /* EXAMPLE USAGE:
           Coroutine anim = BezierCurveHelper.AnimateQuadratic(
                    runner: this,
                    subject: food.transform,
                    p0: startPos,
                    p1: controlPoint,
                    p2: endPos,
                    duration: GamePlayConst.FOOD_TRANSFER_TIME,
                    ease: BezierCurveHelper.EaseOutCubic,
                    rotate: true,
                    rotateEuler: new Vector3(0f, 0f, 360f),
                    restoreRotation: true,
                    onStart: null,
                    onStep: null,
                    onComplete: () =>
                    {
                        food.SetSortingLayer(SortingLayerConst.FOOD); 
                        AudioManager.Ins.Play(AudioEnum.POP_SELECT);
                        targetGrill.Push(food);
                    }
                );
         */

        // --- Quadratic animation: explicit control point ---
        public static Coroutine AnimateQuadratic(
            MonoBehaviour runner,
            Transform subject,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            float duration,
            Ease ease = null,
            bool rotate = false,
            Vector3 rotateEuler = default,      // e.g., new Vector3(0, 0, 360f)
            bool restoreRotation = true,
            bool useLocalSpace = false,
            Action onStart = null,
            Action<float> onStep = null,
            Action onComplete = null)
        {
            if (runner == null || subject == null)
                return null;

            return runner.StartCoroutine(IE_AnimateQuadratic(
                subject, p0, p1, p2, duration,
                ease ?? EaseOutCubic,
                rotate, rotateEuler, restoreRotation, useLocalSpace,
                onStart, onStep, onComplete));
        }

        // --- Quadratic animation: auto control point from arc height and up ---
        public static Coroutine AnimateQuadraticArc(
            MonoBehaviour runner,
            Transform subject,
            Vector3 start,
            Vector3 end,
            float duration,
            float arcHeight = 0f,
            Vector3 up = default,               // defaults to Vector3.up
            Ease ease = null,
            bool rotate = false,
            Vector3 rotateEuler = default,
            bool restoreRotation = true,
            bool useLocalSpace = false,
            Action onStart = null,
            Action<float> onStep = null,
            Action onComplete = null)
        {
            if (runner == null || subject == null)
                return null;

            if (up == default) up = Vector3.up;
            Vector3 mid = (start + end) * 0.5f;
            Vector3 p1 = mid + up.normalized * arcHeight;

            return AnimateQuadratic(
                runner, subject, start, p1, end, duration,
                ease, rotate, rotateEuler, restoreRotation, useLocalSpace,
                onStart, onStep, onComplete);
        }

        // --- Cubic animation: two control points ---
        public static Coroutine AnimateCubic(
            MonoBehaviour runner,
            Transform subject,
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            float duration,
            Ease ease = null,
            bool rotate = false,
            Vector3 rotateEuler = default,
            bool restoreRotation = true,
            bool useLocalSpace = false,
            Action onStart = null,
            Action<float> onStep = null,
            Action onComplete = null)
        {
            if (runner == null || subject == null)
                return null;

            return runner.StartCoroutine(IE_AnimateCubic(
                subject, p0, p1, p2, p3, duration,
                ease ?? EaseOutCubic,
                rotate, rotateEuler, restoreRotation, useLocalSpace,
                onStart, onStep, onComplete));
        }

        // --- Coroutines ---
        private static IEnumerator IE_AnimateQuadratic(
            Transform subject,
            Vector3 p0, Vector3 p1, Vector3 p2,
            float duration,
            Ease ease,
            bool rotate,
            Vector3 rotateEuler,
            bool restoreRotation,
            bool useLocalSpace,
            Action onStart,
            Action<float> onStep,
            Action onComplete)
        {
            if (duration <= 0f)
            {
                SetPosition(subject, p2, useLocalSpace);
                onStart?.Invoke();
                onStep?.Invoke(1f);
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            Vector3 startEuler = subject.eulerAngles;

            onStart?.Invoke();

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float et = ease != null ? Mathf.Clamp01(ease(t)) : t;

                Vector3 pos = EvaluateQuadratic(p0, p1, p2, et);
                SetPosition(subject, pos, useLocalSpace);

                if (rotate)
                {
                    subject.eulerAngles = startEuler + rotateEuler * et;
                }

                onStep?.Invoke(et);
                yield return null;
            }

            SetPosition(subject, p2, useLocalSpace);
            if (restoreRotation) subject.eulerAngles = startEuler;

            onComplete?.Invoke();
        }

        private static IEnumerator IE_AnimateCubic(
            Transform subject,
            Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3,
            float duration,
            Ease ease,
            bool rotate,
            Vector3 rotateEuler,
            bool restoreRotation,
            bool useLocalSpace,
            Action onStart,
            Action<float> onStep,
            Action onComplete)
        {
            if (duration <= 0f)
            {
                SetPosition(subject, p3, useLocalSpace);
                onStart?.Invoke();
                onStep?.Invoke(1f);
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            Vector3 startEuler = subject.eulerAngles;

            onStart?.Invoke();

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float et = ease != null ? Mathf.Clamp01(ease(t)) : t;

                Vector3 pos = EvaluateCubic(p0, p1, p2, p3, et);
                SetPosition(subject, pos, useLocalSpace);

                if (rotate)
                {
                    subject.eulerAngles = startEuler + rotateEuler * et;
                }

                onStep?.Invoke(et);
                yield return null;
            }

            SetPosition(subject, p3, useLocalSpace);
            if (restoreRotation) subject.eulerAngles = startEuler;

            onComplete?.Invoke();
        }

        private static void SetPosition(Transform tr, Vector3 pos, bool local)
        {
            if (local) tr.localPosition = pos;
            else tr.position = pos;
        }
    }
    
    
}
