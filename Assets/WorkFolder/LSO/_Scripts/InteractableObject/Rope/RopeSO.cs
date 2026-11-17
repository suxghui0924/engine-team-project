using UnityEngine;

namespace WorkFolder.LSO._Scripts.InteractableObject.Rope
{
    [CreateAssetMenu(fileName = "New Rope SO", menuName = "SO/Gimmick/Rope", order = 0)]
    public sealed class RopeSO : ScriptableObject
    {
        [field: SerializeField] public float SwingGravity { get; private set; } = 25f;
        [field: SerializeField] public float PushAccel { get; private set; } = 6f;
        [field: SerializeField] public float Damping { get; private set; } = .995f;
        [field: SerializeField] public float MaxAngle { get; private set; } = 75f;
        [field: SerializeField] public float MaxAngVel { get; private set; } = 8f;
        [field: SerializeField] public float LaunchBoost { get; private set; } = 1.2f;
        [field: SerializeField] public float MinLaunchSpeed { get; private set; } = 8f;
    }
}
