using System.Collections;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace NamPhuThuy.AnimateWithScripts
{
    /// <summary>
    /// Havent Tested yet
    /// </summary>
    public class AutoRotate : AutoMotion
    {
        /// <summary>How rotateBy is added to the rest rotation. Values are serialized: do not reorder.</summary>
        public enum RotateMode
        {
            // Euler angles go from rest to rest + rotateBy (same as FastBeyond360: relative rotation ignores the shortest path)
            Fast = 0,
            // Euler angles go from rest to rest + rotateBy, turns beyond 360 included
            FastBeyond360 = 1,
            // rotateBy is applied around the parent's axes
            WorldAxisAdd = 2,
            // rotateBy is applied around the object's own axes
            LocalAxisAdd = 3,
        }

        [Header("Flags")]
        [SerializeField] private Ease ease = Ease.Linear;
        [SerializeField] private RotateMode rotateMode = RotateMode.FastBeyond360;
        [SerializeField] private CycleMode loopType = CycleMode.Incremental;
        
        [Header("Stats")]
        [SerializeField] private float duration = 1f;
        [SerializeField] private Vector3 rotateBy = new Vector3(0f, 0f, 360f);

        private Tween _currentTween;
        private Vector3 _rootLocalEulerAngles;
        private Quaternion _startLocalRotation;
        private Vector3 _startLocalEulerAngles;

        public override MotionType Type => MotionType.ROTATE;

        private void Reset()
        {
            ResetValues();
        }

        protected virtual void Awake()
        {
            _rootLocalEulerAngles = transform.localEulerAngles;
        }

        protected override void Start()
        {
            base.Start();
        }

        public override void Play()
        {
            CompleteExistingTweens();

            _startLocalRotation = transform.localRotation;
            _startLocalEulerAngles = transform.localEulerAngles;
            // AxisAdd modes did not build up rotation across cycles before: keep restarting them under Incremental
            CycleMode cycleMode = loopType == CycleMode.Incremental
                    && (rotateMode == RotateMode.WorldAxisAdd || rotateMode == RotateMode.LocalAxisAdd)
                ? CycleMode.Restart
                : loopType;
            // 0..1 is one turn of rotateBy; Incremental keeps counting up (1..2, 2..3, ...)
            _currentTween = Tween.Custom(this, 0f, 1f, duration, (rotate, turn) => rotate.ApplyRotation(turn),
                ease, cycles: -1, cycleMode: cycleMode, useUnscaledTime: true);
        }

        public override void Stop()
        {
            CompleteExistingTweens();
            transform.localEulerAngles = _rootLocalEulerAngles;
        }

        public void CompleteExistingTweens()
        {
            _currentTween.Stop();
            _currentTween = default;
        }

        /// <summary>Sets the rotation reached after <paramref name="turn"/> times rotateBy from the start rotation.</summary>
        private void ApplyRotation(float turn)
        {
            Vector3 angles = rotateBy * turn;
            switch (rotateMode)
            {
                case RotateMode.WorldAxisAdd:
                    transform.localRotation = Quaternion.Euler(angles) * _startLocalRotation;
                    break;
                case RotateMode.LocalAxisAdd:
                    transform.localRotation = _startLocalRotation * Quaternion.Euler(angles);
                    break;
                case RotateMode.Fast:
                case RotateMode.FastBeyond360:
                default:
                    transform.localEulerAngles = _startLocalEulerAngles + angles;
                    break;
            }
        }

        public void ResetValues()
        {
            duration = 1f;
            rotateBy = new Vector3(0f, 0f, 360f);
            ease = Ease.Linear;
            rotateMode = RotateMode.FastBeyond360;
            loopType = CycleMode.Incremental;
        }
    }

    /*#if UNITY_EDITOR
    [CustomEditor(typeof(AutoRotate))]
    [CanEditMultipleObjects]
    public class AutoRotateEditor : Editor
    {
        private AutoRotate script;
        private Texture2D frogIcon;
        
        private void OnEnable()
        {
            frogIcon = Resources.Load<Texture2D>("frog"); // no extension needed
        }
        
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            script = (AutoRotate)target;

            ButtonResetValues();
        }

        private void ButtonResetValues()
        {
            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(new GUIContent("Reset Values", frogIcon), GUILayout.Width(InspectorConst.BUTTON_WIDTH_MEDIUM)))
            {
                script.ResetValues();
                EditorUtility.SetDirty(script); // Mark the object as dirty
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }
    #endif*/
}
