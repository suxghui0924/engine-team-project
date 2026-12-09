using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class DustField : MonoBehaviour
    {
        private const int DustCount = 14;

        [SerializeField] private Material material;
        [SerializeField] private int order;

        private void Awake() => new GpuParticles(transform, material, DustCount, order);

        private void Update() => GpuParticles.Tick();
    }
}
