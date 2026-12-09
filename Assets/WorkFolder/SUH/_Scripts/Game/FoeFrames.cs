using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class FoeFrames
    {
        private const int LoopCount = 4;
        private const int Flash = 4;
        private const int Knock = 5;
        private const float Rate = 8f;
        private const float BlockTime = .1f;
        private const float FaceGap = .15f;

        private readonly SpriteRenderer _render;
        private readonly Sprite[] _frames;
        private readonly float _offset;
        private float _clock;
        private float _blockUntil;
        private int _flashFrame = -1;

        public Vector2 Extents => _frames[0].bounds.extents;

        public FoeFrames(SpriteRenderer render, Sprite[] frames, Vector2 pos)
        {
            _render = render;
            _frames = frames;
            _offset = Mathf.Repeat(pos.x * 2.37f + pos.y * 5.31f, LoopCount);
        }

        public void Reset(bool loop)
        {
            _clock = _offset;
            _blockUntil = 0f;
            _flashFrame = -1;
            Step(0f, loop, false, -1);
        }

        public void Block()
        {
            _blockUntil = Time.time + BlockTime;
            _render.sprite = _frames[Flash];
        }

        public void Hit(bool flash)
        {
            _flashFrame = flash ? Time.frameCount : -1;
            _render.sprite = _frames[flash ? Flash : Knock];
        }

        public void Step(float delta, bool loop, bool flying, int warning)
        {
            if (loop)
                _clock = Mathf.Repeat(_clock + delta * Rate, LoopCount);

            _render.sprite = _frames[Pick(loop, flying, warning)];
        }

        public static int Blink(float step) => (Mathf.FloorToInt(step) & 1) == 0 ? 0 : Flash;

        public static void Face(SpriteRenderer render, float dx, float gap = FaceGap)
        {
            if (Mathf.Abs(dx) > gap)
                render.flipX = dx < 0f;
        }

        public static float WorldHeight(Transform mark, Vector2 extents) =>
            Mathf.Abs(mark.TransformVector(Vector3.right * extents.x).y) + Mathf.Abs(mark.TransformVector(Vector3.up * extents.y).y);

        private int Pick(bool loop, bool flying, int warning)
        {
            if (_flashFrame == Time.frameCount)
                return Flash;

            if (flying)
                return Knock;

            if (Time.time < _blockUntil)
                return Flash;

            return warning >= 0 ? warning : loop ? (int)_clock : 0;
        }
    }
}
