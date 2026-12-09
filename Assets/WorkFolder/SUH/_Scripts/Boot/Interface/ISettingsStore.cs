using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Boot.Interface
{
    public interface ISettingsStore
    {
        SettingsData Settings { get; }

        void Save();
    }
}
