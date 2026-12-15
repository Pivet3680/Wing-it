using UnityEngine;

[DisallowMultipleComponent, DefaultExecutionOrder(-20)]
[RequireComponent(typeof(EnemyMovement2D), typeof(EnemyHealth2D), typeof(ClockworkPaper2D))]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(EnemyContactDamage2D))]
public sealed class ClockworkBunny2D : MonoBehaviour
{
    public enum Phase { Patrol, Alert, WindUp, Charge, Recovery, Defeated }
    public Phase State { get; private set; }
    public int Facing => State == Phase.Patrol ? _patrol.FacingDirection : _direction;

    [Header("Detection")]
    [SerializeField, Min(0), Tooltip("루나를 발견하는 거리(유닛).")] private float _detectionDistance = 6.3f;
    [SerializeField, Min(0), Tooltip("두 캐릭터의 발 높이 차이 허용값(유닛).")] private float _maximumVerticalDetectionDistance = 1.25f;
    [SerializeField, Tooltip("감지 대상 레이어. Player를 포함하세요.")] private LayerMask _detectionLayerMask = 1 << 11;
    [SerializeField, Tooltip("몸통 사이를 지형이 가리면 공격을 시작하지 않습니다.")] private bool _lineOfSightCheck = true;

    [Header("Charge")]
    [SerializeField, Min(.05f), Tooltip("발견하고 귀를 세우는 시간(초).")] private float _alertDuration = .2f;
    [SerializeField, Min(.1f), Tooltip("몸을 낮추며 태엽을 감는 시간(초).")] private float _windUpDuration = .5f;
    [SerializeField, Min(.1f), Tooltip("돌진 최고 속도(유닛/초).")] private float _chargeSpeed = 9.1f;
    [SerializeField, Min(.1f), Tooltip("출발 가속도(유닛/초²).")] private float _chargeAcceleration = 75f;
    [SerializeField, Min(.1f), Tooltip("제동을 포함한 최대 돌진 시간(초).")] private float _maximumChargeDuration = 1f;
    [SerializeField, Min(.1f), Tooltip("출발 위치에서 최대 이동 거리(유닛).")] private float _maximumChargeDistance = 7.5f;
    [SerializeField, Min(.1f), Tooltip("거리 또는 시간 한계 직전의 감속도(유닛/초²).")] private float _chargeDeceleration = 56f;

    [Header("Recovery")]
    [SerializeField, Min(.1f), Tooltip("돌진을 마치고 제자리에서 쉬는 시간(초).")] private float _recoveryDuration = .9f;
    [SerializeField, Min(0), Tooltip("다시 걷기 시작한 뒤 재감지까지의 시간(초).")] private float _chargeCooldown = 1.2f;

    private EnemyMovement2D _patrol;
    private EnemyHealth2D _health;
    private ClockworkPaper2D _paper;
    private Rigidbody2D _rb;
    private BoxCollider2D _body;
    private Collider2D _target;
    private float _elapsed, _nextScan, _origin, _speed;
    // Accumulated fixed steps can undershoot a phase boundary by a few ULPs.
    private const float TimeTolerance = .00001f;
    private int _direction;

    private void Awake()
    {
        _patrol = GetComponent<EnemyMovement2D>();
        _health = GetComponent<EnemyHealth2D>();
        _paper = GetComponent<ClockworkPaper2D>();
        _rb = GetComponent<Rigidbody2D>();
        _body = GetComponent<BoxCollider2D>();
    }

    private void OnEnable()
    {
        if (_health.IsDead) return;
        _health.Defeated += OnDefeated;
        _health.ShotHit += OnShot;
        State = Phase.Patrol;
        _nextScan = 0f;
    }

    private void OnDisable()
    {
        _health.Defeated -= OnDefeated;
        _health.ShotHit -= OnShot;
        if (!_health.IsDead && State != Phase.Patrol)
        {
            _rb.linearVelocityX = 0;
            _patrol.enabled = true;
        }
    }

    private void OnShot(Vector2 point) => _paper.Hit(_health.CurrentHealth == 0);

    private void OnDefeated(bool launched)
    {
        _direction = Facing;
        State = Phase.Defeated;
        _patrol.enabled = false;
        _paper.Defeat(launched);
        enabled = false;
    }

    private bool Visible()
    {
        if (!_target || !_target.isActiveAndEnabled) return false;
        var a = _body.bounds;
        var b = _target.bounds;
        return !_lineOfSightCheck || !Physics2D.Linecast(a.center, b.center, _patrol.TerrainLayers);
    }

    private void Enter(Phase phase, float seconds)
    {
        State = phase;
        _elapsed = 0;
        _speed = 0;
        _rb.linearVelocityX = 0;
        _paper.Play(phase, seconds);
    }

    private void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        _elapsed += dt;
        switch (State)
        {
            case Phase.Patrol:
                if (Time.fixedTime < _nextScan || !_patrol.enabled) return;
                _nextScan = Time.fixedTime + .06f;
                _target = Physics2D.OverlapCircle(_body.bounds.center, _detectionDistance, _detectionLayerMask);
                if (!_target || Mathf.Abs(_target.bounds.min.y - _body.bounds.min.y) > _maximumVerticalDetectionDistance ||
                    Mathf.Abs(_target.bounds.center.x - _rb.position.x) > _detectionDistance || !Visible()) return;
                _direction = _target.bounds.center.x >= _rb.position.x ? 1 : -1;
                _patrol.enabled = false;
                Enter(Phase.Alert, _alertDuration);
                break;

            case Phase.Alert:
                if (_elapsed + TimeTolerance >= _alertDuration) Enter(Phase.WindUp, _windUpDuration);
                break;

            case Phase.WindUp:
                if (_elapsed + TimeTolerance < _windUpDuration) return;
                // A jump can dodge this attack. Only sample horizontal aim at release.
                if (!Visible() || Vector2.Distance(_target.bounds.center, _body.bounds.center) >
                    _detectionDistance + _maximumChargeDistance)
                {
                    Enter(Phase.Recovery, _recoveryDuration);
                    return;
                }
                float dx = _target.bounds.center.x - _rb.position.x;
                if (Mathf.Abs(dx) > .02f) _direction = dx > 0 ? 1 : -1;
                _origin = _rb.position.x;
                Enter(Phase.Charge, 0);
                Advance(dt);
                break;

            case Phase.Charge:
                Advance(dt);
                break;

            case Phase.Recovery:
                if (_elapsed + TimeTolerance < _recoveryDuration) return;
                _nextScan = Time.fixedTime + _chargeCooldown;
                _patrol.enabled = true;
                Enter(Phase.Patrol, 0);
                break;
        }
    }

    private void Advance(float dt)
    {
        float distance = _maximumChargeDistance - (_rb.position.x - _origin) * _direction;
        float time = _maximumChargeDuration - _elapsed;
        // Ground friction can consume the last fraction of a physics step.
        if (distance <= Physics2D.defaultContactOffset || time <= TimeTolerance ||
            !_target || !_target.isActiveAndEnabled)
        {
            Enter(Phase.Recovery, _recoveryDuration);
            return;
        }

        // Brake against both limits. Never spend a braking frame beyond an edge.
        float cap = Mathf.Min(_chargeSpeed, Mathf.Sqrt(2f * _chargeDeceleration * distance));
        cap = Mathf.Min(cap, time * _chargeDeceleration);
        _speed = Mathf.MoveTowards(_speed, cap, dt * (_speed < cap ? _chargeAcceleration : _chargeDeceleration));
        _speed = Mathf.Min(_speed, distance / dt);
        if (_patrol.IsDirectionBlocked(_direction, true, _speed))
        {
            Enter(Phase.Recovery, _recoveryDuration);
            return;
        }
        _rb.linearVelocityX = _direction * _speed;
    }
}
