using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class LevelLight : MonoBehaviour
    {
        private const float Angle = 32f * Mathf.Deg2Rad;
        private const float Length = 12f * LevelMap.Tile;
        private const float BufferScale = .25f;
        private const float BlurRadius = 4f;
        private const float MaxAlpha = .8f;
        private const float ShadowTint = .25f;
        private const float CoolShift = 1.07f;
        // 스테이지 배경 밝기 배율. 가운데가 가장 밝고 가장자리로 갈수록 낮아진다
        private const float GlowCenter = 2.2f;
        private const float GlowEdge = 1.7f;
        private const int GlowSteps = 16;
        private const int GlowOrder = -3;
        private const int ShadowOrder = -2;
        private const int CoverOrder = -1;
        // 카메라가 이 스크립트 뒤에 움직여도 화면 끝 그림자가 끊기지 않게 넉넉히 본다
        private const float ViewMargin = 2f;

        private static readonly Vector2 Sweep = new Vector2(Mathf.Sin(Angle), -Mathf.Cos(Angle)) * Length;
        private static readonly int ProjectionId = Shader.PropertyToID("_ShadowProjection");
        private static readonly int BlurId = Shader.PropertyToID("_BlurRadius");
        private static readonly int MaskId = Shader.PropertyToID("_MainTex");
        private static readonly int TintId = Shader.PropertyToID("_ShadowTint");
        private static readonly int BoundsId = Shader.PropertyToID("_LevelBounds");
        private static readonly IComparer<Vector2> PointOrder = Comparer<Vector2>.Create(ComparePoints);

        [SerializeField] private SpriteRenderer map;
        [SerializeField] private SpriteRenderer ball;
        [SerializeField] private Camera view;
        [SerializeField] private Shader shadowShader;

        private readonly List<(GameObject Piece, Mesh Mesh)> _placed = new(3);
        private readonly HashSet<SpriteRenderer> _casters = new();
        private readonly Dictionary<Sprite, Vector2[]> _outlines = new();
        private readonly List<Vector2> _hull = new();
        private readonly List<(Vector2 Point, float Alpha)> _poly = new(8);
        private readonly List<(Vector2 Point, float Alpha)> _cut = new(8);
        private readonly List<Vector3> _verts = new();
        private readonly List<Color> _colors = new();
        private readonly List<int> _tris = new();
        private Vector2[] _points = new Vector2[4];
        private UnityAction<SpriteRenderer> _spriteChanged;
        private Mesh _walls;
        private Mesh _dynamic;
        private Transform _quad;
        private CommandBuffer _commands;
        private Material _maskMat;
        private Material _composite;
        private RenderTexture _mask;
        private RenderTexture _blur;
        private Rect _bounds;
        private Vector2Int _targetSize;
        private int _outlineSize = 4;

        private void Awake()
        {
            _spriteChanged = CacheOutline;
            Cast(ball);
        }

        private void LateUpdate()
        {
            if (_placed.Count == 0)
                return;

            Vector2 center = view.transform.position;
            float height = view.orthographicSize;
            Vector2 half = new(height * view.aspect + ViewMargin, height + ViewMargin);
            Rect frame = Rect.MinMaxRect(center.x - half.x, center.y - half.y, center.x + half.x, center.y + half.y);

            ClearBuffers();
            foreach (SpriteRenderer render in _casters)
                DrawCaster(render, frame);

            _dynamic.Clear();
            Upload(_dynamic);
            RenderMask(frame);
        }

        private void OnDestroy() => ClearStage(false);

        public void Build(LevelMap level, Vector2 origin, string id)
        {
            ClearStage();
            Vector2 size = new Vector2(level.Width, level.Height) * LevelMap.Tile;
            _bounds = new Rect(origin.x, origin.y - size.y, size.x, size.y);
            Color back = view.backgroundColor;
            Color cover = back.linear;

            List<RectInt> walls = TakeWalls(level);
            _walls = MakeMesh("Wall Shadows");
            ClearBuffers();
            foreach (RectInt wall in walls)
            {
                WallPoints(origin, wall);
                OutlinePoly(4, 1f);
                Append(Color.white);
                DrawShadow(4, true);
            }
            Upload(_walls);

            ClearBuffers();
            foreach (RectInt wall in walls)
            {
                WallPoints(origin, wall);
                OutlinePoly(4, cover.a);
                Append(cover);
            }
            Mesh wallCover = MakeMesh("Wall Cover");
            Upload(wallCover);
            PlaceMesh(wallCover, CoverOrder, map.sharedMaterial);

            ClearBuffers();
            DrawGlow(back);
            Mesh glow = MakeMesh("Back Glow");
            Upload(glow);
            PlaceMesh(glow, GlowOrder, map.sharedMaterial);

            _dynamic = MakeMesh("Object Shadows");
            _dynamic.MarkDynamic();
            MakeComposite(back);
        }

        public void Clear()
        {
            ClearStage();
            foreach (SpriteRenderer render in _casters)
                if (render != ball)
                    render.UnregisterSpriteChangeCallback(_spriteChanged);

            _casters.Clear();
            _casters.Add(ball);
        }

        public void Cast(SpriteRenderer render, bool on = true)
        {
            if (on)
            {
                if (!_casters.Add(render))
                    return;

                CacheOutline(render);
                render.RegisterSpriteChangeCallback(_spriteChanged);
                ReserveShadows();
                return;
            }

            if (render != ball && _casters.Remove(render))
                render.UnregisterSpriteChangeCallback(_spriteChanged);
        }

        private void CacheOutline(SpriteRenderer render)
        {
            Sprite sprite = render.sprite;
            if (_outlines.ContainsKey(sprite))
                return;

            Vector2[] verts = sprite.vertices;
            Hull(verts, verts.Length);
            Vector2[] outline = _hull.ToArray();
            Bounds bounds = sprite.bounds;
            Vector2 center = bounds.center;
            Vector2 half = bounds.extents;
            float pixel = 1f / sprite.pixelsPerUnit;
            Vector2 inset = new(InsetScale(half.x, pixel), InsetScale(half.y, pixel));
            for (int i = 0; i < outline.Length; i++)
                outline[i] = center + Vector2.Scale(outline[i] - center, inset);

            _outlines.Add(sprite, outline);
            if (_hull.Count <= _outlineSize)
                return;

            _outlineSize = _hull.Count;
            Array.Resize(ref _points, _outlineSize);
            ReserveShadows();
        }

        private void ReserveShadows()
        {
            // 자르는 경계마다 꼭짓점이 하나씩 늘어날 수 있다.
            int edges = _casters.Count * _outlineSize;
            int verts = edges * 8;
            int tris = edges * 18;
            if (_verts.Capacity < verts)
                _verts.Capacity = verts * 2;
            if (_colors.Capacity < verts)
                _colors.Capacity = verts * 2;
            if (_tris.Capacity < tris)
                _tris.Capacity = tris * 2;
        }

        private void DrawGlow(Color back)
        {
            Vector2 center = _bounds.center;
            Vector2 half = _bounds.size * .5f;
            for (int y = 0; y <= GlowSteps; y++)
                for (int x = 0; x <= GlowSteps; x++)
                {
                    Vector2 point = _bounds.min + Vector2.Scale(_bounds.size, new Vector2(x, y) / GlowSteps);
                    float bright = Mathf.Lerp(GlowCenter, GlowEdge, Mathf.Clamp01(((point - center) / half).magnitude));
                    _verts.Add(point);
                    _colors.Add(new Color(back.r * bright, back.g * bright, back.b * bright, 1f).linear);
                }

            int row = GlowSteps + 1;
            for (int y = 0; y < GlowSteps; y++)
                for (int x = 0; x < GlowSteps; x++)
                {
                    int corner = y * row + x;
                    _tris.AddRange(new[] { corner, corner + row, corner + 1, corner + 1, corner + row, corner + row + 1 });
                }
        }

        private void DrawCaster(SpriteRenderer render, Rect frame)
        {
            if (!render.enabled || !render.gameObject.activeInHierarchy || render.color.a < .5f)
                return;

            Bounds bounds = render.bounds;
            Vector2 min = bounds.min;
            Vector2 max = bounds.max;
            Rect swept = Rect.MinMaxRect(min.x, min.y + Sweep.y, max.x + Sweep.x, max.y);
            if (!swept.Overlaps(frame) || !swept.Overlaps(_bounds))
                return;

            bool clip = swept.xMin < _bounds.xMin || swept.xMax > _bounds.xMax ||
                swept.yMin < _bounds.yMin || swept.yMax > _bounds.yMax;
            if (render.drawMode == SpriteDrawMode.Simple)
            {
                DrawShadow(SpritePoints(render), clip);
                return;
            }

            Vector2 half = (max - min) * .5f;
            Vector3 scale = render.transform.lossyScale;
            float pixel = 1f / render.sprite.pixelsPerUnit;
            Vector2 inset = new(Mathf.Min(half.x * .5f, Mathf.Abs(scale.x) * pixel),
                Mathf.Min(half.y * .5f, Mathf.Abs(scale.y) * pixel));
            BoxPoints(min + inset, max - inset);
            DrawShadow(4, clip);
        }

        private static float InsetScale(float half, float pixel) => 1f - pixel / Mathf.Max(half, pixel * 2f);

        private int SpritePoints(SpriteRenderer render)
        {
            Vector2[] outline = _outlines[render.sprite];
            Matrix4x4 pose = render.transform.localToWorldMatrix;
            float flipX = render.flipX ? -1f : 1f;
            float flipY = render.flipY ? -1f : 1f;
            // 뒤집힌 스프라이트도 꼭짓점 순서는 반시계 방향으로 맞춘다.
            float winding = (pose.m00 * pose.m11 - pose.m01 * pose.m10) * flipX * flipY;

            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 point = outline[winding < 0f ? outline.Length - 1 - i : i];
                _points[i] = pose.MultiplyPoint3x4(new Vector3(point.x * flipX, point.y * flipY));
            }

            return outline.Length;
        }

        private void WallPoints(Vector2 origin, RectInt wall)
        {
            Vector2 min = origin + new Vector2(wall.xMin, -wall.yMax) * LevelMap.Tile;
            Vector2 max = origin + new Vector2(wall.xMax, -wall.yMin) * LevelMap.Tile;
            BoxPoints(min, max);
        }

        private void BoxPoints(Vector2 min, Vector2 max)
        {
            _points[0] = min;
            _points[1] = new(max.x, min.y);
            _points[2] = max;
            _points[3] = new(min.x, max.y);
        }

        private void DrawShadow(int count, bool clip)
        {
            if (count < 3)
                return;

            Vector2 start = _points[count - 1];
            for (int i = 0; i < count; i++)
            {
                Vector2 end = _points[i];
                Vector2 edge = end - start;
                Vector2 normal = new(edge.y, -edge.x);
                if (Vector2.Dot(normal, Sweep) > 0f)
                    DrawTail(start, end, clip);

                start = end;
            }
        }

        private void OutlinePoly(int count, float alpha)
        {
            _poly.Clear();
            for (int i = 0; i < count; i++)
                _poly.Add((_points[i], alpha));
        }

        private void DrawTail(Vector2 start, Vector2 end, bool clip)
        {
            _poly.Clear();
            _poly.Add((start, 1f));
            _poly.Add((start + Sweep, 0f));
            _poly.Add((end + Sweep, 0f));
            _poly.Add((end, 1f));
            if (clip)
                ClipPoly();

            Append(Color.white);
        }

        private void Hull(Vector2[] points, int count)
        {
            _hull.Clear();
            if (count < 2)
                return;

            Array.Sort(points, 0, count, PointOrder);
            for (int i = 0; i < count; i++)
                PushPoint(points[i], 1);

            int lower = _hull.Count;
            for (int i = count - 2; i >= 0; i--)
                PushPoint(points[i], lower);

            _hull.RemoveAt(_hull.Count - 1);
        }

        private void PushPoint(Vector2 point, int floor)
        {
            while (_hull.Count > floor)
            {
                Vector2 end = _hull[_hull.Count - 1];
                Vector2 start = _hull[_hull.Count - 2];
                Vector2 edge = end - start;
                Vector2 turn = point - end;
                if (edge.x * turn.y > edge.y * turn.x)
                    break;

                _hull.RemoveAt(_hull.Count - 1);
            }
            _hull.Add(point);
        }

        private static int ComparePoints(Vector2 left, Vector2 right)
        {
            int x = left.x.CompareTo(right.x);
            return x != 0 ? x : left.y.CompareTo(right.y);
        }

        private void ClipPoly()
        {
            Clip(_poly, _cut, 0, _bounds.xMin, 1f);
            Clip(_cut, _poly, 0, _bounds.xMax, -1f);
            Clip(_poly, _cut, 1, _bounds.yMin, 1f);
            Clip(_cut, _poly, 1, _bounds.yMax, -1f);
        }

        private static void Clip(List<(Vector2 Point, float Alpha)> poly, List<(Vector2 Point, float Alpha)> cut,
            int axis, float edge, float sign)
        {
            cut.Clear();
            if (poly.Count == 0)
                return;

            (Vector2 prev, float prevAlpha) = poly[poly.Count - 1];
            float from = (prev[axis] - edge) * sign;
            foreach ((Vector2 point, float alpha) in poly)
            {
                float to = (point[axis] - edge) * sign;
                if ((from < 0f) != (to < 0f))
                {
                    float t = from / (from - to);
                    Vector2 cross = Vector2.LerpUnclamped(prev, point, t);
                    cross[axis] = edge;
                    cut.Add((cross, Mathf.LerpUnclamped(prevAlpha, alpha, t)));
                }
                if (to >= 0f)
                    cut.Add((point, alpha));

                prev = point;
                prevAlpha = alpha;
                from = to;
            }
        }

        private void Append(Color color)
        {
            if (_poly.Count < 3)
                return;

            int first = _verts.Count;
            foreach ((Vector2 point, float alpha) in _poly)
            {
                _verts.Add(point);
                color.a = alpha;
                _colors.Add(color);
            }

            for (int i = 1; i < _poly.Count - 1; i++)
            {
                _tris.Add(first);
                _tris.Add(first + i + 1);
                _tris.Add(first + i);
            }
        }

        private void MakeComposite(Color back)
        {
            _maskMat = new Material(shadowShader);
            _maskMat.SetFloat(BlurId, BlurRadius);
            _composite = new Material(shadowShader);
            Color tint = new Color(back.r * ShadowTint, back.g * ShadowTint, back.b * ShadowTint * CoolShift).linear;
            _composite.SetVector(TintId, new Vector4(tint.r, tint.g, tint.b, MaxAlpha));
            _composite.SetVector(BoundsId, new Vector4(_bounds.xMin, _bounds.yMin, _bounds.xMax, _bounds.yMax));
            _commands = new CommandBuffer { name = "Level Shadow Mask" };
            ResizeTargets();

            Mesh quad = MakeMesh("Level Shadow");
            quad.vertices = new[] { Vector3.zero, Vector3.right, new Vector3(1f, 1f), Vector3.up };
            quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            _quad = PlaceMesh(quad, ShadowOrder, _composite);
        }

        private void RenderMask(Rect frame)
        {
            ResizeTargets();
            _quad.position = frame.min;
            _quad.localScale = new Vector3(frame.width, frame.height, 1f);
            Matrix4x4 projection = Matrix4x4.Ortho(frame.xMin, frame.xMax, frame.yMin, frame.yMax, -1f, 1f);
            _maskMat.SetMatrix(ProjectionId, GL.GetGPUProjectionMatrix(projection, true));

            RenderTexture active = RenderTexture.active;
            _commands.Clear();
            _commands.SetRenderTarget(_mask);
            _commands.ClearRenderTarget(false, true, Color.clear);
            if (_walls.vertexCount > 0)
                _commands.DrawMesh(_walls, Matrix4x4.identity, _maskMat, 0, 0);
            if (_dynamic.vertexCount > 0)
                _commands.DrawMesh(_dynamic, Matrix4x4.identity, _maskMat, 0, 0);

            Graphics.ExecuteCommandBuffer(_commands);
            Graphics.Blit(_mask, _blur, _maskMat, 1);
            Graphics.Blit(_blur, _mask, _maskMat, 2);
            RenderTexture.active = active;
        }

        private void ResizeTargets()
        {
            Vector2Int size = new(Mathf.Max(1, Mathf.CeilToInt(view.pixelWidth * BufferScale)),
                Mathf.Max(1, Mathf.CeilToInt(view.pixelHeight * BufferScale)));
            if (size == _targetSize && _mask.IsCreated() && _blur.IsCreated())
                return;

            ReleaseTargets();
            _targetSize = size;
            RenderTextureFormat format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.R8) &&
                SystemInfo.SupportsBlendingOnRenderTextureFormat(RenderTextureFormat.R8)
                ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
            _mask = MakeTarget(size, format);
            _blur = MakeTarget(size, format);
            _composite.SetTexture(MaskId, _mask);
        }

        private static RenderTexture MakeTarget(Vector2Int size, RenderTextureFormat format)
        {
            RenderTexture target = new(size.x, size.y, 0, format, RenderTextureReadWrite.Linear)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            target.Create();
            return target;
        }

        private void ReleaseTargets()
        {
            if (_targetSize.x == 0)
                return;

            _commands.Clear();
            _mask.Release();
            _blur.Release();
            Destroy(_mask);
            Destroy(_blur);
            _targetSize = Vector2Int.zero;
        }

        private static Mesh MakeMesh(string title) => new() { name = title, indexFormat = IndexFormat.UInt32 };

        private Transform PlaceMesh(Mesh mesh, int order, Material material)
        {
            GameObject piece = new(mesh.name);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer render = piece.AddComponent<MeshRenderer>();
            render.sharedMaterial = material;
            render.sortingLayerID = map.sortingLayerID;
            render.sortingOrder = order;
            _placed.Add((piece, mesh));
            return piece.transform;
        }

        private void ClearStage(bool hide = true)
        {
            if (_placed.Count == 0)
                return;

            foreach ((GameObject piece, Mesh mesh) in _placed)
            {
                if (hide)
                    piece.SetActive(false);
                Destroy(mesh);
                Destroy(piece);
            }
            _placed.Clear();
            ReleaseTargets();
            _commands.Release();
            Destroy(_walls);
            Destroy(_dynamic);
            Destroy(_maskMat);
            Destroy(_composite);
        }

        private void ClearBuffers()
        {
            _verts.Clear();
            _colors.Clear();
            _tris.Clear();
        }

        private void Upload(Mesh mesh)
        {
            mesh.SetVertices(_verts);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_tris, 0);
        }

        private static List<RectInt> TakeWalls(LevelMap level)
        {
            int width = level.Width;
            int height = level.Height;
            bool[,] walls = new bool[width, height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    walls[x, y] = level.Solid(x, y);

            List<RectInt> boxes = new();
            for (int cell = 0; cell < width * height; cell++)
            {
                int x = cell % width;
                int y = cell / width;
                if (walls[x, y])
                    boxes.Add(TakeWall(walls, x, y, width, height));
            }

            return boxes;
        }

        private static RectInt TakeWall(bool[,] walls, int x, int y, int width, int height)
        {
            int right = x + 1;
            while (right < width && walls[right, y])
                right++;

            int bottom = y + 1;
            while (bottom < height && WallRow(walls, x, right, bottom))
                bottom++;

            for (int row = y; row < bottom; row++)
                for (int col = x; col < right; col++)
                    walls[col, row] = false;

            return new RectInt(x, y, right - x, bottom - y);
        }

        private static bool WallRow(bool[,] walls, int left, int right, int y)
        {
            for (int x = left; x < right; x++)
                if (!walls[x, y])
                    return false;

            return true;
        }
    }
}
