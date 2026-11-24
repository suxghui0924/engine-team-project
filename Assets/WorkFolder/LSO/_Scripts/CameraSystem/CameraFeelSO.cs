using UnityEngine;

namespace WorkFolder.LSO._Scripts.CameraSystem
{
    [CreateAssetMenu(fileName = "New Camera Feel SO", menuName = "SO/Camera/Camera Feel", order = 0)]
    public sealed class CameraFeelSO : ScriptableObject
    {
        [field: SerializeField] public float horizontalOffset { get; private set; } = 1.5f;
        [field: SerializeField] public float horizontalSmoothTime { get; private set; } = 0.25f;
        [field: SerializeField] public float riseLeash { get; private set; } = 4f;
        [field: SerializeField] public float fallLeash { get; private set; } = 2.5f;
        [field: SerializeField] public float verticalSmoothTime { get; private set; } = 0.25f;
        [field: SerializeField] public float fallSmoothTime { get; private set; } = 0.12f;
        [field: SerializeField] public float lookDelay { get; private set; } = 0.4f;
        [field: SerializeField] public float lookUpOffset { get; private set; } = 3f;
        [field: SerializeField] public float lookDownOffset { get; private set; } = -3f;
    }
}
