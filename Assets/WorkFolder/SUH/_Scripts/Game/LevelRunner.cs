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

        private static readonly string[] Order =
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
        private static readonly Color CheckColor = new(.16f, .92f, .92f, 1f);

        [SerializeField] private SpriteRenderer map;
        [SerializeField] private SpriteRenderer marker;
        [SerializeField] private Sprite ringSprite;
        [SerializeField] private Sprite gemSprite;
        [SerializeField] private Sprite[] spikeSprites;
        [SerializeField] private Sprite[] checkFrames;
        [SerializeField] private PlayerBall ball;
        [SerializeField] private Camera view;
        [SerializeField] private Transform[] stick;
        [SerializeField] private RailFx[] chains;
        [SerializeField] private RailFx lead;

        private readonly List<Pickup> _pickups = new();
        private readonly List<GameObject> _spikes = new();
        private readonly List<Line> _lines = new();
        private LevelMap _map;
        private Vector2 _origin;
        private Vector2 _respawn;
        private SpriteRenderer _pointer;

        public event System.Action<bool> Reached;

        public bool Active { get; private set; }

        public int Index { get; private set; }

        public int Count => Order.Length;

        public string Id => Order[Index];

        public int Gems { get; private set; }

        public Vector2 Spawn => _respawn;

        public Vector2 Focus => view.transform.position;

        public Vector2 ExitPos { get; private set; }

        public Vector2 SpawnDir { get; private set; }

        public Vector2 ChainEnd { get; private set; }

        public Vector2 LeadEnd { get; private set; }

        public List<Transform> Marks { get; } = new();

        private void Awake()
        {
            _pointer = Instantiate(marker, transform);
            _pointer.sprite = gemSprite;
            _pointer.color = ExitColor;
        }

        private void Update()
        {
            if (!Active || !ball.Active)
                return;

            Vector2 pos = ball.transform.position;
            if (_map.Hazard(TileX(pos.x), TileY(pos.y)))
            {
                ball.Respawn(_respawn);
                return;
            }

            Animate();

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
                if (((Vector2)pickup.Mark.position - pos).sqrMagnitude > PickRange * PickRange)
                    continue;

                if (Take(pickup, i))
                    return;
            }
        }

        private void LateUpdate()
        {
            if (!Active)
                return;

            Vector3 cam = view.transform.position;
            float rate = 1f - Mathf.Exp(-FollowRate * Time.deltaTime);
            Vector2 next = Vector2.Lerp(cam, ball.transform.position, rate);
            view.transform.position = new(next.x, next.y, cam.z);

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
            foreach (Vector2 point in _map.Checks)
                Place(point, Kind.Check, checkFrames[0], Color.white, .5f);
            foreach (Vector2 point in _map.Spikes)
                PlaceSpike(point);

            Vector3 cam = view.transform.position;
            view.transform.position = new(_respawn.x, _respawn.y, cam.z);
            ExitPos = World(_map.Exits[0]);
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

        public bool Blocked(Vector2 center) =>
            SolidAt(center.x - Half, center.y - Half) || SolidAt(center.x + Half, center.y - Half) ||
            SolidAt(center.x - Half, center.y + Half) || SolidAt(center.x + Half, center.y + Half);

        private void Unload()
        {
            Active = false;
            foreach (RailFx rail in chains)
                rail.Hide();

            lead.Hide();
            _lines.Clear();
            _pointer.gameObject.SetActive(false);
            Gems = 0;
            Marks.Clear();

            foreach (Pickup pickup in _pickups)
                Destroy(pickup.Mark.gameObject);

            _pickups.Clear();

            foreach (GameObject spike in _spikes)
                Destroy(spike);

            _spikes.Clear();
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
            int tx = Mathf.FloorToInt(point.x);
            int ty = Mathf.FloorToInt(point.y);
            int slot = 1;
            Vector2 wall = Vector2.down;

            if (_map.Solid(tx, ty + 1)) { slot = 1; wall = Vector2.down; }
            else if (_map.Solid(tx, ty - 1)) { slot = 6; wall = Vector2.up; }
            else if (_map.Solid(tx + 1, ty)) { slot = 3; wall = Vector2.right; }
            else if (_map.Solid(tx - 1, ty)) { slot = 4; wall = Vector2.left; }
            else if (_map.Solid(tx + 1, ty + 1)) { slot = 0; wall = new(1f, -1f); }
            else if (_map.Solid(tx - 1, ty + 1)) { slot = 2; wall = new(-1f, -1f); }
            else if (_map.Solid(tx + 1, ty - 1)) { slot = 5; wall = new(1f, 1f); }
            else if (_map.Solid(tx - 1, ty - 1)) { slot = 7; wall = new(-1f, 1f); }

            SpriteRenderer mark = Instantiate(marker, transform);
            mark.sprite = spikeSprites[slot];
            mark.color = Color.white;
            mark.transform.position = _origin + new Vector2(point.x, -point.y) * LevelMap.Tile + wall * (LevelMap.Tile * .5f);
            mark.transform.localScale = Vector3.one;
            mark.gameObject.SetActive(true);
            _spikes.Add(mark.gameObject);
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

        private Vector2 World(Vector2 tile) => _origin + new Vector2(tile.x, -tile.y) * LevelMap.Tile;

        private int TileX(float x) => Mathf.FloorToInt((x - _origin.x) / LevelMap.Tile);

        private int TileY(float y) => Mathf.FloorToInt((_origin.y - y) / LevelMap.Tile);
    }
}
