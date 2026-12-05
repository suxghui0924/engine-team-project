using UnityEngine;
using UnityEngine.Rendering;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class GpuParticles
    {
        private const int MaxCount = 256;
        private const float Dead = -1e6f;

        private static readonly int ClockId = Shader.PropertyToID("_RoundsClock");
        private static readonly int SpawnId = Shader.PropertyToID("_Spawn");

        private readonly Vector4[] _spawn = new Vector4[MaxCount];
        private readonly MaterialPropertyBlock _block = new();
        private readonly MeshRenderer _renderer;
        private readonly int _count;

        public GpuParticles(Transform parent, Material material, int count, int order)
        {
            _count = count;
            for (int i = 0; i < MaxCount; i++)
                _spawn[i] = new Vector4(0f, 0f, Dead, 1f);

            Vector3[] points = new Vector3[count * 4];
            Vector2[] corners = new Vector2[count * 4];
            Vector2[] indices = new Vector2[count * 4];
            int[] triangles = new int[count * 6];
            Vector2[] quad = { new(-1f, -1f), new(1f, -1f), new(1f, 1f), new(-1f, 1f) };

            for (int i = 0; i < count; i++)
            {
                for (int corner = 0; corner < 4; corner++)
                {
                    corners[i * 4 + corner] = quad[corner];
                    indices[i * 4 + corner] = new Vector2(i, 0f);
                }

                int at = i * 4;
                int tri = i * 6;
                triangles[tri] = at;
                triangles[tri + 1] = at + 2;
                triangles[tri + 2] = at + 1;
                triangles[tri + 3] = at;
                triangles[tri + 4] = at + 3;
                triangles[tri + 5] = at + 2;
            }

            Mesh mesh = new()
            {
                vertices = points,
                uv = corners,
                uv2 = indices,
                triangles = triangles,
                bounds = new Bounds(Vector3.zero, Vector3.one * 4000f)
            };

            GameObject host = new("Gpu");
            host.transform.SetParent(parent, false);
            host.AddComponent<MeshFilter>().sharedMesh = mesh;
            _renderer = host.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.sortingOrder = order;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            Apply();
        }

        public static void Tick() => Shader.SetGlobalFloat(ClockId, Time.time);

        public void Emit(int index, Vector2 pos, float scale) => _spawn[index] = new Vector4(pos.x, pos.y, Time.time, scale);

        public void Burst(Vector2 pos, float scale)
        {
            for (int i = 0; i < _count; i++)
                Emit(i, pos, scale);

            Apply();
        }

        public void Apply()
        {
            _block.SetVectorArray(SpawnId, _spawn);
            _renderer.SetPropertyBlock(_block);
        }

        public void SetFloat(string name, float value) => _block.SetFloat(name, value);

        public void SetVector(string name, Vector4 value) => _block.SetVector(name, value);

        public void SetColor(string name, Color value) => _block.SetColor(name, value);

        public void Release()
        {
            _renderer.enabled = false;
            Object.Destroy(_renderer.GetComponent<MeshFilter>().sharedMesh);
            Object.Destroy(_renderer.gameObject);
        }
    }
}
