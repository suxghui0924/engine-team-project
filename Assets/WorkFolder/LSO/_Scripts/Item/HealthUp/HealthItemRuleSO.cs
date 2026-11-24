using UnityEngine;

namespace WorkFolder.LSO._Scripts.Item.HealthUp
{
    [CreateAssetMenu(fileName = "New Health Item SO", menuName = "SO/Item/Health Piece", order = 0)]
    public sealed class HealthItemRuleSO : ScriptableObject
    {
        [field: SerializeField] public int Amount { get; private set; } = 1;
        [field: SerializeField, Min(1)] public int PiecesPerHeart { get; private set; } = 4;
    }
}