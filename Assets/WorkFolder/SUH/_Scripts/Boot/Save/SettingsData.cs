using System;

namespace WorkFolder.SUH._Scripts.Boot.Save
{
    [Serializable]
    public sealed class SettingsData
    {
        public bool setupDone;
        public Language language = Language.Korean;
        public bool bulgeEnabled = true;
        public bool raycastEnabled;
        public bool bloomEnabled = true;
        public bool screenShakeEnabled = true;
        public bool hintsEnabled = true;
        public int screenMode;
        public int resolutionIndex = 2;
        public bool invincible;
        public float musicVolume = 1f;
        public float sfxVolume = 1f;
        public float uiVolume = 1f;
        public float masterVolume = 0.8f;
        public ColorVisionMode colorMode = ColorVisionMode.Standard;
        public int activeSlot;
    }
}
