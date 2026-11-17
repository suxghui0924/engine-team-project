using UnityEngine;

namespace WorkFolder.LSO._Scripts.Trap
{
    [CreateAssetMenu(fileName = "New Hazard SO", menuName = "SO/Gimmick/Hazard", order = 0)]
    public sealed class HazardSO : ScriptableObject
    {
        [field: SerializeField] public float damage { get; private set; } = 1f;
        [field: SerializeField] public float cooldown { get; private set; } = .5f;
    }
}
