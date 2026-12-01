using DevLib.ServiceLocator;
using TMPro;
using UnityEngine;
using WorkFolder.SUH._Scripts.Boot.Interface;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;

        private TMP_Text _text;
        private ILocalizer _localizer;

        private void Awake()
        {
            _text = GetComponent<TMP_Text>();
            _localizer = ServiceLocator.Get<ILocalizer>();
        }

        private void OnEnable()
        {
            _localizer.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => _localizer.Changed -= Refresh;

        private void Refresh() => _text.text = _localizer.Get(key);
    }
}
