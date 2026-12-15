using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class AirRideMotion2D : MonoBehaviour
{
    [Header("Flight")]
    [SerializeField, Min(0)] private float _hoverAmplitude = .073f;
    [SerializeField, Min(0)] private float _hoverSpeed = 1.08f;
    [SerializeField, Min(.1f)] private float _wingFlapSpeed = 2.65f;
    [SerializeField, Range(0, 20)] private float _bankingAngle = 8;
    [SerializeField, Range(0, 25)] private float _climbAngle = 16;
    [SerializeField, Range(0, 30)] private float _rollAngle = 18;
    [SerializeField, Range(0, 25)] private float _turnAngle = 15;
    [SerializeField, Range(.04f, .25f)] private float _leanTime = .09f;
    [SerializeField, Range(0, 35)] private float _dashTilt = 19;

    [Header("Cut-paper rig")]
    [SerializeField] private Transform _bank;
    [SerializeField] private Transform _nearWing, _farWing, _scarf, _starTail;
    [SerializeField] private Transform _luna, _arm;
    [SerializeField] private GameObject _smile;
    [SerializeField] private SpriteRenderer _flash, _wake;

    // Independent animator layers drive the wing beat, pointing arm and recoil.
    [SerializeField, HideInInspector] private float _stroke, _follow, _lift, _reach, _stagger;
    private static readonly int Beat = Animator.StringToHash("Beat");
    private static readonly int Hover = Animator.StringToHash("Flight.Hover");
    private static readonly int Move = Animator.StringToHash("Flight.Move");
    private static readonly int DashPose = Animator.StringToHash("Flight.Dash");
    private static readonly int CastPose = Animator.StringToHash("Gesture.Point");
    private static readonly int HitPose = Animator.StringToHash("Reaction.Hit");

    private Animator _anim;
    private Vector2 _input, _lean, _leanVelocity, _aimPoint;
    private float _clock, _flashTime, _dashWeight, _aimPitch;
    private int _facing = 1;
    private bool _dashing;
    private int _state = Hover;
    private Vector2 _wakeDirection;
    private Vector3 _restBank;

    private void Awake()
    {
        _anim = GetComponent<Animator>();
        _restBank = _bank.localPosition;
    }

    public void Fly(Vector2 input, bool dashing)
    {
        _input = input;
        _dashing = dashing;
        int next = dashing ? DashPose : input.sqrMagnitude > .04f ? Move : Hover;
        if (next != _state)
        {
            float phase = _anim.GetCurrentAnimatorStateInfo(0).normalizedTime % 1f;
            _anim.CrossFadeInFixedTime(next, .048f, 0, phase);
            _state = next;
        }
        _anim.SetFloat(Beat, _wingFlapSpeed * (dashing ? 1.65f : 1 + .26f * input.magnitude));
    }

    public void Dash(Vector2 direction) => _wakeDirection = direction;

    public void Cast(Vector2 target)
    {
        _aimPoint = target;
        float dx = target.x - transform.position.x;
        // A small dead zone avoids flipping back and forth when firing vertically.
        if (Mathf.Abs(dx) > .16f) _facing = dx < 0 ? -1 : 1;
        _anim.Play(CastPose, 1, 0);
        _flashTime = .084f;
    }

    public void Hit() => _anim.Play(HitPose, 2, 0);

    public void ApplyPose()
    {
        if (Time.deltaTime <= 0 || Time.timeScale == 0) return;
        float dt = Time.deltaTime;
        _clock += dt;
        _dashWeight = Mathf.MoveTowards(_dashWeight, _dashing ? 1 : 0, dt * (_dashing ? 24 : 9));
        _lean = Vector2.SmoothDamp(_lean, _input, ref _leanVelocity, _dashing ? .04f : _leanTime);
        float forward = _lean.x * _facing;
        float climb = _lean.y;
        // Share steep shots with the torso so the hand stays clear of the hood and ears.
        Vector2 aimOffset = _aimPoint - (Vector2)transform.position;
        float aimLean = _reach > .05f ? 10 * aimOffset.normalized.y : 0;
        _aimPitch = Mathf.Lerp(_aimPitch, aimLean, 1 - Mathf.Exp(-14 * dt));
        float pitch = climb * _climbAngle - forward * _bankingAngle
            + _aimPitch * (1 - .8f * Mathf.Abs(climb));
        float dive = Mathf.Clamp(_wakeDirection.y - .72f * _wakeDirection.x * _facing, -1, 1);
        pitch = Mathf.Lerp(pitch, dive * _dashTilt, _dashWeight);
        float roll = _rollAngle * (forward - .3f * climb);
        float yaw = -_turnAngle * forward;
        float bob = Mathf.Sin(_clock * _hoverSpeed * 2 * Mathf.PI) * _hoverAmplitude;
        _bank.localPosition = _restBank + new Vector3(-.17f * _stagger * _facing, bob + .033f * _lift, 0);
        var facing = _facing > 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        _bank.localRotation = facing * Tilt(pitch + _stagger * 13) * Quaternion.Euler(roll, yaw, 0);

        // The near and far shoulder pivots sit at different depths, like a pop-up book.
        float sweep = 9 * _dashWeight + 2 * climb;
        _nearWing.localRotation = Quaternion.Euler(20 * _follow, 10 - 15 * _stroke + yaw, 9 + 18 * _stroke + sweep - .32f * roll);
        _farWing.localRotation = Quaternion.Euler(16 * _stroke, -11 + 11 * _follow - yaw, -10 - 23 * _follow - sweep - .56f * roll);
        _scarf.localRotation = Tilt(6 * _follow + 11 * climb - 7 * _dashWeight);
        _starTail.localRotation = Tilt(3 + 7 * _stroke - 6 * forward + 8 * climb);
        float seat = 2 - .38f * pitch - 5 * forward - 6 * _dashWeight + 1.3f * _follow - 2 * _reach;
        _luna.localRotation = Tilt(seat) * Quaternion.Euler(-.55f * roll, -.4f * yaw, 0);
        Vector2 aim = _aimPoint - (Vector2)_arm.position;
        float aimAngle = Mathf.Atan2(aim.y, _facing * aim.x) * Mathf.Rad2Deg;
        // The original pointing finger is already angled 17 degrees above the horizontal.
        float sleeve = Mathf.Clamp(aimAngle - pitch - seat - 17, -16, 25);
        _arm.localRotation = Tilt(Mathf.Lerp(-61, sleeve, Mathf.SmoothStep(0, 1, _reach * 1.45f)));
        bool relaxed = _reach < .08f && !_dashing && _stagger < .15f;
        if (_smile.activeSelf != relaxed) _smile.SetActive(relaxed);

        float flash = _flashTime / .084f;
        _flash.enabled = flash > 0;
        _flash.transform.localScale = Vector3.one * (.45f - .29f * flash) / _flash.sprite.bounds.size.x;
        _flash.color = new Color(1, 1, .9f, flash);
        _flashTime = Mathf.Max(0, _flashTime - dt);

        _wake.enabled = _dashWeight > 0;
        _wake.color = new Color(1, 1, 1, .7f * _dashWeight);
        _wake.transform.localPosition = -1.31f * _wakeDirection;
        _wake.transform.localRotation = Tilt(Mathf.Atan2(_wakeDirection.y, _wakeDirection.x) * Mathf.Rad2Deg);
    }

    private static Quaternion Tilt(float degrees) => Quaternion.Euler(0, 0, degrees);
}
