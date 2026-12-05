using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class LevelBodies
    {
        private enum State
        {
            Home,
            Target,
            Ridden,
            Thrown,
            Gone
        }

        private sealed class Body
        {
            public SpriteRenderer Render;
            public FoeFrames Frames;
            public Vector2 Extents;
            public Vector2 Home;
            public Vector3 GrabPos;
            public Vector2 Velocity;
            public float Phase;
            public float Nest;
            public float FxAt;
            public int BreakFrame;
            public bool Borrowed;
            public LevelFoes.Foe Foe;
            public State Mode;

            public bool Turret => Borrowed && Foe.Turret;
            public bool Bat => Borrowed && Foe.Bat;
            public bool Bomber => Borrowed && Foe.Bomber;
            public float Scale => Size * (Borrowed ? Foe.Size : 1f);
        }

        public const float Size = .7f;
        private const float BobHeight = .3f * LevelMap.Tile;
        private const float BobPeriod = 2f;
        private const float PhaseGap = 2.4f;
        private const float ThrowMul = 1.5f;
        private const float ThrowTime = .6f;
        private const float NestTime = 1.5f;
        private const float GrabShake = .03f;
        private const float GrabRate = 24f;
        private const float GrabPunch = 1.15f;
        private const float PunchTime = .1f;
        private const float GoldTime = .37f;
        private const float SquashTime = .2f;
        private const float SquashDepth = .25f;
        private const float CrouchDepth = .15f;
        private const float ThrowSpin = 720f;
        private const float ThrowPunch = 1.15f;
        private const float KickLeave = .06f;
        private const float LeaveKickTime = .1f;
        private const float RideFaceGap = .05f;

        public static readonly Color Tint = Color.white;
        private static readonly Color GoldColor = new(1f, .85f, .3f, 1f);

        private readonly List<Body> _bodies = new();
        private readonly SpriteRenderer _marker;
        private readonly Sprite[] _frames;
        private readonly LevelRunner _level;
        private readonly LevelLight _lights;
        private readonly WallSquash _wallSquash = new();
        private Quaternion _rideRotation;
        private int _rider = -1;
        private int _target = -1;

        public Sprite Sprite => _frames[0];

        public FoeTraits Traits { get; } = new();

        public bool Riding => _rider >= 0;

        public bool MountedTurret => Riding && _bodies[_rider].Turret;

        public bool MountedBat => Riding && _bodies[_rider].Bat;

        public Vector2 TargetPos => _bodies[_target].Render.transform.position;

        public bool ChasingBat => _target >= 0 && _bodies[_target].Bat;

        public LevelBodies(SpriteRenderer marker, Sprite[] frames, LevelRunner level, LevelLight lights)
        {
            _marker = marker;
            _frames = frames;
            _level = level;
            _lights = lights;
        }

        public void Place(Vector2 pos)
        {
            SpriteRenderer mark = Object.Instantiate(_marker, _level.transform);
            mark.sprite = Sprite;
            mark.color = Tint;
            FoeFrames frames = new(mark, _frames, pos);
            Body shell = new() { Render = mark, Frames = frames, Extents = frames.Extents, Home = pos, Phase = _bodies.Count * PhaseGap };
            _bodies.Add(shell);
            Restore(shell);
            _lights.Cast(mark);
        }

        public bool InRange(Vector2 pos, float radius)
        {
            foreach (Body shell in _bodies)
            {
                if (shell.Mode == State.Home && ((Vector2)shell.Render.transform.position - pos).sqrMagnitude <= radius * radius)
                    return true;
            }

            return _level.Foes.InRange(pos, radius);
        }

        public bool IsTarget(Transform mark)
        {
            foreach (Body shell in _bodies)
            {
                if (shell.Mode == State.Home && shell.Render.transform == mark)
                    return true;
            }

            return _level.Foes.IsTarget(mark);
        }

        public bool TryLaunch(Transform mark, Vector2 from, Vector2 dashVelocity)
        {
            for (int i = 0; i < _bodies.Count; i++)
            {
                Body shell = _bodies[i];
                if (shell.Mode != State.Home || shell.Render.transform != mark)
                    continue;

                Launch(shell, from, dashVelocity);
                return true;
            }

            if (!_level.Foes.TryClaim(mark, out LevelFoes.Foe foe))
                return false;

            Body claimed = new() { Render = foe.Render, Extents = foe.Frames.Extents, Borrowed = true, Foe = foe };
            _bodies.Add(claimed);
            Launch(claimed, from, dashVelocity);
            return true;
        }

        public void Arrive()
        {
            Body shell = _bodies[_target];
            _level.Marks.Remove(shell.Render.transform);
            shell.Mode = State.Ridden;
            shell.FxAt = Time.time;
            if (shell.Borrowed)
            {
                _level.Foes.ArriveClaim(shell.Foe);
                shell.Render.color = Tint;
            }

            _wallSquash.Clear();
            _rideRotation = shell.Render.transform.localRotation;
            _rider = _target;
            _target = -1;
            Traits.Mount(shell.Borrowed ? shell.Foe.Kind : LevelFoes.Kind.Walker);
        }

        public float FollowRider(Vector3 pos, float zoom, bool visible, float crouch, float headingX)
        {
            Body shell = _bodies[_rider];
            SpriteRenderer render = shell.Render;
            render.enabled = visible;
            if (shell.Turret)
                return FoeFrames.WorldHeight(render.transform, shell.Extents);

            float age = Time.time - shell.FxAt;
            float rate = Mathf.Clamp01(age / SquashTime);
            float rest = 1f - rate;
            float squash = SquashDepth * Mathf.Cos(rate * (2f * Mathf.PI)) * rest * rest;
            float crouchScale = 1f - CrouchDepth * crouch;
            Transform mark = render.transform;
            mark.localScale = new Vector3(1f + squash, (1f - squash) * crouchScale, 1f) * (shell.Scale * zoom * Traits.Size);
            if (!shell.Bat)
            {
                FoeFrames.Face(render, headingX, RideFaceGap);
                mark.position = pos;
                mark.localRotation = _rideRotation;
                _wallSquash.Apply(mark);
            }

            render.color = Color.Lerp(GoldColor, Tint, age / GoldTime);
            return FoeFrames.WorldHeight(mark, shell.Extents) / crouchScale;
        }

        public void SquashWall(Vector2 normal, bool dash) => _wallSquash.Play(normal, dash);

        public void CarryBat(PlayerBall player, float delta)
        {
            if (!MountedBat)
                return;

            LevelFoes.Foe bat = _bodies[_rider].Foe;
            int steps = bat.Path.Steps(delta);
            for (int i = 0; i < steps; i++)
            {
                float rate = _level.Gimmicks.Traps.SpeedAt(bat.Render.transform.position);
                bat.Path.Step(bat.Render, delta * rate / steps);
                Vector2 pos = bat.Render.transform.position;
                if (player.Active)
                    _level.Gimmicks.MoveBall(player, ref pos);
                player.transform.position = pos;
                if (!MountedBat || player.Active && !player.HazardSafe && !_level.Invincible &&
                    _level.Gimmicks.Traps.Lethal(pos, _level.BodyReach))
                    break;
            }
        }

        public void WarpRider(Vector2 pos)
        {
            if (!Riding)
                return;

            Body shell = _bodies[_rider];
            if (shell.Bat)
                shell.Foe.Path.Shift(pos - (Vector2)shell.Render.transform.position);
            shell.Render.transform.position = pos;
        }

        public void CancelTarget()
        {
            _bodies.RemoveAt(_target);
            _target = -1;
        }

        public void ThrowRider(Vector2 from, Vector2 dashVelocity)
        {
            if (!Riding)
                return;

            Traits.Clear();
            Body shell = _bodies[_rider];
            if (shell.Turret)
            {
                _bodies.RemoveAt(_rider);
                _rider = -1;
                _level.Foes.ReleaseTurret();
                return;
            }

            _rider = -1;
            shell.Mode = State.Thrown;
            if (shell.Borrowed)
                shell.Foe.Mode = LevelFoes.State.Thrown;
            shell.Nest = NestTime;
            shell.FxAt = Time.time;
            shell.Velocity = dashVelocity * ThrowMul;
            shell.Render.transform.position = from;
            shell.Render.transform.localRotation = _rideRotation;
            shell.Render.transform.localScale = Vector3.one * (shell.Scale * ThrowPunch);
            FoeFrames.Face(shell.Render, shell.Velocity.x, 0f);
            if (!shell.Borrowed)
                shell.Frames.Hit(false);

            shell.Render.color = Tint;
            shell.Render.enabled = true;
            _level.Kick(KickLeave, LeaveKickTime);
        }

        public bool BreakRider(Vector2 pos)
        {
            if (!Riding)
                return false;

            Traits.Clear();
            Body shell = _bodies[_rider];
            _rider = -1;
            shell.Nest = NestTime;
            Break(shell, pos);
            return true;
        }

        public void Step(float delta, Vector2 player)
        {
            foreach (Body shell in _bodies)
            {
                if (!shell.Borrowed)
                    StepFrames(shell, delta);

                switch (shell.Mode)
                {
                    case State.Home:
                        shell.Render.transform.position = Position(shell);
                        FoeFrames.Face(shell.Render, player.x - shell.Home.x);
                        break;

                    case State.Target when !shell.Turret && !shell.Bat:
                        StepTarget(shell);
                        break;

                    case State.Thrown:
                        if (shell.Bomber)
                            StepBomb(shell, delta);
                        else
                        {
                            StepThrown(shell, Mathf.Min(delta, shell.Nest - (NestTime - ThrowTime)));
                            StepNest(shell, delta);
                        }
                        break;

                    case State.Gone when !shell.Borrowed:
                        StepNest(shell, delta);
                        break;
                }
            }
            ReleaseSpent();
        }

        public void Reset()
        {
            Traits.Clear();
            _rider = -1;
            _target = -1;
            _bodies.RemoveAll(shell => shell.Borrowed);
            foreach (Body shell in _bodies)
            {
                _level.Marks.Remove(shell.Render.transform);
                Restore(shell);
            }
        }

        public void Clear()
        {
            Traits.Clear();
            _rider = -1;
            _target = -1;
            foreach (Body shell in _bodies)
            {
                if (shell.Borrowed)
                    continue;

                _level.Marks.Remove(shell.Render.transform);
                shell.Render.gameObject.SetActive(false);
                Object.Destroy(shell.Render.gameObject);
            }

            _bodies.Clear();
        }

        private void ReleaseSpent()
        {
            for (int i = _bodies.Count - 1; i >= 0; i--)
            {
                if (!_bodies[i].Borrowed || _bodies[i].Mode != State.Gone)
                    continue;

                _bodies.RemoveAt(i);
                if (_target > i)
                    _target--;
                if (_rider > i)
                    _rider--;
            }
        }

        private void Launch(Body shell, Vector2 from, Vector2 dashVelocity)
        {
            ThrowRider(from, dashVelocity);
            _target = _bodies.IndexOf(shell);
            shell.Mode = State.Target;
            shell.FxAt = Time.time;
            shell.GrabPos = shell.Render.transform.position;
            if (!shell.Turret && !shell.Bat)
                StepTarget(shell);
        }

        private static void StepTarget(Body shell)
        {
            float age = Time.time - shell.FxAt;
            float shake = Mathf.Sin(age * (GrabRate * 2f * Mathf.PI)) * GrabShake;
            shell.Render.transform.position = shell.GrabPos + Vector3.right * shake;
            shell.Render.transform.localScale = Vector3.one * (shell.Scale * Mathf.Lerp(GrabPunch, 1f, age / PunchTime));
        }

        private static void StepFrames(Body shell, float delta)
        {
            if (shell.Mode == State.Gone)
            {
                if (shell.BreakFrame != Time.frameCount && shell.Render.gameObject.activeSelf)
                    shell.Render.gameObject.SetActive(false);

                return;
            }

            bool thrown = shell.Mode == State.Thrown;
            shell.Frames.Step(delta, !thrown, thrown, -1);
        }

        private void StepBomb(Body shell, float delta)
        {
            float step = Mathf.Min(delta, shell.Foe.Clock);
            bool expired = _level.Foes.Burn(shell.Foe, step);
            StepThrown(shell, step);
            if (expired && shell.Mode == State.Thrown)
                Break(shell, shell.Render.transform.position);
        }

        private void StepThrown(Body shell, float delta)
        {
            Vector2 pos = shell.Render.transform.position;
            if (_level.StepShot(ref pos, shell.Velocity, delta, true, shell.Bomber))
            {
                Break(shell, pos);
                return;
            }

            Transform mark = shell.Render.transform;
            mark.position = pos;
            mark.Rotate(0f, 0f, -Mathf.Sign(shell.Velocity.x) * ThrowSpin * delta);
            float age = Time.time - shell.FxAt;
            mark.localScale = Vector3.one * (shell.Scale * Mathf.Lerp(ThrowPunch, 1f, age / PunchTime));
        }

        private void StepNest(Body shell, float delta)
        {
            shell.Nest -= delta;
            if (shell.Mode == State.Thrown && shell.Nest <= NestTime - ThrowTime)
                Break(shell, shell.Render.transform.position);

            if (!shell.Borrowed && shell.Nest <= 0f)
                Restore(shell);
        }

        private void Break(Body shell, Vector2 pos)
        {
            shell.Mode = State.Gone;
            if (shell.Borrowed)
                _level.Foes.Lose(shell.Foe, pos);
            else
            {
                shell.BreakFrame = Time.frameCount;
                shell.Render.transform.position = pos;
                shell.Frames.Hit(true);
            }

            if (!shell.Bomber)
                _level.BreakBody(pos);
        }

        private void Restore(Body shell)
        {
            shell.Mode = State.Home;
            shell.Render.transform.position = Position(shell);
            shell.Render.transform.localRotation = _marker.transform.localRotation;
            shell.Render.transform.localScale = Vector3.one * Size;
            shell.Render.flipX = false;
            shell.Frames.Reset(true);
            shell.Render.color = Tint;
            shell.Render.enabled = true;
            shell.Render.gameObject.SetActive(true);
            _level.Marks.Add(shell.Render.transform);
        }

        private static Vector2 Position(Body shell) =>
            shell.Home + Vector2.up * (Mathf.Sin(Time.time * (2f * Mathf.PI / BobPeriod) + shell.Phase) * BobHeight);
    }
}
