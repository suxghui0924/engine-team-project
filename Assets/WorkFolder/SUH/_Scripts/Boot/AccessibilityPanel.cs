using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.ServiceLocator;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Boot.Interface;
using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class AccessibilityPanel : MonoBehaviour
    {
        [SerializeField] private BootVolumeController volumeController;
        [SerializeField] private OptionRow shakeRow;
        [SerializeField] private OptionRow bulgeRow;
        [SerializeField] private OptionRow raycastRow;
        [SerializeField] private OptionRow colorRow;
        [SerializeField] private Button continueButton;
        [SerializeField] private Image preview;
        [SerializeField] private Sprite[] previewSprites;

        private PanelFader _panel;
        private ISettingsStore _store;
        private ILocalizer _localizer;
        private UniTaskCompletionSource _done;

        private void Awake()
        {
            _panel = GetComponent<PanelFader>();
            _store = ServiceLocator.Get<ISettingsStore>();
            _localizer = ServiceLocator.Get<ILocalizer>();

            shakeRow.Bind(ToggleShake);
            bulgeRow.Bind(ToggleBulge);
            raycastRow.Bind(ToggleRaycast);
            colorRow.Bind(CycleColor);
            continueButton.onClick.AddListener(() => _done.TrySetResult());
        }

        public async UniTask Open(CancellationToken token)
        {
            _done = new();
            Refresh();
            await _panel.Show(token);
            bulgeRow.Main.Select();
            await _done.Task.AttachExternalCancellation(token);
            await _panel.Hide(token);
        }

        private void ToggleShake(int step)
        {
            _store.Settings.screenShakeEnabled = !_store.Settings.screenShakeEnabled;
            ApplyAndSave();
        }

        private void ToggleBulge(int step)
        {
            _store.Settings.bulgeEnabled = !_store.Settings.bulgeEnabled;
            ApplyAndSave();
        }

        private void ToggleRaycast(int step)
        {
            _store.Settings.raycastEnabled = !_store.Settings.raycastEnabled;
            ApplyAndSave();
        }

        private void CycleColor(int step)
        {
            int count = Enum.GetValues(typeof(ColorVisionMode)).Length;
            int next = ((int)_store.Settings.colorMode + step + count) % count;
            _store.Settings.colorMode = (ColorVisionMode)next;
            ApplyAndSave();
        }

        private void ApplyAndSave()
        {
            volumeController.Apply(_store.Settings);
            _store.Save();
            Refresh();
        }

        private void Refresh()
        {
            SettingsData settings = _store.Settings;
            shakeRow.Label.text = Line("access_shake", OnOff(settings.screenShakeEnabled));
            bulgeRow.Label.text = Line("access_bulge", OnOff(settings.bulgeEnabled));
            raycastRow.Label.text = Line("access_raycast", OnOff(settings.raycastEnabled));
            colorRow.Label.text = Line("access_color", _localizer.Get(ColorKey(settings.colorMode)));
            preview.sprite = previewSprites[(settings.bulgeEnabled ? 2 : 0) + (settings.raycastEnabled ? 1 : 0)];
        }

        private string Line(string key, string value) => $"{_localizer.Get(key)}: {value}";

        private string OnOff(bool on) => _localizer.Get(on ? "on" : "off");

        private static string ColorKey(ColorVisionMode mode) => mode switch
        {
            ColorVisionMode.Deuteranopia => "color_deut",
            ColorVisionMode.Protanopia => "color_prot",
            ColorVisionMode.Tritanopia => "color_trit",
            _ => "color_std"
        };

        [Serializable]
        public sealed class OptionRow
        {
            [SerializeField] private Button main;
            [SerializeField] private Button prev;
            [SerializeField] private Button next;
            [SerializeField] private TMP_Text label;

            public Button Main => main;
            public TMP_Text Label => label;

            public void Bind(Action<int> step)
            {
                main.onClick.AddListener(() => step(1));
                prev.onClick.AddListener(() => step(-1));
                next.onClick.AddListener(() => step(1));
            }
        }
    }
}
