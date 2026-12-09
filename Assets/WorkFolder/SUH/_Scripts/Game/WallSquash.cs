using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class WallSquash
    {
        private const float HitDepth = .38f;
        private const float DashDepth = .55f;
        private const float Decay = .07f;
        private const float Period = .16f;
        private const float Duration = .25f;
        private const float Width = .6f;

        private float _until;
        private float _depth;
        private Vector2 _axis;

        public void Play(Vector2 normal, bool dash)
        {
            _until = Time.unscaledTime + Duration;
            _depth = dash ? DashDepth : HitDepth;
            _axis = new(Mathf.Abs(normal.x), Mathf.Abs(normal.y));
        }

        public void Apply(Transform mark)
        {
            float left = _until - Time.unscaledTime;
            if (left <= 0f)
                return;

            float age = Duration - left;
            float wave = _depth * Mathf.Exp(-age / Decay) * Mathf.Cos(age * (2f * Mathf.PI / Period));
            float squeeze = 1f - wave;
            float bulge = 1f + Width * wave;
            mark.localScale = Vector3.Scale(mark.localScale, new Vector3(Mathf.Lerp(bulge, squeeze, _axis.x), Mathf.Lerp(bulge, squeeze, _axis.y), 1f));
        }

        public void Clear() => _until = 0f;
    }
}
