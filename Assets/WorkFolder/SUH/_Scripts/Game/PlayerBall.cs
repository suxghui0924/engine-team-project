using UnityEngine;
using UnityEngine.InputSystem;

namespace WorkFolder.SUH._Scripts.Game
{
    public sealed class PlayerBall : MonoBehaviour
    {
        private enum Phase
        {
            Frozen,
            Wait,
            Move,
            Aim,
            Dash
        }

        private const float WallY = 4.25f;
        private const float WallHalf = .2f;
        private const float BallHalf = .225f;
        private const float PaddleHalfW = .125f;
        private const float PaddleHalfH = .6f;
        private const float PaddleReach = .6f;
        private const float SideX = 9.5f;
        private const float AimRange = 4.5f;
        private const float AssistRadius = 1.1f;
        private const float AssistKeep = 1.6f;
        private const float AssistAngle = 12f;
        private const float DashMul = 3f;
        private const float DashMax = .7f;
        private const float LineExtra = 3f;
        private const float FlashTime = .25f;

        private static readonly Vector2 StartHeading = Vector2.one.normalized;
        private static readonly Color FlashColor = new(.55f, .15f, 1f, 1f);
        private static readonly Color BlueColor = new(.09f, .58f, .93f, 1f);

        [SerializeField] private Transform body;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Sprite colorSprite;
        [SerializeField] private Transform leftPaddle;
        [SerializeField] private Transform rightPaddle;
        [SerializeField] private Transform[] targets;
        [SerializeField] private Camera view;
        [SerializeField] private AimGuide guide;
        [SerializeField] private LevelRunner level;
        [SerializeField] private BallTrail trail;
        [SerializeField] private BallTrail chargeFx;
        [SerializeField] private float bodyScale = .06f;
        [SerializeField] private float speed = 3.3f;
        [SerializeField] private float aimSpeed = 1.9f;

        private InputAction _flip;
        private InputAction _charge;
        private InputAction _pointer;
        private Vector2 _heading;
        private Vector2 _dashDir;
        private Phase _phase;
        private Transform _lock;
        private float _timer;
        private float _dashTime;
        private float _flash;
        private float _blue;

        public event System.Action PaddleHit;

        public Vector2 Heading => _heading;

        public bool Active => _phase >= Phase.Move;

        public bool ChargeHeld => _charge.IsPressed();

        public float Zoom { get; private set; } = 1f;

        public float Sway { get; set; }

        public float Pulse { get; set; }

        private void Awake()
        {
            _flip = new InputAction(binding: "<Mouse>/leftButton");
            _charge = new InputAction(binding: "<Mouse>/rightButton");
            _pointer = new InputAction(binding: "<Mouse>/position");
            _heading = StartHeading;
        }

        private void OnEnable()
        {
            _flip.Enable();
            _charge.Enable();
            _pointer.Enable();
        }

        private void OnDisable()
        {
            _flip.Disable();
            _charge.Disable();
            _pointer.Disable();
        }

        private void OnDestroy()
        {
            _flip.Dispose();
            _charge.Dispose();
            _pointer.Dispose();
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            UpdateColor(delta);
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.2f) * Sway);
            body.localScale = Vector3.one * (bodyScale * Zoom * (1f + Mathf.Sin(Time.time * 3f) * Pulse));

            switch (_phase)
            {
                case Phase.Wait:
                    if (_flip.WasPressedThisFrame())
                        Begin();
                    break;

                case Phase.Move:
                    Flip();
                    guide.Idle(transform.position, AimRange, true);
                    if (_charge.WasPressedThisFrame())
                        BeginAim();
                    Step(speed, delta);
                    break;

                case Phase.Aim:
                    Flip();
                    UpdateAim();
                    Step(aimSpeed, delta);
                    break;

                case Phase.Dash:
                    Flip();
                    UpdateDash(delta);
                    break;
            }
        }

        public void Restart()
        {
            transform.position = level.Active ? level.Spawn : Vector2.zero;
            _heading = StartHeading;
            _blue = 0f;
            _flash = 0f;
            Sway = 0f;
            Pulse = 0f;
            SetZoom(1f);
            SetVisible(true);
            trail.Emitting = false;
            chargeFx.Emitting = false;
            guide.Hide();
            _phase = Phase.Wait;
        }

        public void Respawn(Vector2 pos)
        {
            transform.position = pos;
            _heading = StartHeading;
            _flash = 1f;
            _phase = Phase.Move;
            guide.Hide();
        }

        public void Freeze()
        {
            _phase = Phase.Frozen;
            trail.Emitting = false;
            chargeFx.Emitting = false;
            guide.Hide();
        }

        public void SetZoom(float zoom) => Zoom = zoom;

        public void SetBlue(float rate) => _blue = rate;

        public void SetVisible(bool visible) => bodyRenderer.enabled = visible;

        public void ShowCharge(bool on) => chargeFx.Emitting = on;

        public void Colorize() => bodyRenderer.sprite = colorSprite;

        private void Begin()
        {
            _phase = Phase.Move;
            trail.Emitting = true;
        }

        private void Flip()
        {
            if (_flip.WasPressedThisFrame())
                _heading.y = -_heading.y;
        }

        private void BeginAim()
        {
            _phase = Phase.Aim;
            _lock = null;
        }

        private void UpdateAim()
        {
            Vector2 origin = transform.position;
            Vector2 mouse = view.ScreenToWorldPoint(_pointer.ReadValue<Vector2>());
            _lock = PickTarget(origin, mouse);

            Vector2 aim = mouse - origin;
            if (_lock != null)
                aim = (Vector2)_lock.position - origin;

            _dashDir = aim.sqrMagnitude > .0001f ? aim.normalized : _heading;
            float length = _lock != null ? aim.magnitude + LineExtra : Mathf.Min(aim.magnitude, AimRange);
            Vector2 lockPos = _lock != null ? (Vector2)_lock.position : origin;
            guide.Aim(origin, AimRange, _dashDir, length, _lock != null, lockPos);

            if (_charge.IsPressed())
                return;

            Launch((_lock != null ? aim.magnitude : Mathf.Min(aim.magnitude, AimRange)));
        }

        private Transform PickTarget(Vector2 origin, Vector2 mouse)
        {
            if (_lock != null && IsLockable(_lock, origin) && Vector2.Distance(_lock.position, mouse) <= AssistRadius * AssistKeep)
                return _lock;

            Transform best = null;
            float bestScore = float.MaxValue;
            Vector2 toMouse = mouse - origin;

            foreach (Transform target in targets)
                Consider(target, origin, mouse, toMouse, ref best, ref bestScore);

            foreach (Transform mark in level.Marks)
                Consider(mark, origin, mouse, toMouse, ref best, ref bestScore);

            return best;
        }

        private void Consider(Transform target, Vector2 origin, Vector2 mouse, Vector2 toMouse, ref Transform best, ref float bestScore)
        {
            if (!IsLockable(target, origin))
                return;

            float near = Vector2.Distance(target.position, mouse);
            float angle = Vector2.Angle(toMouse, (Vector2)target.position - origin);
            bool snapped = near <= AssistRadius || (angle <= AssistAngle && toMouse.magnitude > .5f);
            float score = near + angle * .05f;

            if (!snapped || score >= bestScore)
                return;

            best = target;
            bestScore = score;
        }

        private bool IsLockable(Transform target, Vector2 origin) =>
            target.gameObject.activeInHierarchy && Vector2.Distance(target.position, origin) <= AimRange;

        private void Launch(float distance)
        {
            guide.Hide();
            _dashTime = Mathf.Clamp(distance / (speed * DashMul) + .08f, .2f, DashMax);
            _heading = _dashDir;
            _timer = 0f;
            _phase = Phase.Dash;
        }

        private void UpdateDash(float delta)
        {
            _timer += delta;
            Step(speed * DashMul, delta);

            if (_timer < _dashTime)
                return;

            _heading = new Vector2(Mathf.Sign(_heading.x), Mathf.Sign(_heading.y)).normalized;
            _phase = Phase.Move;
        }

        private void UpdateColor(float delta)
        {
            _flash = Mathf.MoveTowards(_flash, 0f, delta / FlashTime);
            Color tint = Color.Lerp(Color.white, BlueColor, _blue);
            bodyRenderer.color = Color.Lerp(tint, FlashColor, _flash);
        }

        private void StepLevel(float moveSpeed, float delta)
        {
            Vector2 pos = transform.position;
            float distance = moveSpeed * delta;
            int count = Mathf.CeilToInt(distance / .12f);
            float each = distance / Mathf.Max(count, 1);

            for (int i = 0; i < count; i++)
            {
                Vector2 side = new(pos.x + _heading.x * each, pos.y);
                if (level.Blocked(side))
                    _heading.x = -_heading.x;
                else
                    pos = side;

                Vector2 rise = new(pos.x, pos.y + _heading.y * each);
                if (level.Blocked(rise))
                    _heading.y = -_heading.y;
                else
                    pos = rise;

                Bounce(leftPaddle, -1f, ref pos);
                Bounce(rightPaddle, 1f, ref pos);
            }

            transform.position = pos;
        }

        private void Step(float moveSpeed, float delta)
        {
            if (level.Active)
            {
                StepLevel(moveSpeed, delta);
                return;
            }

            Vector2 pos = (Vector2)transform.position + _heading * (moveSpeed * delta);
            float limit = WallY - WallHalf - BallHalf;

            if (pos.y > limit)
            {
                pos.y = limit;
                _heading.y = -Mathf.Abs(_heading.y);
            }
            else if (pos.y < -limit)
            {
                pos.y = -limit;
                _heading.y = Mathf.Abs(_heading.y);
            }

            Bounce(leftPaddle, -1f, ref pos);
            Bounce(rightPaddle, 1f, ref pos);

            if (Mathf.Abs(pos.x) > SideX)
            {
                pos.x = Mathf.Sign(pos.x) * SideX;
                _heading.x = -Mathf.Sign(pos.x) * Mathf.Abs(_heading.x);
            }

            transform.position = pos;
        }

        private void Bounce(Transform paddle, float side, ref Vector2 pos)
        {
            if (_heading.x * side <= 0f)
                return;

            float face = paddle.position.x - side * (PaddleHalfW + BallHalf);
            float past = (pos.x - face) * side;
            if (past < 0f || past > PaddleReach)
                return;

            if (Mathf.Abs(pos.y - paddle.position.y) > PaddleHalfH + BallHalf)
                return;

            pos.x = face;
            _heading.x = -side * Mathf.Abs(_heading.x);
            _flash = 1f;
            PaddleHit?.Invoke();
        }
    }
}
