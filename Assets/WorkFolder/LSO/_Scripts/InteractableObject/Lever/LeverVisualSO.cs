using DG.Tweening;
using UnityEngine;

namespace WorkFolder.LSO._Scripts.InteractableObject.Lever
{
    [CreateAssetMenu(fileName = "New Lever Visual SO", menuName = "SO/Gimmick/Lever Visual", order = 0)]
    public sealed class LeverVisualSO : ScriptableObject
    {
        [field: SerializeField] public Sprite offSprite { get; private set; }
        [field: SerializeField] public Sprite onSprite { get; private set; }
        [field: SerializeField] public float offAngle { get; private set; } = 40f;
        [field: SerializeField] public float onAngle { get; private set; } = -40f;
        [field: SerializeField, Min(0f)] public float duration { get; private set; } = .2f;
        [field: SerializeField] public Ease ease { get; private set; } = Ease.OutBack;
    }
}
