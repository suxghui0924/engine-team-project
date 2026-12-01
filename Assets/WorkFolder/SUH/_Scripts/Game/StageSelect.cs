using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class StageSelect : MonoBehaviour
    {
        private const float HitRange = 40f;

        private static readonly Color Locked = new(.3f, .3f, .33f, 1f);
        private static readonly Color Open = Color.white;
        private static readonly Color Boss = new(1f, .82f, .25f, 1f);
        private static readonly Color Hover = new(.12f, .6f, .95f, 1f);

        [SerializeField] private CanvasGroup group;
        [SerializeField] private Canvas canvas;
        [SerializeField] private Image[] frames;
        [SerializeField] private TMP_Text counter;

        private InputAction _point;
        private InputAction _click;

        public int Count => frames.Length;

        private void Awake()
        {
            _point = new InputAction(binding: "<Mouse>/position");
            _click = new InputAction(binding: "<Mouse>/leftButton");
            _point.Enable();
            _click.Enable();
        }

        private void OnDestroy()
        {
            _point.Dispose();
            _click.Dispose();
        }

        public async UniTask<int> Pick(int unlocked, int focus, int gems)
        {
            counter.text = $"{gems}/30";
            group.alpha = 1f;
            await UniTask.Yield(destroyCancellationToken);

            int chosen = -1;
            while (chosen < 0)
            {
                int hover = HitIndex();
                int lit = hover >= 0 && hover <= unlocked ? hover : focus;
                Paint(unlocked, lit);

                if (hover >= 0 && hover <= unlocked && _click.WasPressedThisFrame())
                    chosen = hover;

                await UniTask.Yield(destroyCancellationToken);
            }

            group.alpha = 0f;
            return chosen;
        }

        private int HitIndex()
        {
            Vector2 pointer = _point.ReadValue<Vector2>() / canvas.scaleFactor;
            int best = -1;
            float nearest = HitRange;

            for (int i = 0; i < frames.Length; i++)
            {
                float dist = Vector2.Distance(frames[i].rectTransform.anchoredPosition, pointer);
                if (dist >= nearest)
                    continue;

                best = i;
                nearest = dist;
            }

            return best;
        }

        private void Paint(int unlocked, int lit)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                bool boss = i == 5 || i == 13 || i == 21 || i == 29;
                Color tone = i > unlocked ? Locked : boss ? Boss : Open;
                frames[i].color = i == lit ? Hover : tone;
            }
        }
    }
}
