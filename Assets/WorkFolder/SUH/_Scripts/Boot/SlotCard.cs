using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Boot
{
    public sealed class SlotCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private static readonly Color NormalBorder = new(0.78f, 0.78f, 0.8f, 1f);
        private static readonly Color NormalFill = new(0.07f, 0.055f, 0.085f, 1f);

        [SerializeField] private Button button;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private GameObject filledGroup;
        [SerializeField] private GameObject emptyGroup;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text percentText;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text dateText;
        [SerializeField] private TMP_Text newText;

        private Color _hotBorder;
        private Color _hotFill;
        private bool _hover;
        private bool _picked;

        public Button Button => button;

        public void Show(SaveSlotData slot, string newLabel)
        {
            filledGroup.SetActive(slot.occupied);
            emptyGroup.SetActive(!slot.occupied);
            newText.text = newLabel;
            nameText.text = slot.playerName;
            percentText.text = $"{slot.progressPercent}%";
            string played = TimeSpan.FromSeconds(slot.playSeconds).ToString(@"hh\:mm\:ss");
            timeText.text = $"({played})";
            dateText.text = slot.savedAt.Length >= 10 ? slot.savedAt.Substring(0, 10) : slot.savedAt;
        }

        public void SetStyle(Color hotBorder, Color hotFill)
        {
            _hotBorder = hotBorder;
            _hotFill = hotFill;
            _picked = false;
            Apply();
        }

        public void SetPicked(bool picked)
        {
            _picked = picked;
            Apply();
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHover(true);

        public void OnPointerExit(PointerEventData eventData) => SetHover(false);

        public void OnSelect(BaseEventData eventData) => SetHover(true);

        public void OnDeselect(BaseEventData eventData) => SetHover(false);

        private void SetHover(bool hover)
        {
            _hover = hover;
            Apply();
        }

        private void Apply()
        {
            bool hot = _hover || _picked;
            border.color = hot ? _hotBorder : NormalBorder;
            fill.color = hot ? _hotFill : NormalFill;
        }
    }
}
