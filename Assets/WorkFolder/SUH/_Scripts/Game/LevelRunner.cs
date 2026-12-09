using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class LevelRunner : MonoBehaviour
    {
        private enum Kind
        {
            Exit,
            Secret,
            Gem,
            Check
        }

        private sealed class Line
        {
            public Vector2 Start;
            public Vector2 Pos;
            public bool Secret;
        }

        internal sealed class Wall
        {
            public Transform Mark;
            public Vector2 Pos;
            public Vector2 Half;
            public int Hp;
            public bool Need;
            public bool Door;
            public bool Fake;
            public bool Live = true;
            public float Cool;
        }

        private sealed class Key
        {
            public Transform Mark;
            public Vector2 Home;
            public bool Held;
            public bool Used;
        }

        private sealed class Roam
        {
            public Transform Mark;
            public Vector2[] Path;
            public float[] Cut;
            public float Total;
            public float Dist;
            public float Dir = 1f;
            public float Speed;
            public float Spin;
            public float Reach;
            public bool Loop;
        }

        private sealed class Pickup
        {
            public Transform Mark;
            public SpriteRenderer Render;
            public Kind Kind;
            public float Frame = -1f;
        }

        private const float Half = .2f;
        private const float PickRange = .7f;
        private const float FollowRate = 5f;
        private const float ExitSize = 1.4f;
        private const float TipRange = 1.3f;
        private const float FrameRate = 14f;
        private const float GearSize = .48f;
        private const float KeyReach = .8f;
        private const float KeyRate = 8f;
        private const float ZoomRate = 2.5f;
        private const float ZoomMin = .55f;
        private const float ZoomMax = 2.4f;
        private const float ZoomBleed = .7f;
        private const float DoorGap = .35f;
        private const float GearUnit = 1.048f;
        private const float BallReach = .14f;
        private const float ShotStep = .08f;
        private const float GearSpin = 180f;
        private const float WallKickPower = .06f;
        private const float DashKickPower = .14f;
        private const float WallKickTime = .12f;
        private const float DashKickTime = .16f;

        public static readonly string[] Order =
        {
            "1-1", "1-2", "1-3", "1-4", "1-5", "1-6",
            "2-1", "2-2", "2-3", "2-4", "2-5", "2-6", "2-7", "2-8",
            "3-1", "3-2", "3-3", "3-4", "3-5", "3-6", "3-7", "3-8",
            "4-1", "4-2", "4-3", "4-4", "4-5", "4-6", "4-7", "4-8",
            "c-1", "c-2", "c-3", "c-4", "c-5"
        };

        private static readonly Vector2[] Dirs = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
        private static readonly Color ExitColor = new(.24f, .86f, .51f, 1f);
        private static readonly Color SecretColor = new(1f, .55f, .12f, 1f);
        private static readonly Color GemColor = new(1f, .86f, .24f, 1f);
        private static readonly Color HardColor = new(.28f, .28f, .28f, 1f);
        private static readonly Color CheckColor = new(.16f, .92f, .92f, 1f);

        [SerializeField] private SpriteRenderer map;
        [SerializeField] private LevelLight lights;
        [SerializeField] private SpriteRenderer marker;
        [SerializeField] private Sprite ringSprite;
        [SerializeField] private Sprite gemSprite;
        [SerializeField] private Sprite[] gearSprites;
        [SerializeField] private Sprite blockSprite;
        [SerializeField] private Sprite fakeSprite;
        [SerializeField] private Sprite keySprite;
        [SerializeField] private Sprite doorSprite;
        [SerializeField] private Sprite[] bodyFrames;
        [SerializeField] private Sprite[] walkerFrames;
        [SerializeField] private Sprite[] guardFrames;
        [SerializeField] private Sprite[] shieldFrames;
        [SerializeField] private Sprite[] turretFrames;
        [SerializeField] private Sprite shotSprite;
        [SerializeField] private Sprite[] checkFrames;
        [SerializeField] private PlayerBall ball;
        [SerializeField] private Camera view;
        [SerializeField] private Transform[] stick;
        [SerializeField] private RailFx[] chains;
        [SerializeField] private RailFx lead;

        [SerializeField] private FoeSheets sheets = new();

        private readonly List<Pickup> _pickups = new();
        private readonly List<GameObject> _spikes = new();
        private readonly List<Roam> _roams = new();
        private readonly List<Wall> _walls = new();
        private readonly List<Key> _keys = new();
        private readonly List<Line> _lines = new();
        private readonly System.Random _kickRand = new();
        private LevelMap _map;
        private Vector2 _origin;
        private Vector2 _respawn;
        private Vector2 _kickOffset;
        private Vector2 _wallKick;
        private SpriteRenderer _pointer;
        private WallDust _wallDust;
        private float _baseSize;
        private float _kickPower;
        private float _kickTime;
        private float _kickUntil;
        private float _wallKickTime;
        private float _wallKickUntil;

        public event System.Action<bool> Reached;
        public event System.Action<Vector2> BodyBroken;
        public event System.Action<Vector2> Died;

        public bool Active { get; private set; }

        public bool Shake { get; set; } = true;

        public bool Invincible { get; set; }

        internal LevelBodies Bodies { get; private set; }

        internal LevelFoes Foes { get; private set; }

        internal LevelShots Shots { get; private set; }

        internal LevelGimmicks Gimmicks { get; private set; }

        internal LevelGround Ground { get; private set; }

        public int Index { get; private set; }

        public int Count => Order.Length;

        public string Id => Order[Index];

        public int Gems { get; private set; }

        public Vector2 Spawn => _respawn;
        public Vector2 Focus => (Vector2)view.transform.position - _kickOffset;
        internal Vector2 KickOffset => _kickOffset;
        internal float BodyReach => BallReach * Bodies.Traits.Size;
        internal float WallReach => Half * Bodies.Traits.Size;
        public Vector2 ExitPos { get; private set; }

        public Vector2 SpawnDir { get; private set; }

        public Vector2 ChainEnd { get; private set; }

        public Vector2 LeadEnd { get; private set; }

        public List<Transform> Marks { get; } = new();

        private void Awake()
        {
            _baseSize = view.orthographicSize;
            Bodies = new LevelBodies(marker, bodyFrames, this, lights);
            Foes = new LevelFoes(marker, walkerFrames, guardFrames, sheets, this, lights, ball);
            Gimmicks = new LevelGimmicks(this, marker, sheets, blockSprite, fakeSprite, doorSprite, ringSprite, lights);
            Shots = new LevelShots(marker, shotSprite, this);
            _wallDust = new WallDust(marker, transform);
            _pointer = Instantiate(marker, transform);
            _pointer.sprite = gemSprite;
            _pointer.color = ExitColor;
        }

        private void OnDisable()
        {
            ClearKick();
            _wallDust.Clear();
        }

        private void Update()
        {
            if (!Active || Time.deltaTime <= 0f)
                return;

            Vector2 pos = ball.transform.position;
            Bodies.Step(Time.deltaTime, pos);
            Foes.Step(Time.deltaTime, pos, BodyReach, ball.Active);
            Bodies.CarryBat(ball, Time.deltaTime);
            pos = ball.transform.position;
            bool laserHit = Gimmicks.Traps.Lethal(pos, BodyReach);
            Gimmicks.Step(Time.deltaTime, pos, WallReach);
            if (ball.Active)
            {
                Gimmicks.MoveBall(ball, ref pos);
                ball.transform.position = pos;
            }
            bool shotHit = Shots.Step(Time.deltaTime, pos, BodyReach, ball.Active && !ball.HazardSafe);
            if (!ball.Active)
                return;

            if (!Invincible && !ball.HazardSafe && (shotHit || laserHit || _map.Hazard(TileX(pos.x), TileY(pos.y)) || Sawed(pos) || Foes.Touch(pos, BodyReach)))
            {
                if (Bodies.BreakRider(pos))
                {
                    ball.Eject();
                    return;
                }

                Died?.Invoke(pos);
                ResetKeys();
                ball.Respawn(_respawn);
                return;
            }

            Animate();
            Spin();
            Roaming();
            if (ball.Transferring)
                return;

            Carry(pos);

            foreach (Line line in _lines)
            {
                if ((line.Start - pos).sqrMagnitude > TipRange * TipRange)
                    continue;

                Active = false;
                ChainEnd = line.Start;
                ExitPos = line.Pos;
                Reached?.Invoke(line.Secret);
                return;
            }

            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                Pickup pickup = _pickups[i];
                float range = pickup.Kind == Kind.Check ? PickRange * 2f : PickRange;
                if (((Vector2)pickup.Mark.position - pos).sqrMagnitude > range * range)
                    continue;

                if (Take(pickup, i))
                    return;
            }
        }

        private void LateUpdate()
        {
            _wallDust.Step();
            if (!Active)
            {
                ClearKick();
                return;
            }

            Vector3 cam = view.transform.position;
            float rate = 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
            Vector2 goal = ball.transform.position;
            float size = _baseSize;
            int room = ZoneAt(goal);
            if (room >= 0)
                Frame(_map.Zones[room], goal, ref goal, ref size);

            Vector2 next = Vector2.Lerp((Vector2)cam - _kickOffset, goal, rate);
            _kickOffset = ShakeOffset();
            Vector2 shaken = next + _kickOffset;
            view.transform.position = new(shaken.x, shaken.y, cam.z);
            view.orthographicSize = Mathf.Lerp(view.orthographicSize, size, 1f - Mathf.Exp(-ZoomRate * Time.deltaTime));

            foreach (Transform piece in stick)
                piece.position = new(next.x, next.y, piece.position.z);

            Pulse();
            Point(next);
        }

        public int IndexOf(string id) => System.Array.IndexOf(Order, id);

        public void Load(int index)
        {
            Unload();
            Index = index;

            _map = new LevelMap(Resources.Load<TextAsset>($"Levels/{Id}").text);
            map.sprite = Resources.Load<Sprite>($"Levels/{Id}");
            _origin = new(-_map.Start.x * LevelMap.Tile, _map.Start.y * LevelMap.Tile);
            map.transform.position = _origin;
            map.gameObject.SetActive(true);
            _respawn = Free(Vector2.zero);

            foreach (Vector2 point in _map.Exits)
                Place(point, Kind.Exit, ringSprite, ExitColor, ExitSize);
            foreach (Vector2 point in _map.Secrets)
                Place(point, Kind.Secret, ringSprite, SecretColor, ExitSize);
            foreach (Vector2 point in _map.Gems)
                Place(point, Kind.Gem, gemSprite, GemColor, .7f);
            foreach (Vector2 point in _map.Bodies)
                Bodies.Place(World(point));
            foreach (Slab slab in _map.Slabs)
                PlaceWall(slab, slab.Fake && slab.Hp > 0 ? fakeSprite : blockSprite, false);
            foreach (Slab slab in _map.Doors)
                PlaceWall(slab, doorSprite, true);
            Ground = new LevelGround(_map, _origin, _walls, Gimmicks);
            Gimmicks.Traps.Bind(_map, _origin, map.sortingOrder);
            foreach (LevelSpawn spawn in _map.Extras)
                Gimmicks.Place(spawn);
            foreach (LevelSpawn spawn in _map.Extras)
                Foes.Place(spawn);
            foreach (Patrol walker in _map.Walkers)
                Foes.PlaceWalker(World(walker.Pos), Vector2.one * _origin.x + walker.Limits * LevelMap.Tile);
            foreach (Vector2 point in _map.Guards)
                Foes.PlaceGuard(World(point));
            foreach (Vector4 shield in _map.Shields)
                Foes.PlaceShield(World(new Vector2(shield.x, shield.y)), shieldFrames, shield.z, shield.w);
            foreach (Vector3 turret in _map.Turrets)
                Foes.PlaceTurret(World(new Vector2(turret.x, turret.y)), turretFrames, turret.z);
            foreach (Vector2 point in _map.Checks)
                Place(point, Kind.Check, checkFrames[0], Color.white, .5f);
            foreach (Vector2 point in _map.Spikes)
                PlaceSpike(point);
            foreach (Vector3 saw in _map.Gears)
                PlaceGear(saw);
            foreach (Roamer roamer in _map.Roamers)
                PlaceRoam(roamer);
            foreach (Vector2 point in _map.Keys)
                PlaceKey(point);
            lights.Build(_map, _origin, Id);
            Vector3 cam = view.transform.position;
            view.transform.position = new(_respawn.x, _respawn.y, cam.z);
            view.orthographicSize = _baseSize;
            ExitPos = World(_map.Exits.Count > 0 ? _map.Exits[0] : _map.Secrets[0]);
            ChainEnd = ExitPos;

            for (int i = 0; i < _map.Rails.Count && i < chains.Length; i++)
            {
                ExitRail rail = _map.Rails[i];
                _lines.Add(new Line { Start = World(rail.Start), Pos = World(rail.Pos), Secret = _map.Secrets.Exists(point => (point - rail.Pos).sqrMagnitude < .01f) });
                chains[i].Show(World(rail.Start), World(rail.End));
            }

            if (_map.HasEntry)
            {
                LeadEnd = World(_map.Entry);
                SpawnDir = (LeadEnd - _respawn).normalized;
                lead.Show(_respawn, LeadEnd);
            }
            else
            {
                SpawnDir = OpenDir(_respawn);
                LeadEnd = _respawn + SpawnDir * 6f;
                lead.Hide();
            }

            Active = true;
        }

        public Vector2 OpenDir(Vector2 from)
        {
            Vector2 pick = Vector2.up;
            int best = -1;

            foreach (Vector2 dir in Dirs)
            {
                int run = 0;
                while (run < 24 && !Blocked(from + dir * (run * LevelMap.Tile)))
                    run++;

                if (run <= best)
                    continue;

                best = run;
                pick = dir;
            }

            return pick;
        }

        public bool Blocked(Vector2 center)
        {
            if (TileBlocked(center) || Gimmicks.Blocked(center, Half))
                return true;

            foreach (Wall wall in _walls)
            {
                if (wall.Live && Touch(wall, center))
                    return true;
            }

            return false;
        }

        internal bool Strike(Vector2 center, bool dash, Vector2 heading, Vector2 from)
        {
            if (TileBlocked(center, WallReach) || Gimmicks.Blocked(center, WallReach, heading, from))
                return true;

            bool hit = false;
            foreach (Wall wall in _walls)
            {
                if (!wall.Live || !Touch(wall, center, WallReach))
                    continue;

                if (wall.Door || (wall.Need && !dash))
                    hit = true;
                else if (Damage(wall))
                    hit = true;
            }

            return hit;
        }

        internal void ResetBodies(Vector2 spawn)
        {
            ClearKick();
            _wallDust.Clear();
            Gimmicks.Reset(spawn);
            Ground.ResetGears();
            Bodies.Reset();
            Foes.Reset();
            Shots.Clear();
        }

        internal void Kick(float power, float time)
        {
            _kickPower = power;
            _kickTime = time;
            _kickUntil = Time.unscaledTime + time;
        }

        internal void WallImpact(Vector2 contact, Vector2 normal, bool dash)
        {
            _wallKick = -normal * (dash ? DashKickPower : WallKickPower);
            _wallKickTime = dash ? DashKickTime : WallKickTime;
            _wallKickUntil = Time.unscaledTime + _wallKickTime;
            _wallDust.Play(contact, normal, dash);
        }

        internal bool StepShot(ref Vector2 pos, Vector2 velocity, float delta, bool thrown = false, bool bomb = false)
        {
            Vector2 travel = velocity * delta;
            int count = Mathf.CeilToInt(travel.magnitude / ShotStep);
            Vector2 step = travel / Mathf.Max(count, 1);

            for (int i = 0; i < count; i++)
            {
                Vector2 next = pos + step;
                if (thrown)
                {
                    Gimmicks.Warp(ref next);
                    Gimmicks.Press(next, Half);
                }
                if (ShotWall(next, Half, !bomb) || (bomb ? Foes.BombContact(next, Half) : Foes.Knock(next, velocity, Half)))
                {
                    if (bomb)
                        pos = next;
                    return true;
                }

                pos = next;
            }

            return false;
        }

        internal void PopRider()
        {
            if (Bodies.BreakRider(ball.transform.position))
                ball.Eject();
        }

        internal void CancelClaim()
        {
            Bodies.CancelTarget();
            ball.CancelTransfer();
        }

        internal void BreakBody(Vector2 pos) => BodyBroken?.Invoke(pos);

        internal bool ShotWall(Vector2 center, float radius, bool damage)
        {
            if (TileBlocked(center, radius) || Gimmicks.Blocked(center, radius))
                return true;

            foreach (Wall wall in _walls)
            {
                if (!wall.Live || !Touch(wall, center, radius))
                    continue;

                if (damage && !wall.Door && !wall.Fake)
                    Damage(wall, true);

                return true;
            }

            return false;
        }

        private Vector2 ShakeOffset()
        {
            if (!Shake)
                return Vector2.zero;

            Vector2 wall = WallOffset();
            float left = _kickUntil - Time.unscaledTime;
            if (left <= 0f)
            {
                _kickUntil = 0f;
                return wall;
            }

            float angle = (float)_kickRand.NextDouble() * (2f * Mathf.PI);
            return wall + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (_kickPower * left / _kickTime);
        }

        private Vector2 WallOffset()
        {
            float left = _wallKickUntil - Time.unscaledTime;
            if (left <= 0f)
                return Vector2.zero;

            float rest = left / _wallKickTime;
            return _wallKick * (Mathf.Sin(Mathf.PI * (1f - rest)) * rest);
        }

        private void ClearKick()
        {
            if (_kickOffset.sqrMagnitude > 0f)
                view.transform.position -= (Vector3)_kickOffset;

            _kickOffset = Vector2.zero;
            _kickUntil = 0f;
            _wallKickUntil = 0f;
        }

        private void Unload()
        {
            Active = false;
            lights.Clear();
            ClearKick();
            _wallDust.Clear();
            foreach (RailFx rail in chains)
                rail.Hide();

            lead.Hide();
            _lines.Clear();
            _pointer.gameObject.SetActive(false);
            Gems = 0;
            Bodies.Clear();
            Foes.Clear();
            Shots.Clear();
            Gimmicks.Clear();
            Marks.Clear();

            foreach (Pickup pickup in _pickups)
                Destroy(pickup.Mark.gameObject);

            _pickups.Clear();

            foreach (GameObject spike in _spikes)
                Destroy(spike);

            _spikes.Clear();

            foreach (Roam roam in _roams)
                Destroy(roam.Mark.gameObject);

            _roams.Clear();

            foreach (Wall wall in _walls)
                Destroy(wall.Mark.gameObject);

            _walls.Clear();

            foreach (Key key in _keys)
                Destroy(key.Mark.gameObject);

            _keys.Clear();
        }

        private int ZoneAt(Vector2 pos)
        {
            float tx = (pos.x - _origin.x) / LevelMap.Tile;
            float ty = (_origin.y - pos.y) / LevelMap.Tile;
            int found = -1;
            float area = float.MaxValue;

            for (int i = 0; i < _map.Zones.Count; i++)
            {
                Zone zone = _map.Zones[i];
                if (Mathf.Abs(tx - zone.Center.x) > zone.Size.x * .5f || Mathf.Abs(ty - zone.Center.y) > zone.Size.y * .5f)
                    continue;

                if (zone.Size.x * zone.Size.y >= area)
                    continue;

                area = zone.Size.x * zone.Size.y;
                found = i;
            }

            return found;
        }

        private void Frame(Zone zone, Vector2 ballPos, ref Vector2 goal, ref float size)
        {
            Vector2 center = World(zone.Center);
            Vector2 half = (zone.Size * .5f + zone.Pad) * LevelMap.Tile;
            float low = _baseSize * ZoomMin;
            float high = _baseSize * ZoomMax;

            switch (zone.Mode)
            {
                case 0:
                    size = Mathf.Clamp(Mathf.Max(half.y, half.x / view.aspect), low, high);
                    goal = center;
                    break;

                case 1:
                    size = Mathf.Clamp(half.y, low, high);
                    goal = new Vector2(ballPos.x, center.y);
                    break;

                case 2:
                    size = Mathf.Clamp(half.x / view.aspect, low, high);
                    goal = new Vector2(center.x, ballPos.y);
                    break;

                default:
                    return;
            }

            float reachX = size * view.aspect * ZoomBleed;
            float reachY = size * ZoomBleed;
            goal = new Vector2(Mathf.Clamp(goal.x, ballPos.x - reachX, ballPos.x + reachX), Mathf.Clamp(goal.y, ballPos.y - reachY, ballPos.y + reachY));
        }

        private void Animate()
        {
            foreach (Pickup pickup in _pickups)
            {
                if (pickup.Kind != Kind.Check || pickup.Frame < 0f)
                    continue;

                pickup.Frame = Mathf.Min(pickup.Frame + FrameRate * Time.deltaTime, checkFrames.Length - 1);
                pickup.Render.sprite = checkFrames[(int)pickup.Frame];
            }
        }

        private void Spin()
        {
            float turn = GearSpin * Time.deltaTime;
            foreach (GameObject gear in _spikes)
                gear.transform.Rotate(0f, 0f, turn);
        }

        private void Pulse()
        {
            float size = ExitSize + Mathf.Sin(Time.time * 4f) * .25f;
            foreach (Pickup pickup in _pickups)
            {
                if (pickup.Kind == Kind.Exit || pickup.Kind == Kind.Secret)
                    pickup.Mark.localScale = Vector3.one * size;
            }
        }

        private void Point(Vector2 cam)
        {
            Pickup exit = _pickups.Find(pickup => pickup.Kind == Kind.Exit);
            if (exit == null)
            {
                _pointer.gameObject.SetActive(false);
                return;
            }

            float half = view.orthographicSize * .8f;
            float wide = half * view.aspect;
            Vector2 gap = (Vector2)exit.Mark.position - cam;
            bool inside = Mathf.Abs(gap.x) <= wide && Mathf.Abs(gap.y) <= half;
            _pointer.gameObject.SetActive(!inside);
            if (inside)
                return;

            float rate = Mathf.Min(wide / Mathf.Max(Mathf.Abs(gap.x), .001f), half / Mathf.Max(Mathf.Abs(gap.y), .001f));
            _pointer.transform.position = cam + gap * rate;
            _pointer.transform.localScale = Vector3.one * (.9f + Mathf.Sin(Time.time * 6f) * .15f);
            _pointer.transform.rotation = Quaternion.Euler(0f, 0f, 45f + Mathf.Atan2(gap.y, gap.x) * Mathf.Rad2Deg);
        }

        private bool Take(Pickup pickup, int index)
        {
            switch (pickup.Kind)
            {
                case Kind.Exit:
                case Kind.Secret:
                    Active = false;
                    ChainEnd = pickup.Mark.position;
                    ExitPos = pickup.Mark.position;
                    Reached?.Invoke(pickup.Kind == Kind.Secret);
                    return true;

                case Kind.Gem:
                    Gems++;
                    ball.RefillDash();
                    Marks.Remove(pickup.Mark);
                    Destroy(pickup.Mark.gameObject);
                    _pickups.RemoveAt(index);
                    return false;

                default:
                    _respawn = pickup.Mark.position;
                    if (pickup.Frame < 0f)
                        pickup.Frame = 1f;
                    return false;
            }
        }

        private void Place(Vector2 point, Kind kind, Sprite sprite, Color color, float size)
        {
            SpriteRenderer mark = Instantiate(marker, transform);
            mark.sprite = sprite;
            mark.color = color;
            mark.transform.position = _origin + new Vector2(point.x, -point.y) * LevelMap.Tile;
            mark.transform.localScale = Vector3.one * size;
            mark.gameObject.SetActive(true);

            _pickups.Add(new Pickup { Mark = mark.transform, Render = mark, Kind = kind });
            if (kind != Kind.Check)
                Marks.Add(mark.transform);
        }

        private void PlaceSpike(Vector2 point)
        {
            SpriteRenderer mark = Instantiate(marker, transform);
            mark.sprite = gearSprites[(Mathf.FloorToInt(point.x) + Mathf.FloorToInt(point.y)) % gearSprites.Length];
            mark.color = Color.white;
            mark.transform.position = _origin + new Vector2(point.x, -point.y) * LevelMap.Tile;
            mark.transform.localScale = Vector3.one * GearSize;
            mark.gameObject.SetActive(true);
            _spikes.Add(mark.gameObject);
        }

        private void PlaceGear(Vector3 saw)
        {
            SpriteRenderer mark = Instantiate(marker, transform);
            mark.sprite = gearSprites[Ground.GearCount % gearSprites.Length];
            mark.color = Color.white;
            mark.transform.position = World(new Vector2(saw.x, saw.y));
            mark.transform.localScale = Vector3.one * (saw.z * 2f * LevelMap.Tile / GearUnit);
            mark.gameObject.SetActive(true);
            lights.Cast(mark);
            _spikes.Add(mark.gameObject);
            Ground.AddGear(mark.transform, saw.z * LevelMap.Tile);
        }

        private void PlaceWall(Slab slab, Sprite sprite, bool door)
        {
            Vector2 size = slab.Size * LevelMap.Tile;
            SpriteRenderer mark = Instantiate(marker, transform);
            mark.sprite = sprite;
            mark.color = slab.Hp == 0 ? HardColor : Color.white;
            mark.sortingOrder = marker.sortingOrder + 1;
            mark.transform.position = World(slab.Pos);

            if (door)
                mark.transform.localScale = new Vector3(size.x / sprite.bounds.size.x, size.y / sprite.bounds.size.y, 1f);
            else
            {
                mark.drawMode = SpriteDrawMode.Tiled;
                mark.size = size;
                mark.transform.localScale = Vector3.one;
            }

            mark.gameObject.SetActive(true);
            lights.Cast(mark);
            _walls.Add(new Wall { Mark = mark.transform, Pos = mark.transform.position, Half = size * .5f, Hp = slab.Hp, Need = slab.Dash, Door = door, Fake = slab.Fake });
        }

        private void PlaceKey(Vector2 tile)
        {
            SpriteRenderer mark = Instantiate(marker, transform);
            mark.sprite = keySprite;
            mark.color = Color.white;
            mark.sortingOrder = marker.sortingOrder + 2;
            mark.transform.position = World(tile);
            mark.transform.localScale = Vector3.one;
            mark.gameObject.SetActive(true);
            _keys.Add(new Key { Mark = mark.transform, Home = mark.transform.position });
        }

        private void Carry(Vector2 pos)
        {
            float rate = 1f - Mathf.Exp(-KeyRate * Time.deltaTime);
            foreach (Key key in _keys)
            {
                if (key.Used)
                    continue;

                Vector2 at = key.Mark.position;
                if (!key.Held)
                {
                    key.Held = (at - pos).sqrMagnitude < KeyReach * KeyReach;
                    continue;
                }

                key.Mark.position = Vector2.Lerp(at, pos + Vector2.up * .5f, rate);
                Wall door = _walls.Find(wall => wall.Door && wall.Live && Mathf.Abs(wall.Pos.x - pos.x) < wall.Half.x + Half + DoorGap && Mathf.Abs(wall.Pos.y - pos.y) < wall.Half.y + Half + DoorGap);
                if (door == null)
                    continue;

                Ground.Changed();
                door.Live = false;
                door.Mark.gameObject.SetActive(false);
                key.Used = true;
                key.Mark.gameObject.SetActive(false);
            }
        }

        private void ResetKeys()
        {
            foreach (Key key in _keys)
            {
                key.Held = false;
                key.Mark.position = key.Home;
            }
        }

        private bool Damage(Wall wall, bool thrown = false)
        {
            if (wall.Hp == 0 || (!thrown && Time.time < wall.Cool))
                return true;

            wall.Cool = Time.time + .2f;
            wall.Hp--;
            if (wall.Hp > 0)
                return true;

            Ground.Changed();
            wall.Live = false;
            wall.Mark.gameObject.SetActive(false);
            return !wall.Fake;
        }

        private static bool Touch(Wall wall, Vector2 center, float radius = Half) =>
            Mathf.Abs(center.x - wall.Pos.x) < radius + wall.Half.x && Mathf.Abs(center.y - wall.Pos.y) < radius + wall.Half.y;

        private bool TileBlocked(Vector2 center, float radius = Half) =>
            SolidAt(center.x - radius, center.y - radius) || SolidAt(center.x + radius, center.y - radius) ||
            SolidAt(center.x - radius, center.y + radius) || SolidAt(center.x + radius, center.y + radius);

        private void PlaceRoam(Roamer roamer)
        {
            List<Vector2> points = new();
            foreach (Vector2 tile in roamer.Path)
                points.Add(World(tile));

            if (roamer.Loop)
                points.Add(points[0]);

            Roam roam = new() { Path = points.ToArray(), Cut = new float[points.Count], Speed = roamer.Speed * LevelMap.Tile, Spin = roamer.Spin, Reach = roamer.Radius * LevelMap.Tile, Loop = roamer.Loop };
            for (int i = 1; i < points.Count; i++)
                roam.Cut[i] = roam.Cut[i - 1] + Vector2.Distance(points[i - 1], points[i]);

            roam.Total = roam.Cut[points.Count - 1];
            roam.Dist = Nearest(roam, World(roamer.Start));

            SpriteRenderer mark = Instantiate(marker, transform);
            mark.sprite = gearSprites[_roams.Count % gearSprites.Length];
            mark.color = Color.white;
            mark.transform.localScale = Vector3.one * (roamer.Radius * 2f * LevelMap.Tile / GearUnit);
            mark.transform.position = At(roam, roam.Dist);
            mark.gameObject.SetActive(true);
            lights.Cast(mark);
            roam.Mark = mark.transform;
            _roams.Add(roam);
        }

        private void Roaming()
        {
            foreach (Roam roam in _roams)
            {
                roam.Dist += roam.Dir * roam.Speed * Time.deltaTime;
                if (roam.Loop)
                    roam.Dist = Mathf.Repeat(roam.Dist, roam.Total);
                else if (roam.Dist >= roam.Total || roam.Dist <= 0f)
                {
                    roam.Dist = Mathf.Clamp(roam.Dist, 0f, roam.Total);
                    roam.Dir = roam.Dist <= 0f ? 1f : -1f;
                }

                roam.Mark.position = At(roam, roam.Dist);
                roam.Mark.Rotate(0f, 0f, roam.Spin * Time.deltaTime);
            }
        }

        private static Vector3 At(Roam roam, float dist)
        {
            int i = 1;
            while (i < roam.Cut.Length - 1 && roam.Cut[i] < dist)
                i++;

            float span = Mathf.Max(roam.Cut[i] - roam.Cut[i - 1], .0001f);
            return Vector2.Lerp(roam.Path[i - 1], roam.Path[i], (dist - roam.Cut[i - 1]) / span);
        }

        private static float Nearest(Roam roam, Vector2 point)
        {
            float best = float.MaxValue;
            float found = 0f;

            for (int i = 1; i < roam.Path.Length; i++)
            {
                Vector2 a = roam.Path[i - 1];
                Vector2 line = roam.Path[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, line) / Mathf.Max(line.sqrMagnitude, .0001f));
                float gap = (a + line * t - point).sqrMagnitude;
                if (gap >= best)
                    continue;

                best = gap;
                found = roam.Cut[i - 1] + line.magnitude * t;
            }

            return found;
        }

        private bool Sawed(Vector2 pos)
        {
            if (Ground.Sawed(pos, BodyReach) || Gimmicks.Traps.Lethal(pos, BodyReach))
                return true;

            foreach (Roam roam in _roams)
            {
                float reach = roam.Reach + BodyReach;
                if (((Vector2)roam.Mark.position - pos).sqrMagnitude < reach * reach)
                    return true;
            }

            return false;
        }

        private Vector2 Free(Vector2 around)
        {
            for (int r = 0; r < 14; r++)
            {
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        Vector2 pos = around + new Vector2(dx, dy) * LevelMap.Tile;
                        if (!Blocked(pos))
                            return pos;
                    }
                }
            }

            return around;
        }

        private bool SolidAt(float x, float y) => _map.Solid(TileX(x), TileY(y));

        internal Vector2 World(Vector2 tile) => _origin + new Vector2(tile.x, -tile.y) * LevelMap.Tile;

        private int TileX(float x) => Mathf.FloorToInt((x - _origin.x) / LevelMap.Tile);

        private int TileY(float y) => Mathf.FloorToInt((_origin.y - y) / LevelMap.Tile);
    }
}
