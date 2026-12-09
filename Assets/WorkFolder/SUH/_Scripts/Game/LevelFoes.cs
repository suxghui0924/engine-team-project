using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class LevelFoes
    {
        internal enum State
        {
            Hostile,
            Claimed,
            Ridden,
            Thrown,
            Flying,
            Gone
        }

        internal enum Kind
        {
            Walker, Guard, Shield, Turret, Bat, Charger, Bomber, Puffer, Phantom, Sniper, Splitter, Small, Hive,
            Relay, Bouncy, Reverse, Slow, Anchor, Mini
        }

        internal sealed class Foe
        {
            public SpriteRenderer Render;
            public FoeFrames Frames;
            public Transform Tag;
            public SpriteRenderer TagRender;
            public float TagBlend;
            public Vector2 Home;
            public Vector2 Velocity;
            public Vector2 TagVelocity;
            public float Flight;
            public float TagLife;
            public int HitFrame;
            public float StartAngle;
            public float Angle;
            public float Spin;
            public float Flinch;
            public bool Grace;
            public Kind Kind;
            public TurretGun Gun;
            public FoePatrol Patrol;
            public FoeFlight Path;
            public SniperGun Sniper;
            public ChargerRun Charger;
            public WispHive Hive;
            public Foe Left;
            public Foe Right;
            public State Mode;
            public float Period;
            public float Clock;
            public float Blink;
            public float Respawn;
            public int Warning;
            public bool Inflated;
            public bool Phased;

            public bool Bat => Kind == Kind.Bat;
            public bool Bomber => Kind == Kind.Bomber;
            public bool Turret => Kind == Kind.Turret;
            public bool Variant => Kind is Kind.Relay or Kind.Bouncy or Kind.Reverse or Kind.Slow or Kind.Anchor or Kind.Mini;
            public bool Walker => Kind is Kind.Walker or Kind.Splitter or Kind.Small || Variant;
            public bool Tagged => Kind is Kind.Walker or Kind.Small or Kind.Puffer || Bat || Bomber || Variant;
            public float Size => Kind == Kind.Small ? .6f : Kind == Kind.Puffer && Inflated ? 1.35f : 1f;
        }

        internal const float WalkerReach = .34f;
        private const float GuardMul = 1.2f;
        private const float KnockMul = .9f;
        private const float KnockTime = .48f;
        private const float TagGap = .055f;
        private const float TagBlendTime = .12f;
        private const float TagBob = .035f;
        private const float TagTime = .55f;
        private const float TagGravity = 10f;
        private const float TagSpin = -240f;
        private const float ShieldCone = .5f;
        private const float FlinchTime = .16f;
        private const float FlinchAngle = 8f;
        private const float RespawnTime = 3f;
        private const float PatrolSpan = 3f * LevelMap.Tile;
        private static readonly Vector2 TagKick = new(.85f, 2.2f);
        private static readonly Color TagIdle = new(.42f, .4f, .45f, .75f);

        private readonly List<Foe> _foes = new();
        private readonly SpriteRenderer _marker;
        private readonly Sprite[] _walker;
        private readonly Sprite[] _guard;
        private readonly FoeSheets _sheets;
        private readonly LevelRunner _level;
        private readonly LevelLight _lights;
        private readonly PlayerBall _ball;
        private int _mounted = -1;

        public LevelFoes(SpriteRenderer marker, Sprite[] walker, Sprite[] guard, FoeSheets sheets, LevelRunner level,
            LevelLight lights, PlayerBall ball)
        {
            _marker = marker;
            _walker = walker;
            _guard = guard;
            _sheets = sheets;
            _level = level;
            _lights = lights;
            _ball = ball;
        }

        public void PlaceWalker(Vector2 pos, Vector2 limits)
        {
            Foe foe = MakeWalker(Kind.Walker, pos, _walker, limits);
            Restore(foe);
        }

        public void PlaceGuard(Vector2 pos) => Restore(Make(Kind.Guard, pos, _guard));

        public void PlaceShield(Vector2 pos, Sprite[] frames, float angle, float spin)
        {
            Foe foe = Make(Kind.Shield, pos, frames);
            foe.StartAngle = angle;
            foe.Spin = spin;
            Restore(foe);
        }

        public void PlaceTurret(Vector2 pos, Sprite[] frames, float interval)
        {
            Foe foe = Make(Kind.Turret, pos, frames);
            foe.Gun = new TurretGun(foe.Render, _level.Shots, interval);
            Restore(foe);
        }

        public void Place(LevelSpawn spawn)
        {
            Vector2 pos = _level.World(spawn.Pos);
            Foe foe;
            switch (spawn.Token)
            {
                case "F":
                case "J":
                    bool bat = spawn.Token == "F";
                    foe = Make(bat ? Kind.Bat : Kind.Phantom, pos, bat ? _sheets.BatFrames : _sheets.PhantomFrames);
                    foe.Path = new FoeFlight(pos, _level.World(spawn.Pair(3)), spawn.Number(5), bat);
                    break;
                case "Q":
                    foe = Make(Kind.Charger, pos, _sheets.ChargerFrames);
                    foe.Charger = new ChargerRun(_level, foe.Render, pos, spawn.Number(3));
                    break;
                case "O":
                    foe = Make(Kind.Bomber, pos, _sheets.BomberFrames);
                    foe.Period = spawn.Number(3) > 0f ? spawn.Number(3) : 2.5f;
                    break;
                case "V":
                    foe = Make(Kind.Puffer, pos, _sheets.PufferFrames);
                    foe.Period = spawn.Number(3) > 0f ? spawn.Number(3) : 1.4f;
                    break;
                case "L":
                    foe = Make(Kind.Sniper, pos, _sheets.SniperFrames);
                    foe.Sniper = new SniperGun(foe.Render, _level.Shots);
                    break;
                case "Y":
                    Vector2 limits = Vector2.one * _level.World(Vector2.zero).x + spawn.Pair(3) * LevelMap.Tile;
                    foe = MakeWalker(Kind.Splitter, pos, _sheets.SplitterFrames, limits);
                    foe.Left = MakeWalker(Kind.Small, pos, _sheets.SplitterFrames, limits);
                    foe.Right = MakeWalker(Kind.Small, pos, _sheets.SplitterFrames, limits);
                    Hide(foe.Left);
                    Hide(foe.Right);
                    break;
                case "I":
                    foe = Make(Kind.Hive, pos, _sheets.HiveFrames);
                    foe.Hive = new WispHive(_level, _marker, _sheets.WispFrames, pos, spawn.Number(3), (int)spawn.Number(4), _lights);
                    break;
                case "RL": foe = MakeVariant(Kind.Relay, pos, _sheets.RelayFrames); break;
                case "BN": foe = MakeVariant(Kind.Bouncy, pos, _sheets.BouncyFrames); break;
                case "RV": foe = MakeVariant(Kind.Reverse, pos, _sheets.ReverseFrames); break;
                case "SW": foe = MakeVariant(Kind.Slow, pos, _sheets.SlowFrames); break;
                case "AN": foe = MakeVariant(Kind.Anchor, pos, _sheets.AnchorFrames); break;
                case "MI": foe = MakeVariant(Kind.Mini, pos, _sheets.MiniFrames); break;
                default:
                    return;
            }
            Restore(foe);
        }

        public bool InRange(Vector2 pos, float radius)
        {
            foreach (Foe foe in _foes)
            {
                if (Claimable(foe) && ((Vector2)foe.Render.transform.position - pos).sqrMagnitude <= radius * radius)
                    return true;
            }
            return false;
        }

        public bool IsTarget(Transform mark) => FindTarget(mark) >= 0;

        public bool TryClaim(Transform mark, out Foe foe)
        {
            int index = FindTarget(mark);
            if (index < 0)
            {
                foe = default;
                return false;
            }

            foe = _foes[index];
            foe.Mode = State.Claimed;
            foe.Warning = -1;
            _level.Marks.Remove(mark);
            return true;
        }

        public void ArriveClaim(Foe foe)
        {
            foe.Mode = State.Ridden;
            if (foe.Kind == Kind.Reverse)
                foe.Render.flipY = false;
            if (foe.Turret)
            {
                _mounted = _foes.IndexOf(foe);
                foe.Gun.Reset();
            }
            else
                DropTag(foe);

            if (foe.Bomber)
                foe.Clock = foe.Period;
        }

        public void ControlTurret(Vector2 mouse, bool fire) => _foes[_mounted].Gun.Control(mouse, fire);

        public void ReleaseTurret()
        {
            Foe foe = _foes[_mounted];
            Vector2 pos = foe.Render.transform.position;
            _mounted = -1;
            Restore(foe);
            foe.Render.transform.position = pos;
            foe.Grace = true;
        }

        public void Lose(Foe foe, Vector2 pos)
        {
            if (foe.Turret)
                _mounted = -1;

            bool burst = foe.Kind == Kind.Puffer && foe.Inflated;
            if (burst)
            {
                foe.Render.transform.position = pos;
                KnockDown(foe, Vector2.up * LevelMap.Tile * 4f);
                foe.Render.enabled = true;
                foe.Respawn = RespawnTime;
                return;
            }

            Hide(foe);
            if (!foe.Bomber)
                return;

            foe.Respawn = RespawnTime;
            Blast(pos);
        }

        public bool Burn(Foe foe, float delta)
        {
            foe.Clock -= delta;
            foe.Blink += delta / Mathf.Lerp(.035f, .18f, Mathf.Clamp01(foe.Clock / foe.Period));
            foe.Warning = FoeFrames.Blink(foe.Blink);
            return foe.Clock <= 0f;
        }

        public bool Touch(Vector2 pos, float radius)
        {
            foreach (Foe foe in _foes)
            {
                if (foe.Mode != State.Hostile || foe.Grace)
                    continue;
                if (foe.Kind == Kind.Hive && foe.Hive.Hit(pos, radius, false))
                    return true;
                if (foe.Kind == Kind.Puffer && !foe.Inflated || foe.Kind == Kind.Phantom && foe.Phased)
                    continue;
                if (Overlaps(foe, pos, radius))
                    return true;
            }
            return false;
        }

        public bool Knock(Vector2 pos, Vector2 velocity, float radius, bool turretShot = false)
        {
            foreach (Foe foe in _foes)
            {
                if (!Vulnerable(foe) || turretShot && foe.Turret)
                    continue;
                if (foe.Kind == Kind.Hive && foe.Hive.Hit(pos, radius, true))
                    return true;
                if (!Overlaps(foe, pos, radius))
                    continue;

                if (foe.Kind == Kind.Shield && Blocks(foe.Angle, velocity))
                {
                    foe.Flinch = FlinchTime;
                    foe.Frames.Block();
                }
                else
                    KnockDown(foe, velocity);
                return true;
            }
            return false;
        }

        public bool BombContact(Vector2 pos, float radius)
        {
            foreach (Foe foe in _foes)
            {
                if (Vulnerable(foe) && (Overlaps(foe, pos, radius) || foe.Kind == Kind.Hive && foe.Hive.Hit(pos, radius, false)))
                    return true;
            }
            return false;
        }

        public void Step(float delta, Vector2 player, float radius, bool active)
        {
            float aimRange = _ball.AimRange;
            bool canAim = _ball.CanAim;
            foreach (Foe foe in _foes)
            {
                if (foe.Respawn > 0f)
                {
                    foe.Respawn -= delta;
                    if (foe.Respawn <= 0f)
                        Restore(foe);
                }

                if (foe.Grace && !Overlaps(foe, player, radius))
                    foe.Grace = false;

                switch (foe.Mode)
                {
                    case State.Hostile:
                        StepHostile(foe, delta, player, active);
                        break;
                    case State.Claimed:
                    case State.Ridden:
                        if (foe.Bat && foe.Mode == State.Claimed)
                            foe.Path.Step(foe.Render, delta);
                        else if (foe.Kind == Kind.Puffer)
                            StepPuffer(foe, delta);
                        else if (foe.Bomber && foe.Mode == State.Ridden && Burn(foe, delta))
                            _level.PopRider();
                        break;
                    case State.Flying when foe.HitFrame != Time.frameCount:
                        Fly(foe, delta);
                        break;
                }

                if (foe.TagLife > 0f)
                    FlyTag(foe, delta);
                else if (foe.Tagged)
                    StepTag(foe, player, canAim, aimRange, delta);

                if (foe.Mode == State.Gone)
                    continue;
                bool loop = !foe.Walker || foe.Mode == State.Hostile && foe.Patrol.Moving || foe.Mode == State.Ridden;
                foe.Frames.Step(delta, loop, foe.Mode == State.Flying, foe.Warning);
            }
        }

        public void Reset()
        {
            _mounted = -1;
            foreach (Foe foe in _foes)
            {
                _level.Marks.Remove(foe.Render.transform);
                if (foe.Kind == Kind.Small)
                    Hide(foe);
                else
                    Restore(foe);
            }
        }

        public void Clear()
        {
            _mounted = -1;
            foreach (Foe foe in _foes)
            {
                _level.Marks.Remove(foe.Render.transform);
                if (foe.Kind == Kind.Hive)
                    foe.Hive.Clear();
                if (foe.Tagged)
                    Remove(foe.Tag.gameObject);
                Remove(foe.Render.gameObject);
            }
            _foes.Clear();
        }

        private Foe Make(Kind kind, Vector2 pos, Sprite[] frames)
        {
            SpriteRenderer render = Mark(frames[0]);
            _lights.Cast(render);
            Foe foe = new() { Kind = kind, Render = render, Frames = new FoeFrames(render, frames, pos), Home = pos };
            if (foe.Tagged)
            {
                SpriteRenderer tag = Mark(_sheets.TagSprite);
                tag.sortingOrder = render.sortingOrder + 2;
                foe.TagRender = tag;
                foe.Tag = tag.transform;
            }
            _foes.Add(foe);
            return foe;
        }

        private Foe MakeWalker(Kind kind, Vector2 pos, Sprite[] frames, Vector2 limits)
        {
            Foe foe = Make(kind, pos, frames);
            foe.Patrol = new FoePatrol(_level.Ground, foe.Render, limits, foe.Size, kind == Kind.Small ? 1.6f : 1f);
            return foe;
        }

        private Foe MakeVariant(Kind kind, Vector2 pos, Sprite[] frames)
        {
            Foe foe = Make(kind, pos, frames);
            float rate = kind == Kind.Reverse ? .35f : kind == Kind.Slow ? .5f : 1f;
            foe.Patrol = new FoePatrol(_level.Ground, foe.Render, new Vector2(pos.x - PatrolSpan, pos.x + PatrolSpan), foe.Size, rate);
            return foe;
        }

        private int FindTarget(Transform mark)
        {
            for (int i = 0; i < _foes.Count; i++)
            {
                Foe foe = _foes[i];
                if (Claimable(foe) && foe.Render.transform == mark)
                    return i;
            }
            return -1;
        }

        private static bool Claimable(Foe foe) =>
            foe.Mode == State.Hostile && (foe.Tagged || foe.Turret) && !(foe.Kind == Kind.Puffer && foe.Inflated);

        private static bool Vulnerable(Foe foe) =>
            foe.Mode == State.Hostile && !(foe.Kind == Kind.Phantom && foe.Phased);

        private SpriteRenderer Mark(Sprite sprite)
        {
            SpriteRenderer render = Object.Instantiate(_marker, _level.transform);
            render.sprite = sprite;
            return render;
        }

        private void Restore(Foe foe, int dir = 1)
        {
            foe.Mode = State.Hostile;
            foe.Grace = false;
            foe.Inflated = false;
            foe.Phased = false;
            foe.TagLife = 0f;
            foe.Clock = foe.Kind == Kind.Phantom ? 1.4f : foe.Period;
            foe.Blink = 0f;
            foe.Respawn = 0f;
            foe.Angle = foe.StartAngle;
            foe.Flinch = 0f;
            foe.Warning = -1;
            foe.Render.flipX = false;
            if (foe.Kind == Kind.Reverse)
                foe.Render.flipY = true;
            if (foe.Walker)
                foe.Patrol.Reset(foe.Home, dir);
            foe.Frames.Reset(!foe.Walker || foe.Patrol.Moving);
            if (foe.Kind == Kind.Puffer)
                foe.Frames.Step(0f, false, false, 0);
            foe.Render.color = Color.white;
            foe.Render.transform.position = foe.Home;
            foe.Render.transform.rotation = Quaternion.Euler(0f, 0f, foe.Angle);
            foe.Render.transform.localScale = Vector3.one * (LevelBodies.Size * foe.Size);
            foe.Render.enabled = true;
            foe.Render.gameObject.SetActive(true);
            if (foe.Tagged)
            {
                foe.TagBlend = TagInRange(foe, _ball.transform.position, _ball.CanAim, _ball.AimRange) ? 1f : 0f;
                PositionTag(foe);
                foe.Tag.rotation = Quaternion.identity;
                foe.Tag.gameObject.SetActive(true);
            }
            switch (foe.Kind)
            {
                case Kind.Turret: foe.Gun.Reset(); break;
                case Kind.Charger: foe.Charger.Reset(); break;
                case Kind.Sniper: foe.Sniper.Reset(); break;
                case Kind.Hive: foe.Hive.Clear(); break;
                case Kind.Phantom:
                case Kind.Bat: foe.Path.Reset(); break;
            }
            if (Claimable(foe))
                _level.Marks.Add(foe.Render.transform);
        }

        private void StepHostile(Foe foe, float delta, Vector2 player, bool active)
        {
            if (foe.Walker)
            {
                foe.Patrol.Step(delta);
                return;
            }

            switch (foe.Kind)
            {
                case Kind.Shield:
                    TurnShield(foe, delta);
                    break;
                case Kind.Turret:
                    foe.Gun.Step(player, delta, active && !foe.Grace);
                    foe.Warning = foe.Gun.WarningFrame;
                    break;
                case Kind.Charger:
                    foe.Charger.Step(delta, player, active);
                    foe.Warning = foe.Charger.Frame;
                    break;
                case Kind.Bat:
                    foe.Path.Step(foe.Render, delta);
                    break;
                case Kind.Bomber:
                    foe.Clock += delta;
                    foe.Render.transform.position = foe.Home + Vector2.up * (.05f * Mathf.Sin(foe.Clock * 4f));
                    break;
                case Kind.Puffer:
                    StepPuffer(foe, delta);
                    break;
                case Kind.Phantom:
                    foe.Path.Step(foe.Render, delta);
                    StepPhantom(foe, delta);
                    break;
                case Kind.Sniper:
                    foe.Sniper.Step(delta, player, active);
                    foe.Warning = foe.Sniper.Frame;
                    break;
                case Kind.Hive:
                    foe.Hive.Step(delta, player, active);
                    break;
            }

            if (foe.Kind is Kind.Guard or Kind.Bomber or Kind.Puffer or Kind.Phantom or Kind.Hive or Kind.Sniper)
                FoeFrames.Face(foe.Render, player.x - foe.Render.transform.position.x);
        }

        private void StepPuffer(Foe foe, float delta)
        {
            foe.Clock -= delta;
            if (foe.Clock <= 0f)
            {
                foe.Inflated = !foe.Inflated;
                foe.Clock += foe.Period;
                if (foe.Mode == State.Ridden)
                {
                    _level.PopRider();
                    return;
                }
                if (foe.Mode == State.Claimed)
                {
                    _level.CancelClaim();
                    foe.Render.transform.position = foe.Home;
                    foe.Mode = State.Hostile;
                }

                if (foe.Inflated)
                    _level.Marks.Remove(foe.Render.transform);
                else
                    _level.Marks.Add(foe.Render.transform);
                foe.Tag.gameObject.SetActive(!foe.Inflated);
                foe.Render.transform.localScale = Vector3.one * (LevelBodies.Size * foe.Size);
            }
            int frame = Mathf.FloorToInt((foe.Period - foe.Clock) * 8f) & 1;
            foe.Warning = !foe.Inflated && foe.Clock <= .3f ? FoeFrames.Blink((.3f - foe.Clock) / .05f) : frame + (foe.Inflated ? 2 : 0);
        }

        private static void StepPhantom(Foe foe, float delta)
        {
            foe.Clock -= delta;
            if (foe.Clock <= 0f)
            {
                foe.Phased = !foe.Phased;
                foe.Clock += foe.Phased ? 1f : 1.4f;
                foe.Render.color = new Color(1f, 1f, 1f, foe.Phased ? .25f : 1f);
            }
            foe.Warning = foe.Clock <= .2f ? FoeFrames.Blink((.2f - foe.Clock) / .05f) : -1;
        }

        private void Blast(Vector2 pos)
        {
            const float radius = 3f * LevelMap.Tile;
            _level.Gimmicks.Press(pos, radius);
            _level.Ground.Blast(pos, radius);
            for (int i = _foes.Count - 1; i >= 0; i--)
            {
                Foe foe = _foes[i];
                if (!Vulnerable(foe))
                    continue;
                if (foe.Kind == Kind.Hive)
                    foe.Hive.Hit(pos, radius, true, true);
                if (!Overlaps(foe, pos, radius))
                    continue;

                Vector2 dir = (Vector2)foe.Render.transform.position - pos;
                KnockDown(foe, (dir.sqrMagnitude > 0f ? dir.normalized : Vector2.up) * (7f * LevelMap.Tile));
            }
            _level.BreakBody(pos);
            _level.Kick(.24f, .2f);
        }

        private void KnockDown(Foe foe, Vector2 velocity)
        {
            if (foe.Kind == Kind.Splitter)
            {
                Vector2 pos = foe.Render.transform.position;
                Hide(foe);
                foe.Left.Home = foe.Right.Home = pos;
                Restore(foe.Left, -1);
                Restore(foe.Right);
                return;
            }

            if (foe.Kind == Kind.Hive)
                foe.Hive.Clear();
            if (foe.Kind == Kind.Sniper)
                foe.Sniper.Reset();
            if (foe.Tagged && Claimable(foe))
                DropTag(foe);
            foe.Mode = State.Flying;
            foe.HitFrame = Time.frameCount;
            foe.Flight = KnockTime;
            foe.Velocity = velocity * KnockMul;
            foe.Frames.Hit(foe.Kind != Kind.Walker && !foe.Variant);
            _level.Marks.Remove(foe.Render.transform);
        }

        private static void Hide(Foe foe)
        {
            foe.Mode = State.Gone;
            foe.Render.gameObject.SetActive(false);
            if (foe.Tagged)
            {
                foe.TagLife = 0f;
                foe.Tag.gameObject.SetActive(false);
            }
        }

        private static bool TagInRange(Foe foe, Vector2 player, bool canAim, float range) =>
            canAim && ((Vector2)foe.Render.transform.position - player).sqrMagnitude <= range * range;

        private static void StepTag(Foe foe, Vector2 player, bool canAim, float range, float delta)
        {
            bool claimable = Claimable(foe);
            if (!claimable && foe.Mode != State.Claimed)
                return;

            float target = claimable && TagInRange(foe, player, canAim, range) ? 1f : 0f;
            foe.TagBlend = Mathf.MoveTowards(foe.TagBlend, target, delta / TagBlendTime);
            PositionTag(foe);
        }

        private static void PositionTag(Foe foe)
        {
            float wave = Mathf.Sin(Time.time * (2f * Mathf.PI / .8f));
            float blend = Mathf.SmoothStep(0f, 1f, foe.TagBlend);
            float scale = Mathf.Lerp(.85f, 1.05f + .05f * wave, blend);
            float tagHalf = foe.TagRender.sprite.bounds.extents.y * scale;
            float height = foe.Frames.Extents.y * LevelBodies.Size * foe.Size + TagGap + tagHalf + wave * TagBob;
            foe.TagRender.color = Color.Lerp(TagIdle, Color.white, blend);
            foe.Tag.localScale = Vector3.one * scale;
            foe.Tag.position = foe.Render.transform.position + Vector3.up * height;
        }

        private static void TurnShield(Foe foe, float delta)
        {
            foe.Angle = Mathf.Repeat(foe.Angle + foe.Spin * delta, 360f);
            foe.Flinch = Mathf.Max(0f, foe.Flinch - delta);
            float rate = foe.Flinch / FlinchTime;
            float wobble = Mathf.Sin(rate * Mathf.PI * 3f) * rate * FlinchAngle;
            foe.Render.transform.rotation = Quaternion.Euler(0f, 0f, foe.Angle + wobble);
        }

        private static bool Blocks(float angle, Vector2 velocity)
        {
            float rad = angle * Mathf.Deg2Rad;
            Vector2 face = new(Mathf.Cos(rad), Mathf.Sin(rad));
            return Vector2.Dot(face, -velocity.normalized) >= ShieldCone - .000001f;
        }

        private static void DropTag(Foe foe)
        {
            foe.TagLife = TagTime;
            foe.TagVelocity = TagKick;
        }

        private static void FlyTag(Foe foe, float delta)
        {
            foe.TagLife -= delta;
            foe.TagVelocity.y -= TagGravity * delta;
            foe.Tag.position += (Vector3)(foe.TagVelocity * delta);
            foe.Tag.Rotate(0f, 0f, TagSpin * delta);
            foe.Tag.gameObject.SetActive(foe.TagLife > 0f);
        }

        private void Fly(Foe foe, float delta)
        {
            Vector2 pos = foe.Render.transform.position;
            bool hit = _level.StepShot(ref pos, foe.Velocity, Mathf.Min(delta, foe.Flight));
            foe.Flight -= delta;
            if (hit || foe.Flight <= 0f)
            {
                foe.Mode = State.Gone;
                foe.Render.gameObject.SetActive(false);
                _level.BreakBody(pos);
                return;
            }

            foe.Render.transform.position = pos;
        }

        private static bool Overlaps(Foe foe, Vector2 pos, float radius)
        {
            float reach = radius + WalkerReach * foe.Size * (foe.Kind == Kind.Guard ? GuardMul : 1f);
            return ((Vector2)foe.Render.transform.position - pos).sqrMagnitude <= reach * reach;
        }

        private static void Remove(GameObject mark)
        {
            mark.SetActive(false);
            Object.Destroy(mark);
        }
    }
}
