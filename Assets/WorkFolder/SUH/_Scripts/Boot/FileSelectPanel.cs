using System.Threading;
using Cysharp.Threading.Tasks;
using DevLib.ServiceLocator;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Boot.Interface;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class FileSelectPanel : MonoBehaviour
    {
        private enum Mode
        {
            Normal,
            Copy,
            Delete
        }

        private const int MaxNameLength = 12;

        private static readonly Color PickBorder = new(0f, 0.6f, 1f, 1f);
        private static readonly Color PickFill = new(0f, 0.02f, 0.11f, 1f);
        private static readonly Color CopyBorder = new(0.1f, 1f, 0.15f, 1f);
        private static readonly Color CopyFill = new(0f, 0.09f, 0f, 1f);
        private static readonly Color DeleteBorder = new(1f, 0.05f, 0.1f, 1f);
        private static readonly Color DeleteFill = new(0.12f, 0f, 0.02f, 1f);

        [SerializeField] private SlotCard[] cards;
        [SerializeField] private Button copyButton;
        [SerializeField] private Button deleteButton;
        [SerializeField] private Button backButton;
        [SerializeField] private BackHint footer;
        [SerializeField] private GameObject modal;
        [SerializeField] private GameObject nameBox;
        [SerializeField] private GameObject deleteBox;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text namePlaceholder;
        [SerializeField] private Button nameConfirm;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private PanelFader _panel;
        private ILocalizer _localizer;
        private ISaveSlotStore _slots;
        private ISettingsStore _settings;
        private UniTaskCompletionSource<int> _result;
        private Mode _mode;
        private int _source = -1;
        private int _pending = -1;
        private string _typed = "";

        public PanelFader Fader => _panel;

        private void Awake()
        {
            _panel = GetComponent<PanelFader>();
            _localizer = ServiceLocator.Get<ILocalizer>();
            _slots = ServiceLocator.Get<ISaveSlotStore>();
            _settings = ServiceLocator.Get<ISettingsStore>();

            for (int i = 0; i < cards.Length; i++)
            {
                int index = i;
                cards[i].Button.onClick.AddListener(() => ClickCard(index));
            }

            copyButton.onClick.AddListener(() => ToggleMode(Mode.Copy));
            deleteButton.onClick.AddListener(() => ToggleMode(Mode.Delete));
            backButton.onClick.AddListener(() => _result.TrySetResult(-1));
            nameConfirm.onClick.AddListener(ConfirmName);
            yesButton.onClick.AddListener(ConfirmDelete);
            noButton.onClick.AddListener(CloseModal);
        }

        private void OnDestroy() => Keyboard.current.onTextInput -= HandleChar;

        public void Begin()
        {
            modal.SetActive(false);
            _pending = -1;
            footer.Hide();
            SetMode(Mode.Normal);
            Refresh();
        }

        public async UniTask<int> Wait(CancellationToken token)
        {
            _result = new();
            footer.Play(token).Forget();

            using (new BootNavWake(cards[0].Button))
            using (new BootCancelAction(HandleCancel))
                return await _result.Task.AttachExternalCancellation(token);
        }

        private void Refresh()
        {
            for (int i = 0; i < cards.Length; i++)
                cards[i].Show(_slots.GetSlot(i), _localizer.Get("slot_new"));
        }

        private void ToggleMode(Mode mode) => SetMode(_mode == mode ? Mode.Normal : mode);

        private void SetMode(Mode mode)
        {
            _mode = mode;
            _source = -1;

            Color border = mode switch
            {
                Mode.Copy => CopyBorder,
                Mode.Delete => DeleteBorder,
                _ => PickBorder
            };
            Color fill = mode switch
            {
                Mode.Copy => CopyFill,
                Mode.Delete => DeleteFill,
                _ => PickFill
            };

            foreach (SlotCard card in cards)
                card.SetStyle(border, fill);
        }

        private void ClickCard(int index)
        {
            bool occupied = _slots.GetSlot(index).occupied;

            switch (_mode)
            {
                case Mode.Normal:
                    if (occupied)
                        SelectSlot(index);
                    else
                        OpenName(index);
                    break;

                case Mode.Delete:
                    if (occupied)
                        OpenDelete(index);
                    break;

                case Mode.Copy:
                    ClickCopy(index, occupied);
                    break;
            }
        }

        private void ClickCopy(int index, bool occupied)
        {
            if (_source < 0)
            {
                if (!occupied)
                    return;

                _source = index;
                cards[index].SetPicked(true);
                return;
            }

            if (index == _source)
            {
                cards[index].SetPicked(false);
                _source = -1;
                return;
            }

            if (occupied)
                return;

            _slots.CopySlot(_source, index);
            SetMode(Mode.Normal);
            Refresh();
        }

        private void SelectSlot(int index)
        {
            _settings.Settings.activeSlot = index;
            _settings.Save();
            _result.TrySetResult(index);
        }

        private void OpenName(int index)
        {
            _pending = index;
            _typed = "";
            RefreshName();
            modal.SetActive(true);
            nameBox.SetActive(true);
            deleteBox.SetActive(false);
            Keyboard.current.onTextInput += HandleChar;
        }

        private void OpenDelete(int index)
        {
            _pending = index;
            modal.SetActive(true);
            nameBox.SetActive(false);
            deleteBox.SetActive(true);
            yesButton.Select();
        }

        private void CloseModal()
        {
            if (nameBox.activeSelf)
                Keyboard.current.onTextInput -= HandleChar;

            modal.SetActive(false);
            _pending = -1;
        }

        private void ConfirmName()
        {
            if (_typed.Length == 0)
                return;

            int index = _pending;
            _slots.CreateSlot(index, _typed);
            CloseModal();
            Refresh();
            SelectSlot(index);
        }

        private void ConfirmDelete()
        {
            _slots.DeleteSlot(_pending);
            CloseModal();
            SetMode(Mode.Normal);
            Refresh();
        }

        private void HandleChar(char letter)
        {
            if (letter == '\b')
            {
                if (_typed.Length > 0)
                    _typed = _typed.Substring(0, _typed.Length - 1);
            }
            else if (letter == '\n' || letter == '\r')
            {
                ConfirmName();
                return;
            }
            else if (!char.IsControl(letter) && _typed.Length < MaxNameLength)
            {
                _typed += letter;
            }

            RefreshName();
        }

        private void RefreshName()
        {
            nameText.text = _typed;
            namePlaceholder.gameObject.SetActive(_typed.Length == 0);
        }

        private void HandleCancel()
        {
            if (modal.activeSelf)
            {
                CloseModal();
                return;
            }

            if (_mode != Mode.Normal)
            {
                SetMode(Mode.Normal);
                return;
            }

            _result.TrySetResult(-1);
        }
    }
}
