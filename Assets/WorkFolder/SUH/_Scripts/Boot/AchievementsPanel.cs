using System;
using System.Collections.Generic;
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
    public sealed class AchievementsPanel : MonoBehaviour
    {
        [Serializable]
        private struct AchievementRow
        {
            public Button bar;
            public TMP_Text titleText;
            public TMP_Text descText;
            public Image badge;
        }

        private static readonly Color LockedBadge = new(0.55f, 0.55f, 0.58f, 1f);

        [SerializeField] private AchievementRow[] rows;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private BackHint hint;
        [SerializeField] private Button backButton;

        private PanelFader _panel;
        private ILocalizer _localizer;
        private ISaveSlotStore _slots;
        private UniTaskCompletionSource _done;

        public PanelFader Fader => _panel;

        private void Awake()
        {
            _panel = GetComponent<PanelFader>();
            _localizer = ServiceLocator.Get<ILocalizer>();
            _slots = ServiceLocator.Get<ISaveSlotStore>();
            backButton.onClick.AddListener(() => _done.TrySetResult());
        }

        public void Begin()
        {
            IReadOnlyList<AchievementRecord> records = _slots.Achievements;
            int unlocked = 0;

            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].bar.gameObject.SetActive(i < records.Count);
                if (i >= records.Count)
                    continue;

                AchievementRecord record = records[i];
                unlocked += record.unlocked ? 1 : 0;
                rows[i].titleText.text = _localizer.Get(record.titleKey);
                rows[i].descText.text = _localizer.Get(record.descKey);
                rows[i].badge.color = record.unlocked ? Color.white : LockedBadge;
            }

            countText.text = $"{unlocked}/{records.Count}";
            hint.Hide();
        }

        public async UniTask Wait(CancellationToken token)
        {
            _done = new();
            hint.Play(token).Forget();

            using (new BootNavWake(rows[0].bar))
            using (new BootCancelAction(() => _done.TrySetResult()))
                await _done.Task.AttachExternalCancellation(token);
        }
    }
}
