using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class StageSelect : MonoBehaviour
    {
        private const int MaxStages = 30;
        private const int StageLayer = 30;
        private const float WorldX = 5000f;
        private const float Spacing = 2.4f;
        private const float ViewWidth = 5f * Spacing;
        private const float FollowRate = 8f;
        private const float BobHeight = .09f;
        private const float BobRate = 2.2f;
        private const float BobPhase = .9f;
        private const float LineWidth = .05f;
        private const float HitRange = .42f;
        private const float LockedScale = .8f;
        private const float CursorScale = 1.5f;
        private const float CursorPulse = .08f;
        private const float CursorRate = 5f;
        private const float Stagger = .018f;
        private const float PopTime = .16f;
        private const float PunchTime = .13f;
        private const float PunchScale = .35f;
        private const float ExitTime = .3f;
        private const float PreviewTime = .25f;
        private const float Parallax = .1f;
        private const float ParallaxReach = .7f;

        private static readonly Color Locked = new(.3f, .3f, .33f, 1f);
        private static readonly Color Boss = new(1f, .82f, .25f, 1f);
        private static readonly Color OpenLine = new(.62f, .61f, .65f, 1f);
        private static readonly Color LockedLine = new(.27f, .26f, .3f, 1f);
        private static readonly Color MapTint = new(.55f, .55f, .55f, 1f);

        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text counter;
        [SerializeField] private Camera view;
        [SerializeField] private Sprite nodeSprite;
        [SerializeField] private Sprite cursorSprite;
        [SerializeField] private Material unlit;

        private readonly SpriteRenderer[] _maps = new SpriteRenderer[2];
        private readonly int[] _mapStages = new int[2];
        private readonly Vector2[] _mapOrigins = new Vector2[2];
        private LevelRunner _level;
        private Transform _root;
        private SpriteRenderer[] _nodes;
        private Vector2[] _points;
        private SpriteRenderer _cursor;
        private LineRenderer _open;
        private LineRenderer _locked;
        private UniversalAdditionalCameraData _cameraData;
        private InputAction _point;
        private InputAction _click;
        private InputAction _prev;
        private InputAction _next;
        private InputAction _confirm;
        private CancellationToken _levelLife;
        private CancellationToken _viewLife;
        private Vector3 _savedPos;
        private float _savedSize;
        private int _savedMask;
        private bool _levelEnabled;
        private float _openedAt;
        private float _mapAt;
        private int _focus;
        private int _front;
        private bool _picking;

        public int Count => Mathf.Min(MaxStages, LevelRunner.Order.Length);

        private float ViewAspect => Mathf.Min(view.aspect, CinemaBars.Aspect);

        private void Awake()
        {
            _point = new InputAction(binding: "<Mouse>/position");
            _click = new InputAction(binding: "<Mouse>/leftButton");
            _prev = new InputAction(binding: "<Keyboard>/a");
            _prev.AddBinding("<Keyboard>/leftArrow");
            _next = new InputAction(binding: "<Keyboard>/d");
            _next.AddBinding("<Keyboard>/rightArrow");
            _confirm = new InputAction(binding: "<Keyboard>/space");
            _confirm.AddBinding("<Keyboard>/enter");
            _confirm.AddBinding("<Keyboard>/numpadEnter");
            _point.Enable();
            _click.Enable();
            _prev.Enable();
            _next.Enable();
            _confirm.Enable();

            BuildPath();
            group.alpha = 0f;
        }

        private void OnDisable() => Close();

        private void OnDestroy()
        {
            _point.Dispose();
            _click.Dispose();
            _prev.Dispose();
            _next.Dispose();
            _confirm.Dispose();
            Destroy(_root.gameObject);
        }

        public async UniTask<int> Pick(int unlocked, int focus, int gems)
        {
            if (_picking)
                throw new InvalidOperationException();

            int last = Mathf.Clamp(unlocked, 0, Count - 1);
            int chosen = Mathf.Clamp(focus, 0, last);
            Vector2 pointer = _point.ReadValue<Vector2>();
            var token = this.GetCancellationTokenOnDestroy();

            _cameraData = view.GetComponent<UniversalAdditionalCameraData>();
            _viewLife = _cameraData.destroyCancellationToken;
            _savedPos = view.transform.position;
            _savedSize = view.orthographicSize;
            _savedMask = view.cullingMask;
            _levelEnabled = _level.enabled;
            _openedAt = Time.unscaledTime;
            _focus = chosen;
            _picking = true;
            try
            {
                _level.enabled = false;
                view.cullingMask = 1 << StageLayer;
                _front = 0;
                _maps[1].enabled = false;
                ShowMap(0, chosen, 0);
                MoveView(_points[chosen], 1f);
                counter.text = $"{gems}/30";
                _root.gameObject.SetActive(true);
                Draw(last, chosen, _openedAt, 1f, 0f);
                await UniTask.Yield(PlayerLoopTiming.LastUpdate, token);

                while (_picking)
                {
                    if (ReadChoice(last, ref chosen, ref pointer))
                        break;

                    Draw(last, chosen, Time.unscaledTime, 1f, 0f);
                    await UniTask.Yield(PlayerLoopTiming.LastUpdate, token);
                }

                float pickedAt = Time.unscaledTime;
                float age = 0f;
                while (_picking && age < PunchTime + ExitTime)
                {
                    float punch = Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / PunchTime));
                    float fade = 1f - Mathf.Clamp01((age - PunchTime) / ExitTime);
                    Draw(last, chosen, Time.unscaledTime, fade, punch);
                    await UniTask.Yield(PlayerLoopTiming.LastUpdate, token);
                    age = Time.unscaledTime - pickedAt;
                }

                if (!_picking)
                    throw new OperationCanceledException();

                return chosen;
            }
            finally
            {
                Close();
            }
        }

        internal void Bind(LevelRunner level)
        {
            _level = level;
            _levelLife = level.destroyCancellationToken;
        }

        private void BuildPath()
        {
            _root = new GameObject("Stage Path").transform;
            _root.position = new(WorldX, 0f, 0f);
            _root.gameObject.SetActive(false);
            _maps[0] = CreateSprite("Map A", 0);
            _maps[1] = CreateSprite("Map B", 1);
            _open = CreateLine("Open Path");
            _locked = CreateLine("Locked Path");
            _cursor = CreateSprite("Cursor", 4);
            _cursor.sprite = cursorSprite;

            int count = Count;
            _points = new Vector2[count];
            _nodes = new SpriteRenderer[count];
            Vector2 point = new(-2.5f * Spacing, 0f);
            Vector2 step = Vector2.right * Spacing;

            for (int i = 0; i < count; i++)
            {
                _points[i] = point;
                _nodes[i] = CreateSprite($"Stage {LevelRunner.Order[i]}", 3);
                _nodes[i].sprite = nodeSprite;
                if (IsBoss(i))
                {
                    step = -step;
                    point.y += Spacing;
                    continue;
                }

                point += step;
            }
        }

        private SpriteRenderer CreateSprite(string label, int order)
        {
            SpriteRenderer render = new GameObject(label).AddComponent<SpriteRenderer>();
            render.gameObject.layer = StageLayer;
            render.transform.SetParent(_root, false);
            render.sharedMaterial = unlit;
            render.sortingOrder = order;
            return render;
        }

        private LineRenderer CreateLine(string label)
        {
            LineRenderer line = new GameObject(label).AddComponent<LineRenderer>();
            line.gameObject.layer = StageLayer;
            line.transform.SetParent(_root, false);
            line.sharedMaterial = unlit;
            line.useWorldSpace = false;
            line.sortingOrder = 2;
            line.startWidth = line.endWidth = LineWidth;
            return line;
        }

        private void Close()
        {
            if (!_picking)
                return;

            _picking = false;
            if (!_viewLife.IsCancellationRequested)
            {
                view.transform.position = _savedPos;
                view.orthographicSize = _savedSize;
                view.cullingMask = _savedMask;
            }

            if (!_levelLife.IsCancellationRequested)
                _level.enabled = _levelEnabled;

            group.alpha = 0f;
            _root.gameObject.SetActive(false);
        }

        private bool ReadChoice(int last, ref int chosen, ref Vector2 pointer)
        {
            Vector2 screen = _point.ReadValue<Vector2>();
            bool click = _click.WasPressedThisFrame();
            bool moved = screen != pointer;
            pointer = screen;
            if (moved || click)
            {
                int hover = HitIndex(screen, last);
                if (hover >= 0)
                {
                    chosen = hover;
                    if (click)
                        return true;
                }
            }

            int step = (_next.WasPressedThisFrame() ? 1 : 0) - (_prev.WasPressedThisFrame() ? 1 : 0);
            chosen = Mathf.Clamp(chosen + step, 0, last);
            return _confirm.WasPressedThisFrame();
        }

        private int HitIndex(Vector2 screen, int last)
        {
            Rect frame = view.pixelRect;
            float halfWidth = frame.height * CinemaBars.Aspect * .5f;
            if (!frame.Contains(screen) || Mathf.Abs(screen.x - frame.center.x) > halfWidth)
                return -1;

            if (_cameraData.renderPostProcessing)
                screen = SceneScreenPoint(screen, frame);

            float depth = _root.position.z - view.transform.position.z;
            Vector2 local = (Vector2)view.ScreenToWorldPoint(new(screen.x, screen.y, depth)) - (Vector2)_root.position;
            int best = -1;
            float nearest = HitRange * HitRange;
            for (int i = 0; i <= last; i++)
            {
                Transform node = _nodes[i].transform;
                float dist = (local - (Vector2)node.localPosition).sqrMagnitude;
                if (node.localScale.x <= 0f || dist >= nearest)
                    continue;

                best = i;
                nearest = dist;
            }

            return best;
        }

        private Vector2 SceneScreenPoint(Vector2 screen, Rect frame)
        {
            VolumeStack stack = VolumeManager.instance.stack;
            Vector2 uv = Rect.PointToNormalized(frame, screen);
            LensDistortion lens = stack.GetComponent<LensDistortion>();
            if (lens.IsActive())
                uv = LensPoint(uv, lens);

            PaniniProjection panini = stack.GetComponent<PaniniProjection>();
            if (panini.IsActive())
                uv = PaniniPoint(uv, panini, frame.width / frame.height);

            return Rect.NormalizedToPoint(frame, uv);
        }

        private static Vector2 LensPoint(Vector2 uv, LensDistortion lens)
        {
            Vector2 center = Vector2.one * .5f;
            uv = (uv - center) / lens.scale.value + center;
            Vector2 offset = uv - center - (lens.center.value * 2f - Vector2.one);
            offset.x *= Mathf.Max(lens.xMultiplier.value, .0001f);
            offset.y *= Mathf.Max(lens.yMultiplier.value, .0001f);
            float radius = offset.magnitude;
            if (radius <= 0f)
                return uv;

            float intensity = lens.intensity.value;
            float theta = Mathf.Min(160f, 1.6f * Mathf.Max(Mathf.Abs(intensity * 100f), 1f)) * Mathf.Deg2Rad;
            float sigma = 2f * Mathf.Tan(theta * .5f);
            float stretch = intensity > 0f ? Mathf.Tan(radius * theta) / (radius * sigma + .000061f)
                : Mathf.Atan(radius * sigma) / (radius * theta);
            return uv + offset * (stretch - 1f);
        }

        private Vector2 PaniniPoint(Vector2 uv, PaniniProjection panini, float aspect)
        {
            float distance = panini.distance.value;
            float viewDist = 1f + distance;
            float extent = Mathf.Tan(.5f * view.fieldOfView * Mathf.Deg2Rad) * aspect;
            float crop = viewDist / (1f + distance * Mathf.Sqrt(1f + extent * extent));
            float scale = Mathf.Lerp(1f, crop, panini.cropToFit.value);
            float x = (2f * uv.x - 1f) * extent * scale;
            float hyp = x * x + viewDist * viewDist;
            float offset = distance * x;
            float cyl = (viewDist * Mathf.Sqrt(hyp - offset * offset) - offset * x) / hyp;
            return Vector2.one * .5f + (uv - Vector2.one * .5f) * (scale * (cyl + distance) / (viewDist * cyl));
        }

        private void Draw(int last, int chosen, float now, float alpha, float punch)
        {
            float age = now - _openedAt;
            int first = _focus;
            int end = _focus;
            for (int i = 0; i < _nodes.Length; i++)
            {
                SpriteRenderer node = _nodes[i];
                bool locked = i > last;
                Vector2 point = _points[i];
                point.y += BobHeight * Mathf.Sin(now * BobRate + i * BobPhase);
                float delay = (Mathf.Abs(i - _focus) + (i > _focus ? .5f : 0f)) * Stagger;
                float pop = BallPose.EaseOut(Mathf.Clamp01((age - delay) / PopTime));
                node.transform.localPosition = point;
                node.transform.localScale = Vector3.one * (pop * (locked ? LockedScale : 1f));
                Color tint = locked ? Locked : IsBoss(i) ? Boss : Color.white;
                node.color = WithAlpha(tint, i == chosen ? 0f : alpha);
                if (pop <= 0f)
                    continue;

                first = Mathf.Min(first, i);
                end = i + 1;
            }

            DrawLine(_open, first, Mathf.Min(end, last + 1), OpenLine, alpha);
            DrawLine(_locked, Mathf.Max(first, last), end, LockedLine, alpha);
            Transform target = _nodes[chosen].transform;
            float pulse = 1f + CursorPulse * Mathf.Sin(now * CursorRate);
            _cursor.transform.localPosition = target.localPosition;
            _cursor.transform.localScale = target.localScale * (CursorScale * pulse + PunchScale * punch);
            _cursor.color = WithAlpha(Color.white, alpha);
            group.alpha = alpha;

            MoveView(target.localPosition, 1f - Mathf.Exp(-FollowRate * Time.unscaledDeltaTime));
            DrawMaps(chosen, now, alpha);
        }

        private void DrawLine(LineRenderer line, int first, int end, Color tint, float alpha)
        {
            int count = end - first;
            count = count >= 2 ? count : 0;
            if (line.positionCount != count)
                line.positionCount = count;

            line.startColor = line.endColor = WithAlpha(tint, alpha);
            for (int i = 0; i < count; i++)
                line.SetPosition(i, _nodes[first + i].transform.localPosition);
        }

        private void MoveView(Vector2 point, float follow)
        {
            Vector3 goal = _root.position + (Vector3)point;
            goal.z = _savedPos.z;
            view.transform.position = Vector3.Lerp(view.transform.position, goal, follow);
            view.orthographicSize = ViewWidth * .5f / ViewAspect;
        }

        private void ShowMap(int layer, int stage, int order)
        {
            SpriteRenderer map = _maps[layer];
            string path = $"Levels/{LevelRunner.Order[stage]}";
            map.sprite = Resources.Load<Sprite>(path);
            Vector2 spawn = new LevelMap(Resources.Load<TextAsset>(path).text).Start;
            _mapOrigins[layer] = new Vector2(-spawn.x, spawn.y) * LevelMap.Tile;
            map.sortingOrder = order;
            map.enabled = true;
            _mapStages[layer] = stage;
        }

        private void DrawMaps(int chosen, float now, float alpha)
        {
            int back = 1 - _front;
            if (_maps[back].enabled)
            {
                float blend = Mathf.Clamp01((now - _mapAt) / PreviewTime);
                PlaceMap(_front, alpha * (1f - blend));
                PlaceMap(back, alpha * blend);
                if (blend < 1f)
                    return;

                _maps[_front].enabled = false;
                _front = back;
            }

            PlaceMap(_front, alpha);
            if (chosen == _mapStages[_front])
                return;

            _mapAt = now;
            _maps[_front].sortingOrder = 0;
            back = 1 - _front;
            ShowMap(back, chosen, 1);
            PlaceMap(back, 0f);
        }

        private void PlaceMap(int layer, float alpha)
        {
            SpriteRenderer map = _maps[layer];
            Vector2 camera = view.transform.position - _root.position;
            Vector2 drift = Vector2.ClampMagnitude((_points[_mapStages[layer]] - camera) * Parallax, ParallaxReach);
            map.transform.localPosition = camera + drift + _mapOrigins[layer];
            map.color = WithAlpha(MapTint, alpha);
        }

        private static bool IsBoss(int index) => index is 5 or 13 or 21 or 29;

        private static Color WithAlpha(Color tint, float alpha) => new(tint.r, tint.g, tint.b, alpha);
    }
}
