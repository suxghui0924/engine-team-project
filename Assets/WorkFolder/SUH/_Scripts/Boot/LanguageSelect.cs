using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.ServiceLocator;
using UnityEngine;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Boot.Interface;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class LanguageSelect : MonoBehaviour
    {
        [SerializeField] private Button[] languageButtons;
        [SerializeField] private Button continueButton;

        private PanelFader _panel;
        private ILocalizer _localizer;
        private UniTaskCompletionSource _confirm;

        private void Awake()
        {
            _panel = GetComponent<PanelFader>();
            _localizer = ServiceLocator.Get<ILocalizer>();

            for (int i = 0; i < languageButtons.Length; i++)
            {
                Language language = (Language)i;
                languageButtons[i].onClick.AddListener(() => _localizer.SetLanguage(language));
            }

            continueButton.onClick.AddListener(() => _confirm.TrySetResult());
        }

        public async UniTask Choose(CancellationToken token, bool allowCancel = false)
        {
            _confirm = new();
            await _panel.Show(token);
            languageButtons[(int)_localizer.Current].Select();

            if (allowCancel)
            {
                using (new BootCancelAction(() => _confirm.TrySetResult()))
                    await _confirm.Task.AttachExternalCancellation(token);
            }
            else
            {
                await _confirm.Task.AttachExternalCancellation(token);
            }

            await _panel.Hide(token);
        }
    }
}
