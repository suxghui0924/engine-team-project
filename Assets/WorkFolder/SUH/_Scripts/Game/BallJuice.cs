using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class BallJuice
    {
        private const float HitSquash = .72f;
        private const float HitPop = 1.22f;
        private const float DashSquash = .62f;
        private const float DashPop = 1.32f;
        private const float HitPeak = .075f;
        private const float HitTime = .32f;
        private const float HitSpin = 7f;
        private const float DashSpin = 10f;
        private const float HitSpinTime = .3f;
        private const float TurnSquash = .85f;
        private const float TurnPop = 1.15f;
        private const float TurnPeak = .055f;
        private const float TurnTime = .2f;
        private const float TurnSpin = 5f;
        private const float TurnSpinTime = .18f;

        private float _start;
        private float _squash;
        private float _pop;
        private float _peak;
        private float _duration;
        private float _spin;
        private float _spinTime;

        public void Hit(Vector2 normal, Vector2 heading, bool dash)
        {
            float sign = TurnSign(heading, normal);
            Play(dash ? DashSquash : HitSquash, dash ? DashPop : HitPop, HitPeak, HitTime,
                sign * (dash ? DashSpin : HitSpin), HitSpinTime);
        }

        public void Turn(Vector2 from, Vector2 to) =>
            Play(TurnSquash, TurnPop, TurnPeak, TurnTime, TurnSign(from, to) * TurnSpin, TurnSpinTime);

        public void Apply(Transform body, bool rotate = true)
        {
            float age = Time.unscaledTime - _start;
            if (age >= _duration)
                return;

            float settle = Mathf.Clamp01((age - _peak) / (_duration - _peak));
            float scale = age < _peak ? Mathf.SmoothStep(_squash, _pop, age / _peak)
                : Mathf.Lerp(_pop, 1f, BallPose.EaseOut(settle));
            body.localScale *= scale;

            if (rotate && age < _spinTime)
                body.localRotation *= Quaternion.Euler(0f, 0f, _spin * (BallPose.EaseOut(age / _spinTime) - 1f));
        }

        public void Clear() => _duration = 0f;

        private void Play(float squash, float pop, float peak, float duration, float spin, float spinTime)
        {
            _start = Time.unscaledTime;
            _squash = squash;
            _pop = pop;
            _peak = peak;
            _duration = duration;
            _spin = spin;
            _spinTime = spinTime;
        }

        private static float TurnSign(Vector2 from, Vector2 to) => Mathf.Sign(from.x * to.y - from.y * to.x);
    }
}
