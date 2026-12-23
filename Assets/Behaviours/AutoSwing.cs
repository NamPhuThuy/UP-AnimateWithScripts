using PrimeTween;
using UnityEngine;

namespace NamPhuThuy.AnimateWithScripts
{
    public class AutoSwing : AutoMotion
    {
        [Header("Stats")]
        [SerializeField] private float duration = 0.5f;
        [SerializeField] private Vector3 startAngle = new Vector3(0, 0, -15f);
        [SerializeField] private Vector3 endAngle = new Vector3(0, 0, 15f);

        [SerializeField] private Ease ease = Ease.InOutSine;
        private Sequence _currentSeq;
        private float _rootAngle;

        public override MotionType Type { get => MotionType.CLOCK; }

        protected override void Start()
        {
            base.Start();
            _rootAngle = transform.localEulerAngles.z;
        }

        #region Override Methods

        public override void Play()
        {
            _currentSeq.Stop();
            // transform.localEulerAngles = startAngle;
            _currentSeq = Sequence.Create(cycles: -1, cycleMode: Sequence.SequenceCycleMode.Yoyo, useUnscaledTime: true);
            _currentSeq.Insert(0f, Tween.LocalRotation(transform, endAngle, duration, ease));
            _currentSeq.Insert(duration, Tween.LocalRotation(transform, startAngle, duration, ease));
        }

        public override void Stop()
        {
            _currentSeq.Stop();
            
            var val = transform.localEulerAngles;
            val.z = _rootAngle;
            transform.localEulerAngles = val;
        }

        #endregion
    }
}