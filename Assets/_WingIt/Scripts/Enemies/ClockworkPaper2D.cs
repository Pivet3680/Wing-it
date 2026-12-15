using UnityEngine;
using Phase = ClockworkBunny2D.Phase;

[DisallowMultipleComponent]
public sealed class ClockworkPaper2D : MonoBehaviour
{
    [Header("Winding Key")]
    [SerializeField, Min(0), Tooltip("대기·순찰 중 초당 회전각(도).")] private float _idleWindingKeyRotationSpeed = 62;
    [SerializeField, Min(0), Tooltip("돌진 준비 중 초당 회전각(도).")] private float _windUpKeyRotationSpeed = 900;
    [SerializeField, Min(0), Tooltip("돌진 중 초당 회전각(도).")] private float _chargeKeyRotationSpeed = 540;
    [Header("Charge Feedback")]
    [SerializeField, Range(0, 1), Tooltip("돌진 속도선의 최대 불투명도.")] private float _chargeTrailIntensity = .58f;
    [SerializeField, Min(0), Tooltip("발밑 종이 먼지의 크기 배율.")] private float _chargeDustEffectScale = .8f;
    [SerializeField, Range(0, 1), Tooltip("태엽 감기 소리의 음량.")] private float _windingSoundVolume = .52f;

    [Header("Art")]
    [SerializeField] private Animator _animator;
    [SerializeField] private SpriteRenderer _body, _key, _alert, _trail, _dust;
    [SerializeField] private Sprite[] _keyTurns, _puffs;
    [SerializeField] private AudioSource _winding;

    private ClockworkBunny2D _bunny;
    private Rigidbody2D _rb;
    private float _turn, _began, _length, _hitUntil, _death, _dustStart;
    private Vector3 _dustPoint;
    private int _facing, _pose;
    private bool _launched, _windingPaused;

    private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
    private static readonly int Walk = Animator.StringToHash("Base Layer.Walk");
    private static readonly int Pace = Animator.StringToHash("Pace");
    private static readonly int Damaged = Animator.StringToHash("Base Layer.Damaged");

    private void Awake()
    {
        _bunny = GetComponent<ClockworkBunny2D>();
        _rb = GetComponent<Rigidbody2D>();
    }

    private void OnEnable()
    {
        _pose = 0;
        _hitUntil = -1;
        _dustStart = -1;
        _turn = 0;
    }

    internal void Play(Phase state, float duration)
    {
        _began = Time.time;
        _length = duration;
        _winding.Stop();
        _windingPaused = false;
        if (state == Phase.WindUp)
        {
            _winding.volume = _windingSoundVolume;
            _winding.pitch = Mathf.Clamp(_winding.clip.length / duration, .65f, 1.6f);
            _winding.Play();
        }
        if (state == Phase.Patrol)
        {
            _pose = 0;
            return;
        }
        if (state == Phase.Recovery) Puff();
        float clip = state == Phase.WindUp ? .5f : state == Phase.Alert ? .2f : .9f;
        _pose = Animator.StringToHash("Base Layer." + state);
        ShowPose(duration > 0 ? clip / duration : 1f, 0);
    }

    private void ShowPose(float rate, float progress)
    {
        _animator.SetFloat(Pace, rate);
        _animator.Play(_pose, 0, progress);
        _hitUntil = -1;
    }

    internal void Hit(bool lethal)
    {
        _hitUntil = Time.time + .14f;
        if (lethal) _animator.SetBool("Shot", true);
        else _animator.Play(Damaged, 0, 0);
    }

    internal void Defeat(bool launched)
    {
        _death = Time.time;
        _launched = launched;
        _winding.Stop();
        _alert.enabled = _trail.enabled = _dust.enabled = false;
        _animator.SetFloat(Pace, 1);
        _body.color = Color.white;
    }

    private void Update()
    {
        if (_bunny.State == Phase.WindUp && _windingPaused != (Time.timeScale == 0f))
        {
            _windingPaused = Time.timeScale == 0f;
            if (_windingPaused) _winding.Pause();
            else _winding.UnPause();
        }
        if (_bunny.State == Phase.Defeated || Time.timeScale == 0) return;
        if (_hitUntil > Time.time) return;
        if (_bunny.State == Phase.Patrol)
        {
            int gait = Mathf.Abs(_rb.linearVelocityX) > .03f ? Walk : Idle;
            float pace = gait == Walk ? Mathf.Clamp(Mathf.Abs(_rb.linearVelocityX) / .73f, .55f, 1.7f) : 1;
            if (gait != _pose || _hitUntil >= 0)
            {
                _pose = gait;
                ShowPose(pace, 0);
            }
        }
        else if (_hitUntil >= 0)
        {
            // Resume the telegraph where the attack clock is, without restarting the attack.
            _animator.Play(_pose, 0, _length > 0 ? Mathf.Clamp01((Time.time - _began) / _length) : 0);
            _hitUntil = -1;
        }
    }

    private void Puff()
    {
        _dustStart = Time.time;
        _dustPoint = transform.position + Vector3.left * (_bunny.Facing * .33f);
    }

    private void LateUpdate()
    {
        Phase phase = _bunny.State;
        if (phase == Phase.Defeated)
        {
            if (!_launched)
            {
                float t = Time.time - _death;
                _body.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(.29f, .44f, t));
                if (_hitUntil > Time.time + .08f) _body.color = new Color(1.7f, 1.45f, 1.3f);
            }
            _key.color = _body.color;
            _key.sortingOrder = _body.sortingOrder - 1;
            return;
        }
        int dir = _bunny.Facing;
        _body.flipX = dir < 0;
        if (_facing != dir)
        {
            _facing = dir;
            // Mirror only the paper parts. The clip animates a socket under this transform.
            _key.transform.parent.localScale = new Vector3(dir, 1, 1);
            _trail.flipX = dir < 0;
            _trail.transform.localPosition = new Vector3(-dir * .93f, .65f);
            _alert.transform.localPosition = new Vector3(dir * .56f, 1.68f);
        }
        float age = Time.time - _began;
        float progress = _length > 0 ? Mathf.Clamp01(age / _length) : 0;
        float rate = phase switch
        {
            Phase.Alert => 0,
            Phase.WindUp => _windUpKeyRotationSpeed,
            Phase.Charge => _chargeKeyRotationSpeed,
            Phase.Recovery => _chargeKeyRotationSpeed * Mathf.Clamp01(1 - progress * 3),
            _ => _idleWindingKeyRotationSpeed
        };
        // The double-loop handle repeats every half turn around its axle.
        _turn = Mathf.Repeat(_turn + rate * Time.deltaTime, 180);
        _key.sprite = _keyTurns[Mathf.FloorToInt(_turn * _keyTurns.Length / 180)];
        _body.color = _key.color = _hitUntil > Time.time + .08f ? new Color(1.7f, 1.45f, 1.3f) : Color.white;

        _alert.enabled = phase == Phase.Alert;
        if (_alert.enabled) _alert.transform.localScale = Vector3.one * (.8f + .24f * Mathf.Sin(progress * Mathf.PI));
        _trail.enabled = phase == Phase.Charge && _chargeTrailIntensity > 0;
        if (_trail.enabled)
            _trail.color = new Color(1, 1, 1, _chargeTrailIntensity * Mathf.Clamp01(Mathf.Abs(_rb.linearVelocityX) / 6));
        if (phase == Phase.Charge && Time.time - _dustStart >= .16f) Puff();
        int frame = Mathf.FloorToInt((Time.time - _dustStart) * 30);
        _dust.enabled = frame >= 0 && frame < _puffs.Length && _chargeDustEffectScale > 0;
        if (_dust.enabled)
        {
            _dust.sprite = _puffs[frame];
            _dust.flipX = dir < 0;
            _dust.transform.position = _dustPoint;
            _dust.transform.localScale = Vector3.one * _chargeDustEffectScale;
        }
    }
}
