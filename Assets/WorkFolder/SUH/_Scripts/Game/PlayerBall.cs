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
            Throw,
            Dash,
            Transfer
        }

        private const float WallY = 4.25f;
        private const float WallHalf = .2f;
        private const float BallHalf = .225f;
        private const float PaddleHalfW = .125f;
        private const float PaddleHalfH = .6f;
        private const float PaddleReach = .6f;
        private const float SideX = 9.5f;
        private const float BaseAimRange = 4.5f;
        private const float AssistRadius = 1.1f;
        private const float AssistKeep = 1.6f;
        private const float AssistAngle = 12f;
        private const float DashMul = 3f;
        private const float TransferMul = 1.25f;
        private const float TransferLimit = 2f;
        private const float EjectTime = 1f;
        private const float DashMin = .2f;
        private const float DashMax = .7f;
        private const float DashExtra = .08f;
        private const float LineExtra = 3f;
        private const float ThrowTime = .1f;
        private const float ThrowLength = .8f;
        private const float ThrowWidth = 1.2f;
        private const float PopScale = 1.35f;
        private const float PopTime = .15f;
        private const float FlashTime = .25f;
        private const float GoldTime = .37f;
        private const float StopLand = .06f;
        private const float StopEject = .08f;
        private const float KickLand = .12f;
        private const float LandKickTime = .15f;
        private const float KickEject = .2f;
        private const float EjectKickTime = .2f;
        private const float WallCooldown = .06f;
        private const float WallStop = .025f;
        private const float DashWallStop = .05f;
        private const float KickWall = .12f;
        private const float WallKickTime = .14f;
        private const float KickDashWall = .22f;
        private const float DashWallKickTime = .2f;
        private const float KickTurn = .06f;
        private const float TurnKickTime = .1f;
        private const float BlinkRate = 15f;
        private const float BlinkAlpha = .35f;
        private const int MaxDashCharge = 1;
        private const int RechargeBounces = 3;

        private static readonly Vector2 StartHeading = Vector2.one.normalized;
        private static readonly Color FlashColor = new(.55f, .15f, 1f, 1f);
        private static readonly Color GoldColor = new(1f, .85f, .3f, 1f);
        private static readonly Color BlueColor = new(.09f, .58f, .93f, 1f);
        private static readonly Color EmptyColor = new(.55f, .55f, .55f, 1f);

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

        private readonly WallSquash _wallSquash = new();
        private readonly BallJuice _juice = new();
        private InputAction _flip;
        private InputAction _charge;
        private InputAction _pointer;
        private Vector2 _heading;
        private Vector2 _dashDir;
        private Vector2 _head;
        private Phase _phase;
        private Transform _lock;
        private bool _locked;
        private bool _stretching;
        private bool _goldFlash;
        private float _timer;
        private float _dashTime;
        private float _pop;
        private float _flash;
        private float _blue;
        private float _safeUntil;
        private float _stopUntil;
        private float _resumeScale = 1f;
        private float _wallFxUntil;
        private float _landAt;
        private float _takeoff;
        private int _dashCharge = MaxDashCharge;
        private int _wallBounces;
        private Sprite _ballSprite;
        private BallPose _pose;

        public event System.Action PaddleHit;

        public Vector2 Heading => _heading;

        public bool Active => _phase >= Phase.Move;

        public bool Transferring => _phase == Phase.Transfer;

        public bool HazardSafe => Transferring || Time.time < _safeUntil;

        public bool ChargeHeld => _charge.IsPressed();

        public float Zoom { get; private set; } = 1f;

        public float Sway { get; set; }

        public float Pulse { get; set; }

        public bool CanAim { get; set; }

        internal float AimRange => BaseAimRange * (level.Active ? level.Bodies.Traits.Range : 1f);

        private void Awake()
        {
            _flip = new InputAction(binding: "<Mouse>/leftButton");
            _charge = new InputAction(binding: "<Mouse>/rightButton");
            _pointer = new InputAction(binding: "<Mouse>/position");
            _heading = StartHeading;
            _ballSprite = bodyRenderer.sprite;
            _pose = new BallPose(body, bodyRenderer);
        }

        private void OnEnable()
        {
            _flip.Enable();
            _charge.Enable();
            _pointer.Enable();
        }

        private void OnDisable()
        {
            EndStop();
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
            if (_stopUntil > 0f && Time.unscaledTime >= _stopUntil)
                EndStop();

            float delta = Time.deltaTime;
            _flash = Mathf.MoveTowards(_flash, 0f, delta / (_goldFlash ? GoldTime : FlashTime));
            _pop = Mathf.MoveTowards(_pop, 0f, delta);
            if (delta > 0f && Active && level.Bodies.MountedTurret)
                level.Foes.ControlTurret(MousePoint(), _flip.WasPressedThisFrame());

            switch (delta > 0f ? _phase : Phase.Frozen)
            {
                case Phase.Wait:
                    if (_flip.WasPressedThisFrame())
                        Begin();
                    break;

                case Phase.Move:
                    Flip();
                    bool ready = CanAim && (_dashCharge > 0 || (level.Active && level.Bodies.InRange(transform.position, AimRange)));
                    guide.Idle(transform.position, AimRange, ready);
                    if (_charge.WasPressedThisFrame() && ready)
                        BeginAim();
                    Step(speed, delta);
                    break;

                case Phase.Aim:
                    Flip();
                    UpdateAim(delta);
                    break;

                case Phase.Throw:
                    Flip();
                    UpdateThrow(delta);
                    break;

                case Phase.Dash:
                    Flip();
                    UpdateDash(delta);
                    break;

                case Phase.Transfer:
                    UpdateTransfer(delta);
                    break;
            }

            UpdateBody();
            UpdateColor();
        }

        public void Restart()
        {
            EndStop();
            if (level.Active)
                level.ResetBodies(level.Spawn);

            transform.position = level.Active ? level.Spawn : Vector2.zero;
            _heading = StartHeading;
            RefillDash();
            _blue = 0f;
            _flash = 0f;
            _safeUntil = 0f;
            _goldFlash = false;
            Sway = 0f;
            Pulse = 0f;
            SetZoom(1f);
            ResetBody();
            SetVisible(true);
            trail.Emitting = false;
            chargeFx.Emitting = false;
            guide.Hide();
            _phase = Phase.Wait;
        }

        public void Respawn(Vector2 pos)
        {
            EndStop();
            level.ResetBodies(pos);
            transform.position = pos;
            _heading = StartHeading;
            RefillDash();
            _flash = 1f;
            _safeUntil = Time.time + EjectTime;
            _goldFlash = false;
            _phase = Phase.Move;
            ResetBody();
            guide.Hide();
        }

        public void Eject()
        {
            _safeUntil = Time.time + EjectTime;
            _heading = Diagonal(_heading);
            _phase = Phase.Move;
            ResetBody();
            _pop = PopTime;
            _flash = 1f;
            _goldFlash = false;
            guide.Hide();
            level.Kick(KickEject, EjectKickTime);
            HitStop(StopEject);
            UpdateBody();
            UpdateColor();
        }

        public void Freeze()
        {
            EndStop();
            _phase = Phase.Frozen;
            ResetBody();
            trail.Emitting = false;
            chargeFx.Emitting = false;
            guide.Hide();
        }

        internal void PadDash(Vector2 dir)
        {
            _locked = false;
            _dashDir = dir;
            _head = (Vector2)transform.position + dir * BaseAimRange;
            guide.Hide();
            Launch();
            _timer = BallPose.StretchTime;
            RefillDash();
        }

        internal void CancelTransfer()
        {
            _phase = Phase.Move;
            _heading = Diagonal(_dashDir);
            _stretching = false;
            guide.Hide();
        }

        public void RefillDash()
        {
            _dashCharge = MaxDashCharge;
            _wallBounces = 0;
        }

        public void SetZoom(float zoom) => Zoom = zoom;

        public void SetBlue(float rate) => _blue = rate;

        public void SetVisible(bool visible) => bodyRenderer.enabled = visible;

        public void ShowCharge(bool on) => chargeFx.Emitting = on;

        public void Colorize()
        {
            _ballSprite = colorSprite;
            bodyRenderer.sprite = _ballSprite;
        }

        private void HitStop(float time)
        {
            if (_stopUntil <= 0f)
                _resumeScale = Time.timeScale;

            _stopUntil = Time.unscaledTime + time;
            Time.timeScale = 0f;
        }

        private void EndStop()
        {
            if (_stopUntil <= 0f)
                return;

            _stopUntil = 0f;
            Time.timeScale = _resumeScale;
        }

        private void Begin()
        {
            _phase = Phase.Move;
            trail.Emitting = true;
        }

        private void Flip()
        {
            FoeTraits traits = level.Bodies.Traits;
            if (!_flip.WasPressedThisFrame() || level.Bodies.MountedTurret || _heading.y == 0f && !traits.TurnsHorizontal)
                return;

            Vector2 from = _heading;
            _heading = traits.Turn(from);
            if (_heading != from)
            {
                _juice.Turn(from, _heading);
                level.Kick(KickTurn, TurnKickTime);
            }

            if (level.Active)
                level.Gimmicks.Flip(transform.position);
        }

        private Vector2 MousePoint() => (Vector2)view.ScreenToWorldPoint(_pointer.ReadValue<Vector2>()) - level.KickOffset;

        private void BeginAim()
        {
            _phase = Phase.Aim;
            _lock = null;
        }

        private void UpdateAim(float delta)
        {
            Vector2 origin = transform.position;
            Vector2 mouse = MousePoint();
            _lock = PickTarget(origin, mouse);

            bool locked = _lock != null;
            Vector2 lockPos = locked ? (Vector2)_lock.position : origin;
            Vector2 aim = (locked ? lockPos : mouse) - origin;
            _dashDir = aim.sqrMagnitude > .0001f ? aim.normalized : _heading;
            float distance = locked ? aim.magnitude : Mathf.Min(aim.magnitude, AimRange);

            if (_charge.IsPressed())
            {
                guide.Aim(origin, AimRange, _dashDir, locked ? distance + LineExtra : distance, locked, lockPos);
                Step(aimSpeed, delta);
                return;
            }

            float lift = TakeoffLift();
            if (locked && level.Active && level.Bodies.TryLaunch(_lock, origin, _dashDir * (speed * DashMul)))
            {
                _head = lockPos;
                _phase = Phase.Transfer;
                _timer = 0f;
                _takeoff = lift;
                guide.Hide();
                UpdateTransfer(delta);
                return;
            }

            if (_dashCharge == 0)
            {
                _phase = Phase.Move;
                guide.Hide();
                return;
            }

            _head = locked ? lockPos : origin + _dashDir * distance;
            _locked = locked;
            _phase = Phase.Throw;
            _timer = 0f;
            UpdateThrow(delta);
        }

        private void UpdateThrow(float delta)
        {
            float left = ThrowTime - _timer;
            float moveDelta = Mathf.Min(delta, left);
            if (moveDelta > 0f)
                Step(aimSpeed, moveDelta);

            if (_phase != Phase.Throw)
                return;

            _timer = Mathf.Min(_timer + delta, ThrowTime);
            FollowLock();
            Vector2 origin = transform.position;
            Vector2 span = _head - origin;
            float distance = span.magnitude;
            if (Vector2.Dot(span, _dashDir) > .05f)
                _dashDir = span / distance;

            guide.Throw(origin, _dashDir, distance, _timer / ThrowTime, _locked, _head);
            if (_timer < ThrowTime)
                return;

            Launch();
            if (delta > left)
                UpdateDash(delta - left);
        }

        private Transform PickTarget(Vector2 origin, Vector2 mouse)
        {
            if (_lock != null && IsLockable(_lock, origin) && Vector2.Distance(_lock.position, mouse) <= AssistRadius * AssistKeep &&
                (level.Marks.Contains(_lock) || System.Array.IndexOf(targets, _lock) >= 0))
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
            target.gameObject.activeInHierarchy && Vector2.Distance(target.position, origin) <= AimRange &&
            (_dashCharge > 0 || (level.Active && level.Bodies.IsTarget(target)));

        private void Launch()
        {
            float distance = Vector2.Distance(transform.position, _head);
            _dashTime = BallPose.StretchTime + Mathf.Clamp(distance / (speed * DashMul) + DashExtra, DashMin, DashMax);
            _takeoff = TakeoffLift();
            if (level.Active)
                level.Bodies.ThrowRider(transform.position, _dashDir * (speed * DashMul));

            _dashCharge--;
            _heading = _dashDir;
            _stretching = true;
            _timer = 0f;
            _phase = Phase.Dash;
        }

        private void UpdateDash(float delta)
        {
            FollowLock();
            float delay = Mathf.Max(0f, BallPose.StretchTime - _timer);
            _timer += delta;
            float moveDelta = delta - delay;
            if (moveDelta > 0f)
                Step(speed * DashMul, moveDelta);

            if (_phase != Phase.Dash)
                return;

            if (_heading != _dashDir)
                _stretching = false;

            if (_timer < _dashTime)
                return;

            EndDash();
        }

        private void FollowLock()
        {
            if (!_locked)
                return;

            if (_lock == null)
            {
                _locked = false;
                guide.Hide();
                return;
            }

            _head = _lock.position;
            guide.Follow(_head);
        }

        private void UpdateTransfer(float delta)
        {
            _timer += delta;
            if (level.Bodies.ChasingBat)
                _head = level.Bodies.TargetPos;
            Vector2 pos = transform.position;
            while (delta > 0f && (pos - _head).sqrMagnitude > 0f)
            {
                float rate = speed * DashMul * TransferMul * level.Gimmicks.Traps.SpeedAt(pos);
                float step = Mathf.Min(delta, .12f / rate);
                pos = Vector2.MoveTowards(pos, _head, rate * step);
                level.Gimmicks.MoveBall(this, ref pos);
                delta -= step;
            }
            transform.position = pos;
            if (_timer > TransferLimit)
            {
                level.CancelClaim();
                return;
            }

            if ((pos - _head).sqrMagnitude > 0f)
                return;

            _wallSquash.Clear();
            _juice.Clear();
            level.Bodies.Arrive();
            RefillDash();
            _heading = Diagonal(_dashDir);
            _phase = Phase.Move;
            _landAt = Time.time;
            _pop = 0f;
            _goldFlash = true;
            _flash = 1f;
            level.Kick(KickLand, LandKickTime);
            HitStop(StopLand);
        }

        private float TakeoffLift() => level.Active && level.Bodies.Riding ? body.localPosition.y : 0f;

        private static Vector2 Diagonal(Vector2 dir) => new Vector2(Mathf.Sign(dir.x), Mathf.Sign(dir.y)).normalized;

        private void EndDash()
        {
            _heading = Diagonal(_heading);
            _phase = Phase.Move;
            _stretching = false;
            _pop = PopTime;
            guide.Hide();

            if (_flash >= 1f)
                return;

            _goldFlash = true;
            _flash = 1f;
        }

        private void UpdateBody()
        {
            bool riding = level.Bodies.Riding;
            PoseBody(riding);
            if (level.Active && !riding && (_phase is Phase.Move or Phase.Aim))
                _wallSquash.Apply(body);

            _juice.Apply(body, !riding);
        }

        private void PoseBody(bool riding)
        {
            float scale = bodyScale * Zoom;
            float lift = 0f;
            if (riding)
                lift = RidePose(ref scale);
            else if (_phase == Phase.Dash || _phase == Phase.Transfer)
                lift = Mathf.Lerp(_takeoff, 0f, _timer / BallPose.StretchTime);

            body.localPosition = Vector3.up * lift;

            if (_phase == Phase.Throw)
            {
                body.localRotation = BallPose.Turn(_dashDir);
                body.localScale = new(scale * ThrowLength, scale * ThrowWidth, scale);
                return;
            }

            if ((_phase == Phase.Transfer || (_phase == Phase.Dash && _stretching)) && StretchBody(scale))
                return;

            float pulse = 1f + Mathf.Sin(Time.time * 3f) * Pulse;
            float pop = Mathf.Lerp(PopScale, 1f, BallPose.EaseOut(1f - _pop / PopTime));
            body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2.2f) * Sway);
            body.localScale = Vector3.one * (scale * pulse * pop);
        }

        private float RidePose(ref float scale)
        {
            float crouch = _phase == Phase.Throw && !level.Bodies.MountedTurret ? _timer / ThrowTime : 0f;
            float height = level.Bodies.FollowRider(transform.position, Zoom, bodyRenderer.enabled, crouch, Heading.x);
            float size = level.Bodies.Traits.Size;
            scale *= size;
            return BallPose.Land(Time.time - _landAt, height, _ballSprite.bounds.extents.y * bodyScale, Zoom * size, crouch, ref scale);
        }

        private bool StretchBody(float scale) =>
            _pose.Stretch(_head - (Vector2)transform.position, _dashDir, scale, _timer, _dashTime, _phase == Phase.Transfer);

        private void ResetBody()
        {
            _wallSquash.Clear();
            _juice.Clear();
            _stretching = false;
            _pop = 0f;
            bodyRenderer.sprite = _ballSprite;
            body.localPosition = Vector3.zero;
            body.localRotation = Quaternion.identity;
            body.localScale = Vector3.one * (bodyScale * Zoom);
        }

        private void UpdateColor()
        {
            Color tint = Color.Lerp(Color.white, BlueColor, _blue);
            if (_dashCharge == 0)
                tint *= EmptyColor;

            tint = Color.Lerp(tint, _goldFlash ? GoldColor : FlashColor, _flash);
            if (Time.time < _safeUntil)
            {
                float age = Mathf.Max(0f, Time.time - (_safeUntil - EjectTime));
                tint.a = (Mathf.FloorToInt(age * BlinkRate) & 1) == 0 ? 1f : BlinkAlpha;
            }

            bodyRenderer.color = tint;
        }

        private void WallBounce()
        {
            if (_phase == Phase.Dash || _dashCharge > 0)
                return;

            _wallBounces++;
            if (_wallBounces >= RechargeBounces)
                RefillDash();
        }

        private void WallImpact(Vector2 pos, Vector2 heading, bool hitSide, bool hitRise)
        {
            if (Transferring || Time.unscaledTime < _wallFxUntil)
                return;

            _wallFxUntil = Time.unscaledTime + WallCooldown;
            Vector2 normal = new(hitSide ? -Mathf.Sign(heading.x) : 0f, hitRise ? -Mathf.Sign(heading.y) : 0f);
            normal.Normalize();
            bool dash = _phase == Phase.Dash;
            if (level.Bodies.Riding)
                level.Bodies.SquashWall(normal, dash);
            else
                _wallSquash.Play(normal, dash);

            level.WallImpact(pos - normal * (BallHalf * level.Bodies.Traits.Size), normal, dash);
            _juice.Hit(normal, heading, dash);
            level.Kick(dash ? KickDashWall : KickWall, dash ? DashWallKickTime : WallKickTime);
            if (_stopUntil <= 0f)
                HitStop(dash ? DashWallStop : WallStop);
        }

        private void StepLevel(float moveSpeed, float delta)
        {
            Vector2 pos = transform.position;
            FoeTraits traits = level.Bodies.Traits;
            LevelTraps traps = level.Gimmicks.Traps;
            while (delta > 0f)
            {
                float rate = moveSpeed * traits.Speed * traps.SpeedAt(pos);
                if (rate <= 0f)
                    break;

                float step = Mathf.Min(delta, .12f / rate);
                delta -= step;
                float each = rate * step;
                Vector2 heading = _heading;
                Vector2 side = new(pos.x + _heading.x * each, pos.y);
                bool hitSide = _heading.x != 0f && level.Strike(side, _phase == Phase.Dash, heading, pos);
                if (hitSide)
                    _heading.x = -_heading.x;
                else
                    pos = side;

                Vector2 rise = new(pos.x, pos.y + _heading.y * each);
                bool hitRise = _heading.y != 0f && level.Strike(rise, _phase == Phase.Dash, _heading, pos);
                if (hitRise)
                    _heading.y = -_heading.y;
                else
                    pos = rise;

                if (hitSide)
                    traps.Bounce(side, level.WallReach);
                if (hitRise)
                    traps.Bounce(rise, level.WallReach);
                if (hitSide || hitRise)
                {
                    traits.Bounce();
                    WallBounce();
                    WallImpact(pos, heading, hitSide, hitRise);
                }

                if (level.Gimmicks.MoveBall(this, ref pos) || !HazardSafe && !level.Invincible && traps.Lethal(pos, level.BodyReach))
                    break;
            }

            transform.position = pos;
        }

        private void Step(float moveSpeed, float delta)
        {
            if (level.Active)
            {
                if (!level.Bodies.MountedTurret && !level.Bodies.MountedBat)
                    StepLevel(moveSpeed, delta);
                return;
            }

            Vector2 pos = (Vector2)transform.position + _heading * (moveSpeed * delta);
            float limit = WallY - WallHalf - BallHalf;

            if (pos.y > limit)
            {
                pos.y = limit;
                _heading.y = -Mathf.Abs(_heading.y);
                WallBounce();
            }
            else if (pos.y < -limit)
            {
                pos.y = -limit;
                _heading.y = Mathf.Abs(_heading.y);
                WallBounce();
            }

            Bounce(leftPaddle, -1f, ref pos);
            Bounce(rightPaddle, 1f, ref pos);

            if (Mathf.Abs(pos.x) > SideX)
            {
                pos.x = Mathf.Sign(pos.x) * SideX;
                _heading.x = -Mathf.Sign(pos.x) * Mathf.Abs(_heading.x);
                WallBounce();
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
            _stretching = false;
            _goldFlash = false;
            _flash = 1f;
            PaddleHit?.Invoke();
        }
    }
}
