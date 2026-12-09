using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class SplatFx : MonoBehaviour
    {
        private const int DropCount = 42;

        [SerializeField] private Material dropMaterial;
        [SerializeField] private Material ringMaterial;
        [SerializeField] private int order = 96;

        private GpuParticles _drops;
        private GpuParticles _ring;

        private void Awake()
        {
            _drops = new GpuParticles(transform, dropMaterial, DropCount, order);
            _ring = new GpuParticles(transform, ringMaterial, 1, order);
        }

        private void Update() => GpuParticles.Tick();

        public void Play(Vector2 pos)
        {
            GpuParticles.Tick();
            _drops.Burst(pos, 1f);
            _ring.Burst(pos, 1f);
        }
    }
}
