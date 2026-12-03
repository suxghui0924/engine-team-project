using System.Collections.Generic;
using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Boot.Interface
{
    public interface ISaveSlotStore
    {
        int SlotCount { get; }
        SaveSlotData GetSlot(int index);
        void CreateOrTouchSlot(int index, string sceneName);
        void CreateSlot(int index, string playerName);
        void SaveProgress(int index, int stage, int unlocked, int gems, float playSeconds, int percent);
        void CopySlot(int from, int to);
        void DeleteSlot(int index);
        IReadOnlyList<AchievementRecord> Achievements { get; }
        void UnlockAchievement(string id);
    }
}
