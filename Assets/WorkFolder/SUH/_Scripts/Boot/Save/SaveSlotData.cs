using System;

namespace WorkFolder.SUH._Scripts.Boot.Save
{
    [Serializable]
    public sealed class SaveSlotData
    {
        public int slotIndex;
        public string playerName = "";
        public bool occupied;
        public string sceneName = "DemoScene";
        public string savedAt = "";
        public float playSeconds;
        public int progressPercent;
        public int stage;
        public int unlocked;
        public int gems;
    }

    [Serializable]
    public sealed class AchievementRecord
    {
        public string id;
        public string titleKey;
        public string descKey;
        public bool unlocked;
    }

    [Serializable]
    public sealed class AchievementCollection
    {
        public AchievementRecord[] records = Array.Empty<AchievementRecord>();
    }
}
