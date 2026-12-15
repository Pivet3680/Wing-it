using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(AudioSource))]
public sealed class AirRide2D : MonoBehaviour
{
    [Header("Free flight")]
    [SerializeField, Min(.1f)] private float _moveSpeed = 8.5f;
    [SerializeField, Min(.1f)] private float _verticalSpeed = 7.8f;
    [SerializeField, Min(.1f)] private float _acceleration = 88;
    [SerializeField, Min(.1f)] private float _deceleration = 115;
    [SerializeField] private Camera _flightCamera;
    [SerializeField] private Vector2 _screenPadding = new(1.95f, 1.55f);

    [Header("Directional dash")]
    [SerializeField, Min(1)] private float _dashSpeed = 23;
    [SerializeField, Min(.02f)] private float _dashDuration = .16f;
    [SerializeField, Min(0)] private float _dashCooldown = .56f;

    [Header("Paper Wind Blade")]
    [SerializeField] private PaperWindBlade2D _blade;
    [SerializeField] private Transform _castPoint;
    [SerializeField, Min(.1f), Tooltip("초당 발사 횟수. 발사 간격은 이 값의 역수입니다.")]
    private float _fireRate = 5.5f;
    [SerializeField, Min(1)] private float _projectileSpeed = 24;
    [SerializeField, Min(.01f)] private float _projectileLifetime = 1.05f;

    [Header("Feedback")]
    [SerializeField] private AirRideMotion2D _motion;
    [SerializeField] private AudioClip _castSound;
    [SerializeField] private AudioClip _dashSound;
    [SerializeField] private AudioClip _hitSound;
    [SerializeField, Range(0, 1)] private float _volume = .65f;

    private Rigidbody2D _body;
    private AudioSource _audio;
    private Vector2 _move, _velocity, _dashDirection;
    private Vector2 _aimPoint;
    private bool _firePending;
    private float _dashLeft, _dashReady, _nextShot, _nextHit;

    public bool IsDashing => _dashLeft > 0;
    public Vector2 FlightVelocity => _velocity;

    private void Awake()
    {
        _body = GetComponent<Rigidbody2D>();
        _audio = GetComponent<AudioSource>();
        if (!_flightCamera) _flightCamera = Camera.main;
        if (!_flightCamera || !_flightCamera.orthographic || !_motion || !_castPoint || !_blade)
        {
            Debug.LogError("Air Ride requires an orthographic camera, motion rig, cast point and blade prefab.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (Time.timeScale == 0 || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame))
        {
            _move = Vector2.zero;
            return;
        }

        _move = keyboard == null ? Vector2.zero : new Vector2(
            keyboard.dKey.ReadValue() - keyboard.aKey.ReadValue(),
            keyboard.wKey.ReadValue() - keyboard.sKey.ReadValue()).normalized;

        if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame &&
            !IsDashing && Time.time >= _dashReady)
        {
            _dashDirection = _move == Vector2.zero ? Vector2.right : _move;
            _dashLeft = _dashDuration;
            _dashReady = Time.time + _dashCooldown;
            _motion.Dash(_dashDirection);
            Play(_dashSound);
        }

        var mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame) &&
            Time.time >= _nextShot)
        {
            // Start a new click on this frame. Only compensate small frame delays during held fire.
            float interval = 1f / _fireRate;
            bool onBeat = !mouse.leftButton.wasPressedThisFrame && Time.time - _nextShot < interval * .5f;
            _nextShot = (onBeat ? _nextShot : Time.time) + interval;
            Vector2 cursor = mouse.position.ReadValue();
            float depth = _flightCamera.WorldToScreenPoint(transform.position).z;
            _aimPoint = _flightCamera.ScreenToWorldPoint(new Vector3(cursor.x, cursor.y, depth));
            _firePending = true;
            _motion.Cast(_aimPoint);
        }

        Vector2 motion = IsDashing ? _dashDirection :
            new Vector2(_velocity.x / _moveSpeed, _velocity.y / _verticalSpeed);
        _motion.Fly(motion, IsDashing);
    }

    private void LateUpdate()
    {
        // Sample the hand after the Animator, flight tilt and any facing change this frame.
        _motion.ApplyPose();
        if (!_firePending) return;
        _firePending = false;
        if (Time.timeScale == 0) return;

        Vector2 origin = _castPoint.position;
        Vector2 aim = _aimPoint - origin;
        if (aim.sqrMagnitude < .0001f) aim = origin - (Vector2)transform.position;
        Vector3 spawn = new Vector3(origin.x, origin.y, transform.position.z);
        var blade = Instantiate(_blade, spawn, Quaternion.identity);
        blade.Launch(aim, _projectileSpeed, _projectileLifetime);
        Play(_castSound);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 step;
        if (IsDashing)
        {
            // No dash momentum leaks into normal flight after the last physics tick.
            step = _dashDirection * (_dashSpeed * Mathf.Min(_dashLeft, dt));
            _dashLeft = _dashLeft <= dt + .00001f ? 0 : _dashLeft - dt;
            _velocity = Vector2.zero;
        }
        else
        {
            Vector2 target = Vector2.Scale(_move, new Vector2(_moveSpeed, _verticalSpeed));
            float rate = Vector2.Dot(target - _velocity, _velocity) < 0 ? _deceleration : _acceleration;
            _velocity = Vector2.MoveTowards(_velocity, target, rate * dt);
            step = _velocity * dt;
        }

        float height = _flightCamera.orthographicSize;
        var limits = Vector2.Max(Vector2.zero, new Vector2(height * _flightCamera.aspect, height) - _screenPadding);
        Vector2 center = _flightCamera.transform.position;
        Vector2 wanted = _body.position + step;
        Vector2 next = Vector2.Min(center + limits, Vector2.Max(center - limits, wanted));
        if (next.x != wanted.x) _velocity.x = 0;
        if (next.y != wanted.y) _velocity.y = 0;
        _body.MovePosition(next);
    }

    public void ReactToHit()
    {
        if (!isActiveAndEnabled || Time.timeScale == 0 || Time.time < _nextHit) return;
        _nextHit = Time.time + .32f;
        _motion.Hit();
        Play(_hitSound);
    }

    private void Play(AudioClip clip)
    {
        if (clip) _audio.PlayOneShot(clip, _volume);
    }
}
