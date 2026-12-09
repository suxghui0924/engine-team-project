using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.ServiceLocator;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using WorkFolder.SUH._Scripts.Boot.Data;
using WorkFolder.SUH._Scripts.Boot.Interface;
using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Boot
{
    [DefaultExecutionOrder(-100)]
    public sealed class BootFlow : MonoBehaviour
    {
        private const float LaunchHold = .4f;

        [SerializeField] private Font primaryFont;
        [SerializeField] private Canvas canvas;
        [SerializeField] private TextTableSO textTable;
        [SerializeField] private BootVolumeController volumeController;
        [SerializeField] private AutoSaveNotice notice;
        [SerializeField] private LanguageSelect languageSelect;
        [SerializeField] private AccessibilityPanel accessibilityPanel;
        [SerializeField] private PanelFader backdrop;
        [SerializeField] private TitleScreen title;
        [SerializeField] private MainMenu menu;
        [SerializeField] private FileSelectPanel fileSelectPanel;
        [SerializeField] private AchievementsPanel achievementsPanel;
        [SerializeField] private OptionsPanel optionsPanel;
        [SerializeField] private CreditsPanel creditsPanel;
        [SerializeField] private TMP_Text versionText;
        [SerializeField] private string gameScene = "GameScene";

        private ISettingsStore _store;
        private ISaveSlotStore _slots;
        private BootFontFallback _fonts;

        private void Awake()
        {
            _fonts = new BootFontFallback(primaryFont, canvas);

            _store = new JsonSettingsStore();
            _slots = new SaveSlotStore();
            ServiceLocator.Register(_store);
            ServiceLocator.Register(_slots);
            ServiceLocator.Register<ILocalizer>(new Localizer(textTable, _store));

            volumeController.Apply(_store.Settings);
            versionText.text = $"v{Application.version}";
        }

        private void Start() => Run(destroyCancellationToken).Forget();

        private void OnDestroy() => _fonts.Dispose();

        private async UniTaskVoid Run(CancellationToken token)
        {
            await notice.Play(token);

            bool firstRun = !_store.Settings.setupDone;
            if (firstRun)
            {
                await languageSelect.Choose(token);
                await accessibilityPanel.Open(token);
                _store.Settings.setupDone = true;
                _store.Save();
            }

            await backdrop.Show(token);
            if (firstRun)
                await title.Linger(token);
            else
                await title.WaitAnyButton(token);

            await RunMenu(token);
        }

        private async UniTask RunMenu(CancellationToken token)
        {
            bool reveal = true;
            while (true)
            {
                MenuChoice choice = await menu.Choose(token, reveal);
                reveal = false;
                if (choice == MenuChoice.Continue && !_slots.GetSlot(_store.Settings.activeSlot).occupied)
                    choice = MenuChoice.SelectFile;

                switch (choice)
                {
                    case MenuChoice.Continue:
                        await LaunchSlot(_store.Settings.activeSlot, 0f, token, menu.Fader, backdrop);
                        return;

                    case MenuChoice.SelectFile:
                        fileSelectPanel.Begin();
                        await Enter(fileSelectPanel.Fader, token);
                        int chosenSlot = await fileSelectPanel.Wait(token);
                        if (chosenSlot >= 0)
                        {
                            await LaunchSlot(chosenSlot, LaunchHold, token, fileSelectPanel.Fader, menu.Fader, backdrop);
                            return;
                        }

                        await Exit(fileSelectPanel.Fader, token);
                        break;

                    case MenuChoice.Achievements:
                        achievementsPanel.Begin();
                        await Enter(achievementsPanel.Fader, token);
                        await achievementsPanel.Wait(token);
                        await Exit(achievementsPanel.Fader, token);
                        break;

                    case MenuChoice.Options:
                        optionsPanel.Begin();
                        await Enter(optionsPanel.Fader, token);
                        await optionsPanel.Wait(token);
                        await Exit(optionsPanel.Fader, token);
                        break;

                    case MenuChoice.Credits:
                        creditsPanel.Begin();
                        await Enter(creditsPanel.Fader, token);
                        await creditsPanel.Wait(token);
                        await Exit(creditsPanel.Fader, token);
                        break;

                    case MenuChoice.Quit:
                        Application.Quit();
                        return;
                }
            }
        }

        private async UniTask Enter(PanelFader page, CancellationToken token)
        {
            menu.Dim(true);
            await PageSlide.Enter((RectTransform)menu.transform, page, token);
        }

        private async UniTask Exit(PanelFader page, CancellationToken token)
        {
            await PageSlide.Exit((RectTransform)menu.transform, page, token);
            menu.Dim(false);
        }

        private async UniTask LaunchSlot(int slotIndex, float hold, CancellationToken token, params PanelFader[] fades)
        {
            _slots.CreateOrTouchSlot(slotIndex, gameScene);
            await UniTask.Delay(TimeSpan.FromSeconds(hold), cancellationToken: token);

            UniTask[] hides = new UniTask[fades.Length];
            for (int i = 0; i < fades.Length; i++)
                hides[i] = fades[i].Hide(token);

            await UniTask.WhenAll(hides);
            SceneManager.LoadScene(gameScene);
        }
    }
}
