using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using DevLib.ServiceLocator;
using UnityEngine;
using UnityEngine.InputSystem;
using WorkFolder.SUH._Scripts.Boot;
using WorkFolder.SUH._Scripts.Boot.Interface;
using WorkFolder.SUH._Scripts.Boot.Save;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class GameFlow : MonoBehaviour
    {
        private const int DiamondHits = 6;
        private const float PickRange = .45f;
        private const float RingCount = 22f;
        private const float ChargeTime = 1f;
        private const float HintY = -1.85f;
        private const float RailReach = 11f;
        private const float SaveTime = 1.4f;

        private static readonly Dictionary<string, string> SecretJump = new()
        {
            { "1-4", "1-6" },
            { "2-2", "2-4" },
            { "2-4", "2-6" },
            { "2-5", "2-7" },
            { "3-2", "3-4" },
            { "3-4", "3-6" }
        };

        private static readonly Color BluePaddle = new(.09f, .37f, .67f, 1f);

        [SerializeField] private Font primaryFont;
        [SerializeField] private Canvas canvas;
        [SerializeField] private BootVolumeController volumeController;
        [SerializeField] private PlayerBall ball;
        [SerializeField] private SpriteRenderer cover;
        [SerializeField] private SpriteRenderer blueCover;
        [SerializeField] private SpriteRenderer rightPaddle;
        [SerializeField] private Transform diamond;
        [SerializeField] private IrisMask iris;
        [SerializeField] private BurstFx burst;
        [SerializeField] private SpriteRenderer ringPaddle;
        [SerializeField] private SpriteRenderer mouseHint;
        [SerializeField] private SpriteRenderer orb;
        [SerializeField] private GameObject mouseRing;
        [SerializeField] private CanvasGroup titleGroup;
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private CanvasGroup labelGroup;
        [SerializeField] private LevelRunner level;
        [SerializeField] private GameObject[] pong;
        [SerializeField] private GameObject[] paddles;
        [SerializeField] private StageSelect select;
        [SerializeField] private AutoSaveNotice notice;
        [SerializeField] private RailFx rail;
        [SerializeField] private SpriteRenderer railBall;
        [SerializeField] private int debugLevel = -1;
        [SerializeField] private float blackTime = 1f;
        [SerializeField] private float fadeTime = .8f;

        private BootFontFallback _fonts;
        private ISettingsStore _settings;
        private ISaveSlotStore _saves;
        private float _clock;
        private int _hits;
        private bool _reached;
        private bool _secret;
        private int _unlocked;
        private int _gems;
        private TMP_Text _label;
        private InputAction _prev;
        private InputAction _next;
        private InputAction _click;
        private int _jump;
        private bool _busy;
        private bool _charging;
        private bool _fast;

        private void Awake()
        {
            _settings = ServiceLocator.Get<ISettingsStore>() ?? new JsonSettingsStore();
            _saves = ServiceLocator.Get<ISaveSlotStore>() ?? new SaveSlotStore();
            _clock = Time.unscaledTime;
            volumeController.Apply(_settings.Settings);
            _fonts = new BootFontFallback(primaryFont, canvas);
            _label = labelGroup.GetComponentInChildren<TMP_Text>();
            _prev = new InputAction(binding: "<Keyboard>/leftBracket");
            _next = new InputAction(binding: "<Keyboard>/rightBracket");
            _click = new InputAction(binding: "<Mouse>/leftButton");
            _click.AddBinding("<Mouse>/rightButton");
            _click.AddBinding("<Keyboard>/space");
            _prev.performed += _ => Jump(-1);
            _next.performed += _ => Jump(1);
            _click.performed += _ => _fast = _charging;
            _prev.Enable();
            _next.Enable();
            _click.Enable();
            level.Reached += Reach;
            level.BodyBroken += burst.PlayBody;
        }

        private void Start() => Run().Forget();

        private void OnDestroy()
        {
            level.Reached -= Reach;
            level.BodyBroken -= burst.PlayBody;
            _prev.Dispose();
            _next.Dispose();
            _click.Dispose();
            _fonts.Dispose();
        }

        private async UniTaskVoid Run()
        {
            if (debugLevel >= 0)
            {
                ball.Colorize();
                ball.CanAim = true;
                await Wait(.3f);
                await EnterLevel(debugLevel);
                await RunLevels();
                return;
            }

            SaveSlotData slot = _saves.GetSlot(_settings.Settings.activeSlot);
            if (slot.stage > 0)
            {
                _unlocked = slot.unlocked;
                _gems = slot.gems;
                ball.Colorize();
                ball.CanAim = true;
                foreach (GameObject part in pong)
                    part.SetActive(false);

                await Wait(blackTime);
                await EnterByRail(slot.stage - 1);
                await RunLevels();
                return;
            }

            await Wait(blackTime);
            await FadeSprite(cover, 1f, 0f, fadeTime);

            ball.PaddleHit += () => _hits++;
            ball.Restart();

            await UniTask.WaitUntil(() => _hits >= DiamondHits, cancellationToken: destroyCancellationToken);
            await Wait(1.5f);
            await PlayDiamond();
            await PlayCharge();
            await PlayBurst();
            await PlayCard();
            await PlayLevel();
            await RunLevels();
        }

        private async UniTask PlayDiamond()
        {
            diamond.gameObject.SetActive(true);
            await UniTask.WaitUntil(() => Vector2.Distance(ball.transform.position, diamond.position) < PickRange,
                cancellationToken: destroyCancellationToken);
            diamond.gameObject.SetActive(false);
        }

        private async UniTask PlayCharge()
        {
            _charging = true;
            _fast = false;
            ball.Freeze();
            Vector3 start = ball.transform.position;
            for (float time = 0f; time < .4f && !_fast; time += Time.deltaTime)
            {
                ball.transform.position = Vector3.Lerp(start, Vector3.zero, time / .4f);
                await UniTask.Yield(destroyCancellationToken);
            }

            ball.transform.position = Vector3.zero;
            await Wait(1f);

            iris.transform.position = ball.transform.position;
            iris.gameObject.SetActive(true);
            await Tween(1.6f, rate => iris.SetSize(Mathf.Lerp(24f, 1.9f, Smooth(rate))));
            ball.ShowCharge(true);
            await Wait(1.3f);

            await Tween(1.5f, rate =>
            {
                float eased = Smooth(rate);
                iris.SetSize(Mathf.Lerp(1.9f, 5.1f, eased));
                ball.SetZoom(Mathf.Lerp(1f, 3.5f, eased));
            });

            await Wait(2.5f);
            ball.Sway = 10f;
            ball.Pulse = .04f;
            await Wait(3.7f);

            List<GameObject> ring = new();
            for (int i = 0; i < RingCount; i++)
            {
                GameObject piece = SpawnRing(i);
                ring.Add(piece);
                Pop(piece.transform).Forget();
                await Wait(.08f);
            }

            await Wait(4f);
            foreach (GameObject piece in ring)
                Destroy(piece);

            ball.Sway = 0f;
            ball.Pulse = 0f;
            await Wait(.8f);

            _charging = false;
            _fast = false;
            await PlayHint();
        }

        private async UniTask PlayHint()
        {
            Vector3 hintPos = new(0f, HintY, 0f);
            mouseHint.transform.position = hintPos;
            orb.transform.position = hintPos + Vector3.down * .9f;
            await UniTask.WhenAll(FadeSprite(mouseHint, 0f, 1f, .3f), FadeSprite(orb, 0f, 1f, .3f));

            float held = 0f;
            while (true)
            {
                await UniTask.Yield(destroyCancellationToken);

                bool pressed = ball.ChargeHeld;
                mouseRing.SetActive(pressed);

                if (pressed)
                    held += Time.deltaTime;
                else if (held >= ChargeTime)
                    break;
                else
                    held = 0f;

                float rate = Mathf.Clamp01(held / ChargeTime);
                orb.transform.position = Vector3.Lerp(hintPos + Vector3.down * .9f, ball.transform.position, rate * rate);
                orb.transform.localScale = Vector3.one * Mathf.Lerp(.7f, .15f, rate);
                ball.SetBlue(rate);
            }

            mouseRing.SetActive(false);
            orb.gameObject.SetActive(false);
            ball.CanAim = true;
            await FadeSprite(mouseHint, 1f, 0f, .3f);
        }

        private async UniTask PlayBurst()
        {
            ball.ShowCharge(false);
            burst.Play(Vector2.zero);
            await Wait(.25f);

            await FadeSprite(blueCover, 0f, 1f, .5f);
            ball.SetVisible(false);
            iris.gameObject.SetActive(false);
        }

        private async UniTask PlayCard()
        {
            await Wait(1.7f);
            await FadeGroup(toastGroup, 0f, 1f, .4f);
            await Wait(.3f);
            await FadeGroup(titleGroup, 0f, 1f, .5f);
            await Wait(4f);

            await UniTask.WhenAll(FadeGroup(titleGroup, 1f, 0f, .6f), FadeGroup(toastGroup, 1f, 0f, .6f));
            await FadeSprite(cover, 0f, 1f, .8f);

            blueCover.color = new(blueCover.color.r, blueCover.color.g, blueCover.color.b, 0f);
            rightPaddle.color = BluePaddle;
            ball.Restart();
            ball.Freeze();
        }

        private async UniTask PlayLevel()
        {
            labelGroup.alpha = 1f;
            await Wait(1f);
            ball.Colorize();
            await Autosave(0);
            await EnterLevel(0);
        }

        private async UniTask EnterLevel(int index)
        {
            foreach (GameObject part in pong)
                part.SetActive(false);

            level.Load(index);
            _label.text = level.Id.ToUpper();
            labelGroup.alpha = 1f;
            ball.Restart();
            await UniTask.WhenAll(FadeSprite(cover, 1f, 0f, 1.2f), FadeGroup(labelGroup, 1f, 0f, 1.2f));
        }

        private async UniTask RunLevels()
        {
            while (true)
            {
                _reached = false;
                _busy = false;
                _jump = 0;
                await UniTask.WaitUntil(() => _reached, cancellationToken: destroyCancellationToken);
                _busy = true;

                if (_jump != 0)
                {
                    int jump = Mathf.Clamp(level.Index + _jump, 0, level.Count - 1);
                    await LeaveLevel();
                    _unlocked = Mathf.Max(_unlocked, jump);
                    await EnterByRail(jump);
                    continue;
                }

                int next = _secret && SecretJump.TryGetValue(level.Id, out string target)
                    ? level.IndexOf(target)
                    : level.Index + 1;

                _gems += level.Gems;
                await LeaveLevel();

                if (next >= level.Count)
                    return;

                if (next < select.Count)
                {
                    _unlocked = Mathf.Max(_unlocked, next);
                    next = await select.Pick(_unlocked, next, _gems);
                }

                _unlocked = Mathf.Max(_unlocked, next);
                await Autosave(next);
                await EnterByRail(next);
            }
        }

        private async UniTask Autosave(int next)
        {
            int slot = _settings.Settings.activeSlot;
            float played = _saves.GetSlot(slot).playSeconds + Time.unscaledTime - _clock;
            _clock = Time.unscaledTime;
            int percent = Mathf.RoundToInt(100f * _unlocked / Mathf.Max(level.Count - 1, 1));
            _saves.SaveProgress(slot, next + 1, _unlocked, _gems, played, percent);
            await notice.Play(SaveTime, destroyCancellationToken);
        }

        private async UniTask LeaveLevel()
        {
            ball.Freeze();
            Vector2 from = ball.transform.position;
            Vector2 tip = level.ChainEnd;
            await Tween(.3f, rate => ball.transform.position = Vector2.Lerp(from, tip, Smooth(rate)));
            Vector2 to = level.ExitPos;
            await Tween(Mathf.Clamp(Vector2.Distance(tip, to) / 40f, .6f, 3f), rate => ball.transform.position = Vector2.Lerp(tip, to, rate));
            await FadeSprite(cover, 0f, 1f, .4f);
            ball.SetVisible(false);
        }

        private async UniTask EnterByRail(int index)
        {
            foreach (GameObject part in paddles)
                part.SetActive(false);

            level.Load(index);
            _label.text = level.Id.ToUpper();
            labelGroup.alpha = 1f;
            ball.Restart();
            ball.Freeze();

            Vector2 center = level.Focus;
            Vector2 heading = -level.SpawnDir;
            Vector2 start = center - heading * RailReach;
            Vector2 end = center + heading * RailReach;
            rail.Show(start, end);
            railBall.gameObject.SetActive(true);
            await Tween(1.5f, rate => railBall.transform.position = Vector2.Lerp(start, end, Smooth(rate)));
            railBall.gameObject.SetActive(false);

            Vector2 spawn = ball.transform.position;
            Vector2 enter = level.LeadEnd;
            rail.Show(enter, spawn);
            ball.transform.position = enter;
            await UniTask.WhenAll(
                FadeSprite(cover, 1f, 0f, .5f),
                FadeGroup(labelGroup, 1f, 0f, .5f),
                Tween(Mathf.Clamp(Vector2.Distance(enter, spawn) * .03f, .9f, 2f), rate => ball.transform.position = Vector2.Lerp(enter, spawn, Smooth(rate))));

            rail.Hide();
            ball.Restart();
        }

        private void Jump(int step)
        {
            int to = level.Index + step;
            if (!Debug.isDebugBuild || _busy || !level.Active || to < 0 || to >= level.Count)
                return;

            _jump = step;
            _reached = true;
        }

        private void Reach(bool secret)
        {
            _secret = secret;
            _reached = true;
        }

        private GameObject SpawnRing(int index)
        {
            float angle = (index / RingCount + UnityEngine.Random.Range(-.015f, .015f)) * Mathf.PI * 2f;
            float radius = UnityEngine.Random.Range(4f, 4.7f);

            SpriteRenderer piece = Instantiate(ringPaddle);
            piece.transform.position = new(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            piece.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-8f, 8f));
            piece.gameObject.SetActive(true);
            return piece.gameObject;
        }

        private async UniTaskVoid Pop(Transform piece)
        {
            Vector3 full = piece.localScale;
            await Tween(.18f, rate => piece.localScale = full * Smooth(rate));
        }

        private static float Smooth(float rate) => rate * rate * (3f - 2f * rate);

        private async UniTask Wait(float seconds)
        {
            for (float time = 0f; time < seconds && !_fast; time += Time.deltaTime)
                await UniTask.Yield(destroyCancellationToken);
        }

        private async UniTask Tween(float seconds, Action<float> apply)
        {
            for (float time = 0f; time < seconds && !_fast; time += Time.deltaTime)
            {
                apply(time / seconds);
                await UniTask.Yield(destroyCancellationToken);
            }

            apply(1f);
        }

        private UniTask FadeSprite(SpriteRenderer sprite, float from, float to, float seconds) =>
            Tween(seconds, rate =>
            {
                Color tint = sprite.color;
                tint.a = Mathf.Lerp(from, to, rate);
                sprite.color = tint;
            });

        private UniTask FadeGroup(CanvasGroup group, float from, float to, float seconds) =>
            Tween(seconds, rate => group.alpha = Mathf.Lerp(from, to, rate));
    }
}
