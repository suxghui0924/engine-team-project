using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.ServiceLocator;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Boot.Interface;
using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class OptionsPanel : MonoBehaviour
    {
        private static readonly string[] LanguageLabels =
        {
            "English",
            "Français",
            "Italiano",
            "Español",
            "Português",
            "日本語",
            "한국어",
            "Deutsch",
            "Русский"
        };

        private static readonly Color TabNormal = Color.white;
        private static readonly Color TabCurrent = new(0.18f, 0.61f, 0.85f, 1f);
        private static readonly Color LabelNormal = Color.white;

        [SerializeField] private BootVolumeController volumeController;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private AccessibilityPanel.OptionRow resolutionRow;
        [SerializeField] private AccessibilityPanel.OptionRow screenRow;
        [SerializeField] private AccessibilityPanel.OptionRow shakeRow;
        [SerializeField] private AccessibilityPanel.OptionRow bulgeRow;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider uiSlider;
        [SerializeField] private TMP_Text musicLabel;
        [SerializeField] private TMP_Text sfxLabel;
        [SerializeField] private TMP_Text uiLabel;
        [SerializeField] private AccessibilityPanel.OptionRow languageRow;
        [SerializeField] private AccessibilityPanel.OptionRow raycastRow;
        [SerializeField] private AccessibilityPanel.OptionRow colorRow;
        [SerializeField] private AccessibilityPanel.OptionRow invincibleRow;
        [SerializeField] private AccessibilityPanel.OptionRow hintsRow;
        [SerializeField] private BackHint hint;
        [SerializeField] private Button backButton;

        private PanelFader _panel;
        private ISettingsStore _store;
        private ILocalizer _localizer;
        private UniTaskCompletionSource _done;
        private Selectable[] _firstRows;
        private int _tab;

        public PanelFader Fader => _panel;

        private void Awake()
        {
            _panel = GetComponent<PanelFader>();
            _store = ServiceLocator.Get<ISettingsStore>();
            _localizer = ServiceLocator.Get<ILocalizer>();

            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                tabButtons[i].onClick.AddListener(() => SetTab(index));
            }

            resolutionRow.Bind(CycleResolution);
            screenRow.Bind(CycleScreen);
            shakeRow.Bind(_ => Toggle(ref _store.Settings.screenShakeEnabled));
            bulgeRow.Bind(_ => Toggle(ref _store.Settings.bulgeEnabled));
            languageRow.Bind(CycleLanguage);
            raycastRow.Bind(_ => Toggle(ref _store.Settings.raycastEnabled));
            colorRow.Bind(CycleColor);
            invincibleRow.Bind(_ => Toggle(ref _store.Settings.invincible));
            hintsRow.Bind(_ => Toggle(ref _store.Settings.hintsEnabled));

            musicSlider.onValueChanged.AddListener(value => SetVolume(ref _store.Settings.musicVolume, value));
            sfxSlider.onValueChanged.AddListener(value => SetVolume(ref _store.Settings.sfxVolume, value));
            uiSlider.onValueChanged.AddListener(value => SetVolume(ref _store.Settings.uiVolume, value));
            backButton.onClick.AddListener(() => _done.TrySetResult());

            _firstRows = new Selectable[]
            {
                resolutionRow.Main,
                musicSlider,
                languageRow.Main,
                raycastRow.Main
            };
        }

        private void OnEnable() => _localizer.Changed += Refresh;

        private void OnDisable() => _localizer.Changed -= Refresh;

        private void Update()
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;
            musicLabel.color = selected == musicSlider.gameObject ? TabCurrent : LabelNormal;
            sfxLabel.color = selected == sfxSlider.gameObject ? TabCurrent : LabelNormal;
            uiLabel.color = selected == uiSlider.gameObject ? TabCurrent : LabelNormal;
        }

        public void Begin()
        {
            hint.Hide();
            SetTab(0);
        }

        public async UniTask Wait(CancellationToken token)
        {
            _done = new();
            hint.Play(token).Forget();

            using (new BootNavWake(tabButtons[_tab]))
            using (new BootCancelAction(() => _done.TrySetResult()))
                await _done.Task.AttachExternalCancellation(token);
        }

        private void SetTab(int index)
        {
            _tab = index;

            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].SetActive(i == index);

                ColorBlock colors = tabButtons[i].colors;
                colors.normalColor = i == index ? TabCurrent : TabNormal;
                tabButtons[i].colors = colors;

                Navigation tabNav = tabButtons[i].navigation;
                tabNav.selectOnDown = _firstRows[index];
                tabButtons[i].navigation = tabNav;
            }

            Navigation rowNav = _firstRows[index].navigation;
            rowNav.selectOnUp = tabButtons[index];
            _firstRows[index].navigation = rowNav;
            Refresh();
        }

        private void CycleResolution(int step)
        {
            int count = BootVolumeController.Resolutions.Length;
            _store.Settings.resolutionIndex = (_store.Settings.resolutionIndex + step + count) % count;
            ApplyAndSave();
        }

        private void CycleScreen(int step)
        {
            int count = BootVolumeController.ScreenModes.Length;
            _store.Settings.screenMode = (_store.Settings.screenMode + step + count) % count;
            ApplyAndSave();
        }

        private void CycleLanguage(int step)
        {
            int count = LanguageLabels.Length;
            int next = ((int)_localizer.Current + step + count) % count;
            _localizer.SetLanguage((Language)next);
        }

        private void CycleColor(int step)
        {
            int count = Enum.GetValues(typeof(ColorVisionMode)).Length;
            _store.Settings.colorMode = (ColorVisionMode)(((int)_store.Settings.colorMode + step + count) % count);
            ApplyAndSave();
        }

        private void Toggle(ref bool flag)
        {
            flag = !flag;
            ApplyAndSave();
        }

        private void SetVolume(ref float target, float value)
        {
            target = value;
            _store.Save();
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
            Vector2Int size = BootVolumeController.Resolutions[settings.resolutionIndex];

            resolutionRow.Label.text = Line("opt_resolution", $"{size.x}x{size.y}");
            screenRow.Label.text = Line("opt_screen", _localizer.Get(ScreenKey(settings.screenMode)));
            shakeRow.Label.text = Line("access_shake", OnOff(settings.screenShakeEnabled));
            bulgeRow.Label.text = Line("access_bulge", OnOff(settings.bulgeEnabled));

            musicLabel.text = _localizer.Get("vol_music");
            sfxLabel.text = _localizer.Get("vol_sfx");
            uiLabel.text = _localizer.Get("vol_ui");
            musicSlider.SetValueWithoutNotify(settings.musicVolume);
            sfxSlider.SetValueWithoutNotify(settings.sfxVolume);
            uiSlider.SetValueWithoutNotify(settings.uiVolume);

            languageRow.Label.text = Line("opt_language", LanguageLabels[(int)_localizer.Current]);

            raycastRow.Label.text = Line("access_raycast", OnOff(settings.raycastEnabled));
            colorRow.Label.text = Line("access_color", _localizer.Get(ColorKey(settings.colorMode)));
            invincibleRow.Label.text = Line("opt_invincible", OnOff(settings.invincible));
            hintsRow.Label.text = Line("opt_hints", OnOff(settings.hintsEnabled));
        }

        private string Line(string key, string value) => $"{_localizer.Get(key)}: {value}";

        private string OnOff(bool on) => _localizer.Get(on ? "on" : "off");

        private static string ScreenKey(int mode) => mode switch
        {
            1 => "screen_fullscreen",
            2 => "screen_windowed",
            _ => "screen_borderless"
        };

        private static string ColorKey(ColorVisionMode mode) => mode switch
        {
            ColorVisionMode.Deuteranopia => "color_deut",
            ColorVisionMode.Protanopia => "color_prot",
            ColorVisionMode.Tritanopia => "color_trit",
            _ => "color_std"
        };
    }
}
