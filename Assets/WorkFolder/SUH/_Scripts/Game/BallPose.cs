using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class BallPose
    {
        public const float StretchTime = .08f;
        private const float ThinWidth = .5f;
        private const float PullWidth = .8f;
        private const float HeadGap = .025f;
        private const float LandHeight = .2f;
        private const float LandBounce = .045f;
        private const float LandDrop = .09f;
        private const float LandTime = .3f;
        private const float LandScale = 1.45f;
        private const float CrouchLift = .4f;

        private readonly Transform _body;
        private readonly SpriteRenderer _render;

        public BallPose(Transform body, SpriteRenderer render)
        {
            _body = body;
            _render = render;
        }

        public bool Stretch(Vector2 span, Vector2 heading, float scale, float timer, float duration, bool transfer)
        {
            if (transfer)
                span -= (Vector2)_body.localPosition;

            if (transfer ? span.sqrMagnitude <= 0f : Vector2.Dot(span, heading) <= 0f)
                return false;

            float length = span.magnitude;
            Vector2 dir = span / length;
            float width = ThinWidth;
            if (transfer)
                width = Mathf.Lerp(ThinWidth, PullWidth, timer / StretchTime);
            else if (timer < StretchTime)
                length *= EaseOut(timer / StretchTime);
            else
                width = Mathf.Lerp(ThinWidth, PullWidth, (timer - StretchTime) / (duration - StretchTime));

            float spriteWidth = _render.sprite.bounds.size.x;
            float size = spriteWidth * scale;
            length = Mathf.Max(length + size * .5f, size);

            _body.localPosition += (Vector3)(dir * ((length - size) * .5f));
            _body.localRotation = Turn(dir);
            _body.localScale = new(length / spriteWidth, scale * width, scale);
            return true;
        }

        public static float Land(float age, float height, float head, float zoom, float crouch, ref float scale)
        {
            float fall = Mathf.Clamp01(age / LandDrop);
            float bounce = Mathf.Clamp01((age - LandDrop) / (LandTime - LandDrop));
            float lift = LandHeight * (1f - fall * fall) + LandBounce * Mathf.Sin(Mathf.PI * bounce);
            scale *= Mathf.Lerp(LandScale, 1f, EaseOut(Mathf.Clamp01(age / LandTime)));
            return (height + (head + HeadGap + lift) * zoom) * (1f - CrouchLift * crouch);
        }

        public static Quaternion Turn(Vector2 dir)
        {
            Vector2 face = dir.x < 0f ? -dir : dir;
            return Quaternion.Euler(0f, 0f, Mathf.Atan2(face.y, face.x) * Mathf.Rad2Deg);
        }

        public static float EaseOut(float rate) => 1f - (1f - rate) * (1f - rate);
    }
}
