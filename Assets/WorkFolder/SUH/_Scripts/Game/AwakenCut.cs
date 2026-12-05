using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using WorkFolder.SUH._Scripts.Boot.Save;
using Object = UnityEngine.Object;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class AwakenCut
    {
        private sealed class Guard
        {
            public SpriteRenderer Render;
            public Vector3 Entry;
            public Vector3 Pos;
            public Vector2 Velocity;
            public float Angle;
            public float Spin;
        }

        private sealed class Part
        {
            public SpriteRenderer Render;
            public Vector3 Pos;
            public Quaternion Turn;
            public Color Tint;
            public Vector2 Dir;
            public float Reach;
            public bool Active;
        }

        private const int RingCount = 14;
        private const float AlarmTime = 1.2f;
        private const float DiamondHold = .1f;
        private const float CenterTime = .6f;
        private const float IrisTime = 1f;
        private const float IrisWide = 24f;
        private const float IrisTight = 10.4f;
        private const float AlarmShake = .03f;
        private const float Dim = .4f;
        private const float EntryRadius = 9f;
        private const float RingRadius = 4.6f;
        private const float TightRadius = 3f;
        private const float FlyTime = .35f;
        private const float FlyGap = .1f;
        private const float FlyBack = 1.7f;
        private const float LandKick = .03f;
        private const float LandTime = .12f;
        private const float LandDepth = .15f;
        private const float CloseTime = 1f;
        private const float RingTurn = 15f;
        private const float StepAngle = 360f / RingCount;
        private const float BallSway = 6f;
        private const float BallPulse = .03f;
        private const float FocusZoom = 2.4f;
        private const float SmallZoom = 2f;
        private const float SpiritTime = 1f;
        private const float SpiritStart = -6f;
        private const float SpiritEnd = -2.6f;
        private const float BobHeight = .12f;
        private const float BobRate = 4f;
        private const float HintLift = 0f;
        private const float HintSide = 1.3f;
        private const float HintFadeStart = .35f;
        private const float HintFadeEnd = .85f;
        private const float ChargeTime = 1f;
        private const float ChargeFall = 4f;
        private const float GateTravel = .65f;
        private const float GateTime = .4f;
        private const float GuardShake = .06f;
        private const float SpiritShrink = .12f;
        private const float SpiritFade = .75f;
        private const float ChargedZoom = 3.2f;
        private const float ViewZoom = .8f;
        private const float WakeTime = .6f;
        private const float PeakTime = .25f;
        private const float SlowScale = .2f;
        private const float CompressedZoom = 2.05f;
        private const float LaunchTime = WakeTime - PeakTime;
        private const float WakeShake = .25f;
        private const float ShakeTime = .35f;
        private const float ShakeX = 73f;
        private const float ShakeY = 109f;
        private const float PunchTime = .11f;
        private const float PunchZoom = 4.4f;
        private const float RestZoom = 3f;
        private const float SpeedMin = 18f;
        private const float SpeedMax = 26f;
        private const float GuardSpin = 720f;
        private const float ExileTime = 1.2f;
        private const float PartRattle = .15f;
        private const float PartGap = .08f;
        private const float PartTime = .38f;
        private const float PartShake = .10f;
        private const float PartSpin = 125f;
        private const float DiskTime = .6f;
        private const float ScreenPad = .7f;
        private const float DiskPad = 1.1f;

        private static readonly Vector2[] Flickers =
        {
            new(.07f, .13f), new(.23f, .31f), new(.42f, .47f), new(.64f, .72f)
        };

        private readonly List<Guard> _guards = new(RingCount);
        private readonly PlayerBall _ball;
        private readonly Camera _view;
        private readonly SpriteRenderer _blue;
        private readonly IrisMask _iris;
        private readonly BurstFx _burst;
        private readonly SpriteRenderer _ring;
        private readonly SpriteRenderer _hint;
        private readonly GameObject _mouseRing;
        private readonly AwakenFx _fx;
        private readonly bool _shake;
        private readonly CancellationToken _token;
        private readonly Part[] _parts;
        private readonly PaddleAI[] _brains;
        private readonly bool[] _brainEnabled;
        private readonly Vector3 _viewPos;
        private readonly float _viewSize;
        private readonly float _ballZoom;
        private bool _canSkip = true;
        private Func<bool> _skip;

        public AwakenCut(PlayerBall ball, Camera view, SpriteRenderer blue, IrisMask iris,
            BurstFx burst, SpriteRenderer ring, SpriteRenderer orb, SpriteRenderer hint, GameObject mouseRing,
            GameObject[] walls, GameObject[] paddles, Shader worldShader, Shader particleShader,
            Shader screenShader, SettingsData settings, CancellationToken token)
        {
            _ball = ball;
            _view = view;
            _blue = blue;
            _iris = iris;
            _burst = burst;
            _ring = ring;
            _hint = hint;
            _mouseRing = mouseRing;
            _shake = settings.screenShakeEnabled;
            _token = token;
            _viewPos = view.transform.position;
            _viewSize = view.orthographicSize;
            _ballZoom = ball.Zoom;
            _parts = new Part[walls.Length + paddles.Length];
            _brains = new PaddleAI[paddles.Length];
            _brainEnabled = new bool[paddles.Length];

            for (int i = 0; i < walls.Length; i++)
                _parts[i] = Capture(walls[i], true);

            for (int i = 0; i < paddles.Length; i++)
            {
                _parts[walls.Length + i] = Capture(paddles[i], false);
                _brains[i] = paddles[i].GetComponent<PaddleAI>();
                _brainEnabled[i] = _brains[i].enabled;
            }

            _fx = new(view, orb, blue.color, worldShader, particleShader, screenShader, settings.bloomEnabled);
        }

        public async UniTask Play(Transform diamond, Func<bool> skip, System.Action endSkip)
        {
            _skip = skip;
            bool finished = false;
            try
            {
                foreach (PaddleAI brain in _brains)
                    brain.enabled = false;

                await Alarm(diamond);
                await Surround();
                if (_skip())
                    _burst.gameObject.SetActive(false);

                _canSkip = false;
                endSkip();
                await ShowSpirit();
                await Absorb();
                await Awaken();
                await Exile();
                finished = true;
            }
            finally
            {
                Restore(finished);
            }
        }

        private async UniTask Alarm(Transform diamond)
        {
            Vector3 start = _ball.transform.position;
            _ball.Freeze();
            await Hold(DiamondHold);
            _burst.PlayBody(diamond.position);
            diamond.gameObject.SetActive(false);

            _iris.transform.position = Vector3.zero;
            _iris.SetSize(IrisWide);
            _iris.gameObject.SetActive(true);
            await Tween(AlarmTime - DiamondHold, time =>
            {
                _ball.transform.position = Vector3.Lerp(start, Vector3.zero, Smooth(time / CenterTime));
                _ball.SetZoom(Mathf.Lerp(_ballZoom, FocusZoom, Smooth(time / CenterTime)));
                _iris.SetSize(Mathf.Lerp(IrisWide, IrisTight, Smooth(time / IrisTime)));
                float dim = Mathf.Lerp(1f, Dim, Smooth(Mathf.InverseLerp(Flickers[Flickers.Length - 1].y, IrisTime, time)));
                bool dark = Flicker(time);
                foreach (Part part in _parts)
                {
                    Color tint = part.Tint * dim;
                    tint.a = dark ? 0f : part.Tint.a;
                    part.Render.color = tint;
                }

                Offset(Shake(time) * (AlarmShake * (1f - Smooth(time / IrisTime))));
            });
        }

        private async UniTask Surround()
        {
            for (int i = 0; i < RingCount; i++)
            {
                float angle = -90f + (i - .5f) * StepAngle - RingTurn * CloseTime;
                Vector2 dir = Direction(angle);
                SpriteRenderer render = Object.Instantiate(_ring);
                render.gameObject.SetActive(false);
                _guards.Add(new() { Render = render, Entry = dir * EntryDist(dir), Angle = angle });
            }

            float entryTime = (RingCount - 1) * FlyGap + FlyTime;
            await Tween(entryTime, LandGuards);
            _ball.Sway = BallSway;
            _ball.Pulse = BallPulse;
            await Tween(CloseTime, time =>
            {
                float rate = Smooth(time / CloseTime);
                float radius = Mathf.Lerp(RingRadius, TightRadius, rate);
                Vector2 kick = Vector2.zero;
                for (int i = 0; i < _guards.Count; i++)
                {
                    Guard guard = _guards[i];
                    float angle = guard.Angle + RingTurn * time;
                    Vector2 dir = Direction(angle);
                    Transform mark = guard.Render.transform;
                    mark.position = dir * radius;
                    mark.rotation = Quaternion.Euler(0f, 0f, angle);
                    kick += LandPose(mark, dir, entryTime + time - i * FlyGap - FlyTime);
                }

                _ball.SetZoom(Mathf.Lerp(FocusZoom, SmallZoom, rate));
                Offset(kick);
            });

            foreach (Guard guard in _guards)
                guard.Pos = guard.Render.transform.position;
        }

        private void LandGuards(float time)
        {
            Vector2 kick = Vector2.zero;
            for (int i = 0; i < _guards.Count; i++)
            {
                float age = time - i * FlyGap;
                if (age < 0f)
                    continue;

                Guard guard = _guards[i];
                guard.Render.gameObject.SetActive(true);
                float rate = Mathf.Clamp01(age / FlyTime);
                Vector2 dir = Direction(guard.Angle);
                Transform mark = guard.Render.transform;
                mark.position = Vector3.LerpUnclamped(guard.Entry, dir * RingRadius, Back(rate));
                mark.rotation = Quaternion.Euler(0f, 0f, guard.Angle);

                kick += LandPose(mark, dir, age - FlyTime);
            }

            Offset(kick);
        }

        private Vector2 LandPose(Transform mark, Vector2 dir, float age)
        {
            float press = age >= 0f ? 1f - Mathf.Clamp01(age / LandTime) : 0f;
            mark.localScale = Vector3.Scale(_ring.transform.localScale, new(1f - LandDepth * press, 1f + LandDepth * press, 1f));
            return -dir * (LandKick * press);
        }

        private async UniTask ShowSpirit()
        {
            _hint.gameObject.SetActive(true);
            _mouseRing.SetActive(false);
            await Tween(SpiritTime, time =>
            {
                float rise = Smooth(time / SpiritTime);
                Vector3 home = SpiritHome(time);
                home.y += Mathf.Lerp(SpiritStart - SpiritEnd, 0f, rise);
                _fx.ShowSpirit(home, rise);
                _hint.transform.position = HintPos(home);
                Alpha(_hint, Mathf.InverseLerp(HintFadeStart, HintFadeEnd, rise));
            });
        }

        private async UniTask Absorb()
        {
            float held = 0f;
            float pull = 0f;
            float time = SpiritTime;
            while (true)
            {
                await UniTask.Yield(_token, cancelImmediately: true);
                bool pressed = _ball.ChargeHeld;
                _mouseRing.SetActive(pressed);
                _ball.ShowCharge(pressed);

                if (pressed)
                    held = Mathf.Min(held + Time.deltaTime, ChargeTime);
                else if (held >= ChargeTime)
                    break;
                else
                    held = 0f;

                time += Time.deltaTime;
                float speed = pressed ? 1f / ChargeTime : ChargeFall;
                pull = Mathf.MoveTowards(pull, held / ChargeTime, speed * Time.deltaTime);
                PullSpirit(pull, time);
            }

            PullSpirit(1f, time);
            _hint.gameObject.SetActive(false);
        }

        private void PullSpirit(float pull, float time)
        {
            Vector3 home = SpiritHome(time);
            Vector3 center = _ball.transform.position;
            Vector3 spirit = Vector3.Lerp(home, center, pull);
            _hint.transform.position = HintPos(home);
            float scale = Mathf.Lerp(1f, SpiritShrink, pull);
            float fade = 1f - Smooth(Mathf.InverseLerp(SpiritFade, 1f, pull));
            _view.orthographicSize = _viewSize - ViewZoom * pull;
            _fx.Absorb(spirit, center, scale, fade, pull);
            _ball.SetBlue(pull);
            _ball.SetZoom(Mathf.Lerp(SmallZoom, ChargedZoom, pull));
            _ball.Sway = BallSway * (1f - pull);
            _ball.Pulse = BallPulse * (1f - pull);

            float gap = GateTravel * Smooth(pull / GateTime);
            for (int i = 0; i < _guards.Count; i++)
            {
                Guard guard = _guards[i];
                Vector2 offset = i < 2 ? Vector2.right * (i == 0 ? -gap : gap) : Shake(time + i) * (GuardShake * pull);
                guard.Render.transform.position = guard.Pos + (Vector3)offset;
            }
        }

        private async UniTask Awaken()
        {
            Vector3 center = _ball.transform.position;
            Time.timeScale = SlowScale;
            await Tween(PeakTime, time =>
            {
                float charge = Smooth(time / PeakTime);
                _ball.SetZoom(Mathf.Lerp(ChargedZoom, CompressedZoom, charge));
                _fx.Peak(center, charge);
            }, unscaled: true);
            Time.timeScale = 1f;

            _burst.gameObject.SetActive(true);
            _fx.Burst(center);

            for (int i = 0; i < _guards.Count; i++)
            {
                Guard guard = _guards[i];
                guard.Pos = guard.Render.transform.position;
                guard.Angle += RingTurn * CloseTime;
                guard.Velocity = ((Vector2)(guard.Pos - center)).normalized * UnityEngine.Random.Range(SpeedMin, SpeedMax);
                guard.Spin = (i & 1) == 0 ? GuardSpin : -GuardSpin;
            }

            await Tween(LaunchTime, time =>
            {
                _fx.Wake(center, time);
                LaunchGuards(time);
                Offset(Shake(time) * (WakeShake * (1f - Mathf.Clamp01(time / ShakeTime))));

                float zoom = time <= PunchTime
                    ? Mathf.Lerp(CompressedZoom, PunchZoom, Smooth(time / PunchTime))
                    : Mathf.LerpUnclamped(PunchZoom, RestZoom, Back(Mathf.InverseLerp(PunchTime, LaunchTime, time)));
                _ball.SetZoom(zoom);
            });

        }

        private async UniTask Exile()
        {
            Vector3 center = _ball.transform.position;
            await Tween(ExileTime, time =>
            {
                LaunchGuards(time + LaunchTime);
                float radius = FrameRadius();
                for (int i = 0; i < _parts.Length; i++)
                    ThrowPart(_parts[i], i, time, radius);

                float rate = Mathf.InverseLerp(ExileTime - DiskTime, ExileTime, time);
                _fx.Exile(center, time + LaunchTime, radius * DiskPad * rate * rate, rate);
            });

            Alpha(_blue, 1f);
            _ball.SetVisible(false);
            _ball.CanAim = true;
            _iris.gameObject.SetActive(false);
        }

        private void LaunchGuards(float time)
        {
            float half = _viewSize + WakeShake;
            for (int i = _guards.Count - 1; i >= 0; i--)
            {
                Guard guard = _guards[i];
                Transform mark = guard.Render.transform;
                mark.position = guard.Pos + (Vector3)(guard.Velocity * time);
                mark.rotation = Quaternion.Euler(0f, 0f, guard.Angle + guard.Spin * time);
                Bounds bounds = guard.Render.bounds;
                Vector3 gap = bounds.center - _viewPos;
                if (Mathf.Abs(gap.x) <= half * _view.aspect + bounds.extents.x && Mathf.Abs(gap.y) <= half + bounds.extents.y)
                    continue;

                Remove(guard.Render);
                _guards.RemoveAt(i);
            }
        }

        private void ThrowPart(Part part, int index, float time, float radius)
        {
            float age = time - PartRattle - index * PartGap;
            Transform mark = part.Render.transform;
            if (age < 0f)
            {
                float shake = PartShake * (1f - Smooth(time / PartRattle));
                mark.position = part.Pos + (Vector3)(Shake(time + index) * shake);
                return;
            }

            float rate = Mathf.Clamp01(age / PartTime);
            mark.position = part.Pos + (Vector3)part.Dir * ((radius + part.Reach) * rate * rate);
            float turn = (part.Dir.x + part.Dir.y) * PartSpin * rate;
            mark.rotation = part.Turn * Quaternion.Euler(0f, 0f, turn);
            if (rate >= 1f)
                mark.gameObject.SetActive(false);
        }

        private void Restore(bool finished)
        {
            Time.timeScale = 1f;
            _fx.Dispose();
            foreach (Guard guard in _guards)
                Remove(guard.Render);

            foreach (Part part in _parts)
            {
                Transform mark = part.Render.transform;
                mark.gameObject.SetActive(!finished && part.Active);
                mark.SetPositionAndRotation(part.Pos, part.Turn);
                part.Render.color = part.Tint;
            }

            for (int i = 0; i < _brains.Length; i++)
                _brains[i].enabled = _brainEnabled[i];

            Offset(Vector2.zero);
            _view.orthographicSize = _viewSize;
            _burst.gameObject.SetActive(true);
            _iris.gameObject.SetActive(false);
            _hint.gameObject.SetActive(false);
            _mouseRing.SetActive(false);
            _ball.ShowCharge(false);
            _ball.Sway = 0f;
            _ball.Pulse = 0f;
            if (!finished)
            {
                _ball.SetBlue(0f);
                _ball.SetZoom(_ballZoom);
            }
        }

        private static Part Capture(GameObject part, bool wall)
        {
            SpriteRenderer render = part.GetComponent<SpriteRenderer>();
            Transform mark = part.transform;
            Vector3 pos = mark.position;
            Vector2 dir = wall ? Vector2.up * Mathf.Sign(pos.y) : Vector2.right * Mathf.Sign(pos.x);
            return new() { Render = render, Pos = pos, Turn = mark.rotation, Tint = render.color,
                Dir = dir, Reach = render.bounds.extents.magnitude, Active = part.activeSelf };
        }

        private float EntryDist(Vector2 dir)
        {
            float width = _viewSize * _view.aspect + ScreenPad;
            float height = _viewSize + ScreenPad;
            return Mathf.Max(EntryRadius, 1f / Mathf.Max(Mathf.Abs(dir.x) / width, Mathf.Abs(dir.y) / height));
        }

        private float FrameRadius() => new Vector2(
            _viewSize * _view.aspect + Mathf.Abs(_viewPos.x), _viewSize + Mathf.Abs(_viewPos.y)).magnitude;

        private void Offset(Vector2 shake) => _view.transform.position = _viewPos + (_shake ? (Vector3)shake : Vector3.zero);

        private static Vector2 Direction(float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            return new(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private static Vector2 Shake(float time) => new(.8f * Mathf.Sin(time * ShakeX), .6f * Mathf.Sin(time * ShakeY));

        private static bool Flicker(float time)
        {
            foreach (Vector2 span in Flickers)
            {
                if (time >= span.x && time < span.y)
                    return true;
            }

            return false;
        }

        private static Vector3 SpiritHome(float time) => new(0f, SpiritEnd + BobHeight * Mathf.Sin(time * BobRate), 0f);

        private static Vector3 HintPos(Vector3 home) => home + new Vector3(HintSide, HintLift, 0f);

        private static void Alpha(SpriteRenderer render, float alpha)
        {
            Color tint = render.color;
            tint.a = alpha;
            render.color = tint;
        }

        private static void Remove(SpriteRenderer render)
        {
            render.gameObject.SetActive(false);
            Object.Destroy(render.gameObject);
        }

        private static float Smooth(float rate)
        {
            rate = Mathf.Clamp01(rate);
            return rate * rate * (3f - 2f * rate);
        }

        private static float Back(float rate)
        {
            float tail = rate - 1f;
            return 1f + tail * tail * ((FlyBack + 1f) * tail + FlyBack);
        }

        private async UniTask Hold(float seconds)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until && !(_canSkip && _skip()))
                await UniTask.Yield(_token, cancelImmediately: true);
        }

        private async UniTask Tween(float seconds, Action<float> frame, bool unscaled = false)
        {
            for (float time = 0f; time < seconds && !(_canSkip && _skip()); time += unscaled ? Time.unscaledDeltaTime : Time.deltaTime)
            {
                frame(time);
                await UniTask.Yield(_token, cancelImmediately: true);
            }

            frame(seconds);
        }
    }
}
