using System;
using System.IO;
using UnityEngine;
using WorkFolder.SUH._Scripts.Boot.Interface;

namespace WorkFolder.SUH._Scripts.Boot.Save
{
    public sealed class JsonSettingsStore : ISettingsStore
    {
        private const string FileName = "settings.json";

        private readonly string _path;

        public SettingsData Settings { get; }

        public JsonSettingsStore()
        {
            _path = Path.Combine(Application.persistentDataPath, FileName);
            Settings = new SettingsData();
            if (!File.Exists(_path))
                return;

            try
            {
                JsonUtility.FromJsonOverwrite(File.ReadAllText(_path), Settings);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("설정 손상");
            }
        }

        public void Save() => File.WriteAllText(_path, JsonUtility.ToJson(Settings, true));
    }
}
