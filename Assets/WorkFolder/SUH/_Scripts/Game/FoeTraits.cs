using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class FoeTraits
    {
        private const float RelayRange = 1.6f;
        private const float BounceGain = 1.12f;
        private const float BounceCap = 2f;
        private const float SlowSpeed = .5f;
        private const float MiniSize = .5f;

        private LevelFoes.Kind _kind;
        private float _bounce = 1f;
        private bool _stopped;

        public float Range => _kind == LevelFoes.Kind.Relay ? RelayRange : 1f;
        public float Size => _kind == LevelFoes.Kind.Mini ? MiniSize : 1f;
        public bool TurnsHorizontal => _kind is LevelFoes.Kind.Reverse or LevelFoes.Kind.Anchor;

        public float Speed => _kind switch
        {
            LevelFoes.Kind.Bouncy => _bounce,
            LevelFoes.Kind.Slow => SlowSpeed,
            LevelFoes.Kind.Anchor when _stopped => 0f,
            _ => 1f
        };

        public void Mount(LevelFoes.Kind kind)
        {
            _kind = kind;
            _bounce = 1f;
            _stopped = false;
        }

        public void Clear() => Mount(LevelFoes.Kind.Walker);

        public void Bounce()
        {
            if (_kind == LevelFoes.Kind.Bouncy)
                _bounce = Mathf.Min(BounceCap, _bounce * BounceGain);
        }

        public Vector2 Turn(Vector2 heading)
        {
            if (_kind == LevelFoes.Kind.Reverse)
                return -heading;

            if (_kind != LevelFoes.Kind.Anchor)
                return new Vector2(heading.x, -heading.y);

            _stopped = !_stopped;
            return heading;
        }
    }
}
