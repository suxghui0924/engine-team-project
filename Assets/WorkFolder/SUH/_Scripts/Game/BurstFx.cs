using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class BurstFx : MonoBehaviour
    {
        private const int ShardCount = 56;
        private const int SparkCount = 30;

        [SerializeField] private Material shardMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private int order = 97;

        private GpuParticles _shards;
        private GpuParticles _sparks;

        private void Awake()
        {
            _shards = new GpuParticles(transform, shardMaterial, ShardCount, order);
            _sparks = new GpuParticles(transform, sparkMaterial, SparkCount, order);
        }

        private void Update() => GpuParticles.Tick();

        public void Play(Vector2 center) => Play(center, 1f);

        public void PlayBody(Vector2 center) => Play(center, .25f);

        private void Play(Vector2 center, float scale)
        {
            GpuParticles.Tick();
            _shards.Burst(center, scale);
            _sparks.Burst(center, scale);
        }
    }
}
