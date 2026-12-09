using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WorkFolder.SUH._Scripts.Boot.Interface;

namespace WorkFolder.SUH._Scripts.Boot.Save
{
    public sealed class SaveSlotStore : ISaveSlotStore
    {
        private const int MaxSlots = 3;
        private const string AchievementsFileName = "achievements.json";

        private readonly SaveSlotData[] _slots = new SaveSlotData[MaxSlots];
        private readonly AchievementCollection _achievements;
        private readonly string _basePath;

        public int SlotCount => MaxSlots;
        public IReadOnlyList<AchievementRecord> Achievements => _achievements.records;

        public SaveSlotStore()
        {
            _basePath = Application.persistentDataPath;
            for (int i = 0; i < MaxSlots; i++)
                _slots[i] = LoadSlot(i);

            _achievements = LoadAchievements();
        }

        public SaveSlotData GetSlot(int index) => _slots[index];

        public void CreateOrTouchSlot(int index, string sceneName)
        {
            SaveSlotData slot = _slots[index];
            slot.slotIndex = index;
            slot.occupied = true;
            slot.sceneName = sceneName;
            slot.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(SlotPath(index), JsonUtility.ToJson(slot, true));
        }

        public void CreateSlot(int index, string playerName)
        {
            SaveSlotData slot = new()
            {
                slotIndex = index,
                occupied = true,
                playerName = playerName,
                savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };
            _slots[index] = slot;
            File.WriteAllText(SlotPath(index), JsonUtility.ToJson(slot, true));
        }

        public void SaveProgress(int index, int stage, int unlocked, int gems, float playSeconds, int percent)
        {
            SaveSlotData slot = _slots[index];
            slot.slotIndex = index;
            slot.occupied = true;
            slot.stage = stage;
            slot.unlocked = unlocked;
            slot.gems = gems;
            slot.playSeconds = playSeconds;
            slot.progressPercent = percent;
            slot.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(SlotPath(index), JsonUtility.ToJson(slot, true));
        }

        public void CopySlot(int from, int to)
        {
            SaveSlotData slot = JsonUtility.FromJson<SaveSlotData>(JsonUtility.ToJson(_slots[from]));
            slot.slotIndex = to;
            _slots[to] = slot;
            File.WriteAllText(SlotPath(to), JsonUtility.ToJson(slot, true));
        }

        public void DeleteSlot(int index)
        {
            string path = SlotPath(index);
            if (File.Exists(path))
                File.Delete(path);

            _slots[index] = new SaveSlotData { slotIndex = index };
        }

        public void UnlockAchievement(string id)
        {
            foreach (AchievementRecord record in _achievements.records)
            {
                if (record.id != id || record.unlocked)
                    continue;

                record.unlocked = true;
                SaveAchievements();
                return;
            }
        }

        private SaveSlotData LoadSlot(int index)
        {
            string path = SlotPath(index);
            if (!File.Exists(path))
                return new SaveSlotData { slotIndex = index };

            SaveSlotData loaded = new();
            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(path), loaded);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("세이브 손상");
                loaded = new SaveSlotData();
            }

            loaded.slotIndex = index;
            return loaded;
        }

        private AchievementCollection LoadAchievements()
        {
            string path = Path.Combine(_basePath, AchievementsFileName);
            if (File.Exists(path))
            {
                AchievementCollection loaded = new();
                try
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(path), loaded);
                }
                catch (ArgumentException)
                {
                    Debug.LogWarning("업적 손상");
                }

                if (loaded.records.Length > 0)
                    return loaded;
            }

            AchievementCollection defaults = new()
            {
                records = new[]
                {
                    new AchievementRecord { id = "first_step", titleKey = "feat_first_step_title", descKey = "feat_first_step_desc" },
                    new AchievementRecord { id = "first_possess", titleKey = "feat_first_possess_title", descKey = "feat_first_possess_desc" },
                    new AchievementRecord { id = "factory_sector", titleKey = "feat_factory_title", descKey = "feat_factory_desc" },
                    new AchievementRecord { id = "no_hit_sector", titleKey = "feat_survivor_title", descKey = "feat_survivor_desc" }
                }
            };
            File.WriteAllText(path, JsonUtility.ToJson(defaults, true));
            return defaults;
        }

        private void SaveAchievements()
        {
            string path = Path.Combine(_basePath, AchievementsFileName);
            File.WriteAllText(path, JsonUtility.ToJson(_achievements, true));
        }

        private string SlotPath(int index) => Path.Combine(_basePath, $"save_slot_{index}.json");
    }
}
