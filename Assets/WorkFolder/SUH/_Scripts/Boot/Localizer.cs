using System.Collections.Generic;
using WorkFolder.SUH._Scripts.Boot.Data;
using WorkFolder.SUH._Scripts.Boot.Interface;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class Localizer : ILocalizer
    {
        private readonly Dictionary<string, string[]> _lines = new();
        private readonly ISettingsStore _store;

        public event System.Action Changed;

        public Language Current => _store.Settings.language;

        public Localizer(TextTableSO table, ISettingsStore store)
        {
            _store = store;
            foreach (TextEntry entry in table.entries)
                _lines[entry.key] = entry.lines;
        }

        public string Get(string key) => _lines.TryGetValue(key, out string[] lines) ? lines[(int)Current] : key;

        public void SetLanguage(Language language)
        {
            _store.Settings.language = language;
            _store.Save();
            Changed?.Invoke();
        }
    }
}
