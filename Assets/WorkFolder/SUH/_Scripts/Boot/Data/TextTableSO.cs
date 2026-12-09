using System;
using UnityEngine;

namespace WorkFolder.SUH._Scripts.Boot.Data
{
    [CreateAssetMenu(fileName = "New Text Table SO", menuName = "SO/UI/Text Table", order = 0)]
    public sealed class TextTableSO : ScriptableObject
    {
        [field: SerializeField] public TextEntry[] entries { get; private set; } = Array.Empty<TextEntry>();
    }

    [Serializable]
    public sealed class TextEntry
    {
        [field: SerializeField] public string key { get; private set; }
        [field: SerializeField] public string[] lines { get; private set; }
    }
}
