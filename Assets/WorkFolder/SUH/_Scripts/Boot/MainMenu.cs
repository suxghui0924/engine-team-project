using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class MainMenu : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private Button selectFileButton;
        [SerializeField] private Button achievementsButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private RectTransform cursorArrow;
        [SerializeField] private float cursorOffsetX = -190f;
        [SerializeField] private Color continueColor = new(0.79f, 0.82f, 0.85f, 1f);
        [SerializeField] private Color itemColor = Color.white;
        [SerializeField] private RectTransform logo;
        [SerializeField] private float logoStartY = 56f;
        [SerializeField] private float logoTime = 0.6f;
        [SerializeField] private float itemDelay = 0.1f;
        [SerializeField] private float itemFade = 0.3f;
        [SerializeField] private float itemSlide = 60f;

        private Button[] _buttons;
        private CanvasGroup[] _groups;
        private Vector2[] _itemEnd;
        private Vector2 _logoEnd;
        private InputAction _wake;
        private PanelFader _panel;
        private UniTaskCompletionSource<MenuChoice> _choice;
        private bool _active;

        public PanelFader Fader => _panel;

        private void Awake()
        {
            _panel = GetComponent<PanelFader>();
            _buttons = new[]
            {
                continueButton,
                selectFileButton,
                achievementsButton,
                optionsButton,
                creditsButton,
                quitButton
            };

            _groups = new CanvasGroup[_buttons.Length];
            _itemEnd = new Vector2[_buttons.Length];
            for (int i = 0; i < _buttons.Length; i++)
            {
                _buttons[i].gameObject.SetActive(true);
                _groups[i] = _buttons[i].GetComponent<CanvasGroup>();
                ((TMP_Text)_buttons[i].targetGraphic).alignment = TextAlignmentOptions.Center;

                ColorBlock colors = _buttons[i].colors;
                colors.normalColor = i == 0 ? continueColor : itemColor;
                _buttons[i].colors = colors;
                _itemEnd[i] = ((RectTransform)_buttons[i].transform).anchoredPosition;
            }

            _logoEnd = logo.anchoredPosition;

            _wake = new InputAction("MenuWake", InputActionType.Button);
            _wake.AddBinding("<Keyboard>/upArrow");
            _wake.AddBinding("<Keyboard>/downArrow");
            _wake.AddBinding("<Gamepad>/dpad/up");
            _wake.AddBinding("<Gamepad>/dpad/down");
            _wake.performed += _ => SelectFirst();

            WireButton(continueButton, MenuChoice.Continue);
            WireButton(selectFileButton, MenuChoice.SelectFile);
            WireButton(achievementsButton, MenuChoice.Achievements);
            WireButton(optionsButton, MenuChoice.Options);
            WireButton(creditsButton, MenuChoice.Credits);
            WireButton(quitButton, MenuChoice.Quit);
        }

        private void OnEnable() => _wake.Enable();

        private void OnDisable() => _wake.Disable();

        private void OnDestroy() => _wake.Dispose();

        private void Update()
        {
            if (!_active)
                return;

            GameObject selected = EventSystem.current.currentSelectedGameObject;
            for (int i = 0; i < _buttons.Length; i++)
            {
                if (selected != _buttons[i].gameObject)
                    continue;

                RectTransform target = (RectTransform)_buttons[i].transform;
                Vector2 pos = cursorArrow.anchoredPosition;
                pos.x = cursorOffsetX;
                pos.y = Mathf.Lerp(pos.y, target.anchoredPosition.y, Time.unscaledDeltaTime * 18f);
                cursorArrow.anchoredPosition = pos;
                return;
            }
        }

        public async UniTask<MenuChoice> Choose(CancellationToken token, bool reveal)
        {
            _choice = new();
            if (reveal)
            {
                await Reveal(token);
            }
            else
            {
                SetItems(1f);
                logo.anchoredPosition = _logoEnd;
                _panel.CutIn();
                _panel.SetOpen(true);
            }

            _active = true;
            MenuChoice picked = await _choice.Task.AttachExternalCancellation(token);
            _active = false;
            _panel.SetOpen(false);
            return picked;
        }

        public void Dim(bool dim)
        {
            for (int i = 0; i < _groups.Length; i++)
                _groups[i].alpha = dim ? 0.5f : 1f;
        }

        private async UniTask Reveal(CancellationToken token)
        {
            Vector2 logoStart = new(_logoEnd.x, logoStartY);
            float total = logoTime + itemDelay * _buttons.Length + itemFade;

            SetItems(0f);
            logo.anchoredPosition = logoStart;
            _panel.CutIn();

            for (float time = 0f; time < total; time += Time.unscaledDeltaTime)
            {
                float logoRate = Mathf.Clamp01(time / logoTime);
                logo.anchoredPosition = Vector2.Lerp(logoStart, _logoEnd, 1f - (1f - logoRate) * (1f - logoRate));

                for (int i = 0; i < _buttons.Length; i++)
                {
                    float rate = Mathf.Clamp01((time - itemDelay * (i + 1)) / itemFade);
                    SetItem(i, rate);
                }

                await UniTask.Yield(token);
            }

            logo.anchoredPosition = _logoEnd;
            SetItems(1f);
            _panel.SetOpen(true);
        }

        private void SelectFirst()
        {
            if (_active && EventSystem.current.currentSelectedGameObject == null)
                continueButton.Select();
        }

        private void SetItems(float rate)
        {
            for (int i = 0; i < _buttons.Length; i++)
                SetItem(i, rate);
        }

        private void SetItem(int index, float rate)
        {
            _groups[index].alpha = rate;
            ((RectTransform)_buttons[index].transform).anchoredPosition = _itemEnd[index] + Vector2.up * (itemSlide * (1f - rate));
        }

        private void WireButton(Button button, MenuChoice value) =>
            button.onClick.AddListener(() => _choice.TrySetResult(value));
    }
}
