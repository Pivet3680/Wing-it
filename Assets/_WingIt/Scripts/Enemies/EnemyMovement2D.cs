using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyMovement2D : MonoBehaviour
{
    public enum EnemyState
    {
        Waiting,
        Patrol,
        Chase
    }

    public enum MoveDirection
    {
        Left = -1,
        Right = 1
    }

    [Header("References")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Collider2D _bodyCollider;
    [SerializeField] private Transform _player;

    [Header("Activation Settings")]
    [SerializeField] private bool _activateOnCameraEnter = true;
    [SerializeField] private MoveDirection _initialDirection = MoveDirection.Left;

    [Header("Patrol Settings")]
    [SerializeField] private bool _enablePatrol = true;
    [SerializeField, Min(0f), Tooltip("순찰 중 이동 속도(유닛/초). 0이면 제자리에 머뭅니다.")] private float _patrolSpeed = 1.5f;
    [SerializeField, Min(0f), Tooltip("시작점에서 좌우 각각의 최대 순찰 거리. 0이면 벽과 낭떠러지만 검사합니다.")]
    private float _patrolDistance;
    [SerializeField] private bool _preventFallDuringPatrol = true;

    [Header("Chase Settings")]
    [SerializeField] private bool _enableChase = true;
    [SerializeField, Min(0f)] private float _chaseSpeed = 4f;
    [SerializeField, Min(0f)] private float _detectionDistance = 4f;
    [SerializeField, Min(0f)] private float _loseTargetDistance = 6f;

    [SerializeField] private bool _preventFallDuringChase = false;

    [Header("Environment Detection")]
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private LayerMask _obstacleLayer;

    [SerializeField, Min(0f)] private float _wallCheckDistance = 0.15f;
    [SerializeField, Min(0f)] private float _edgeCheckOffset = 0.15f;
    [SerializeField, Min(0f)] private float _edgeCheckDistance = 0.5f;

    [Header("Sprite Settings")]
    [SerializeField]
    private MoveDirection _defaultSpriteDirection
        = MoveDirection.Right;

    [Header("Debug")]
    [SerializeField] private EnemyState _currentState;

    private Rigidbody2D _rb;
    private Camera _mainCamera;

    private int _moveDirection;
    private float _patrolOriginX;

    public EnemyState CurrentState => _currentState;
    public int FacingDirection => _moveDirection;
    internal LayerMask TerrainLayers => _groundLayer | _obstacleLayer;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _mainCamera = Camera.main;

        if (_spriteRenderer == null)
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (_bodyCollider == null)
            _bodyCollider = GetComponent<Collider2D>();

        if (_bodyCollider == null)
        {
            Debug.LogError("Enemy Body Collider is missing.", this);
            enabled = false;
            return;
        }

        _moveDirection = (int)_initialDirection;

        _currentState = _activateOnCameraEnter
            ? EnemyState.Waiting
            : EnemyState.Patrol;

        UpdateFacing();
    }

    private void Start()
    {
        _patrolOriginX = _rb.position.x;
        if (_player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                _player = playerObject.transform;
        }
    }

    private void Update()
    {
        // 카메라에 처음 들어오기 전까지 대기
        if (_currentState == EnemyState.Waiting)
        {
            if (!IsInsideCamera())
                return;

            _currentState = EnemyState.Patrol;
        }

        // 플레이어와의 거리에 따른 상태 변경
        UpdateState();
    }

    private void FixedUpdate()
    {
        switch (_currentState)
        {
            case EnemyState.Waiting:
                StopMovement();
                break;

            case EnemyState.Patrol:
                Patrol();
                break;

            case EnemyState.Chase:
                Chase();
                break;
        }
    }

    // ==============================
    // State
    // ==============================

    private void UpdateState()
    {
        if (!_enableChase || _player == null)
        {
            _currentState = EnemyState.Patrol;
            return;
        }

        float distance = Vector2.Distance(
            transform.position,
            _player.position
        );

        if (_currentState == EnemyState.Patrol)
        {
            if (distance <= _detectionDistance)
                _currentState = EnemyState.Chase;
        }
        else if (_currentState == EnemyState.Chase)
        {
            if (distance > _loseTargetDistance)
                _currentState = EnemyState.Patrol;
        }
    }

    // ==============================
    // Patrol
    // ==============================

    private void Patrol()
    {
        if (!_enablePatrol)
        {
            StopMovement();
            return;
        }

        if (PatrolBlocked(_moveDirection))
        {
            int oppositeDirection = -_moveDirection;

            // 반대쪽도 이동할 수 없다면 정지
            if (PatrolBlocked(oppositeDirection))
            {
                StopMovement();
                return;
            }

            _moveDirection = oppositeDirection;
        }

        UpdateFacing();
        Move(_patrolSpeed);
    }

    private bool PatrolBlocked(int direction)
    {
        float nextDistance = (_rb.position.x - _patrolOriginX) * direction
                             + _patrolSpeed * Time.fixedDeltaTime;
        return (_patrolDistance > 0f && nextDistance > _patrolDistance)
               || IsDirectionBlocked(direction, _preventFallDuringPatrol, _patrolSpeed);
    }

    // ==============================
    // Chase
    // ==============================

    private void Chase()
    {
        if (_player == null)
        {
            StopMovement();
            return;
        }

        float differenceX =
            _player.position.x - transform.position.x;

        // 같은 X 위치에서 반복적으로 방향이 바뀌는 현상 방지
        if (Mathf.Abs(differenceX) < 0.05f)
        {
            StopMovement();
            return;
        }

        _moveDirection = differenceX > 0f ? 1 : -1;

        UpdateFacing();

        // 추격 중 벽이나 절벽에 막히면 정지
        if (IsDirectionBlocked(
            _moveDirection,
            _preventFallDuringChase,
            _chaseSpeed))
        {
            StopMovement();
            return;
        }

        Move(_chaseSpeed);
    }

    // ==============================
    // Movement
    // ==============================

    private void Move(float speed)
    {
        _rb.linearVelocity = new Vector2(
            _moveDirection * speed,
            _rb.linearVelocity.y
        );
    }

    private void StopMovement()
    {
        _rb.linearVelocity = new Vector2(
            0f,
            _rb.linearVelocity.y
        );
    }

    private void UpdateFacing()
    {
        if (_spriteRenderer == null)
            return;

        _spriteRenderer.flipX =
            _moveDirection != (int)_defaultSpriteDirection;
    }

    // ==============================
    // Environment Detection
    // ==============================

    internal bool IsDirectionBlocked(
        int direction,
        bool preventFall,
        float speed)
    {
        if (IsWallAhead(direction, speed))
            return true;

        if (preventFall && !HasGroundAhead(direction, speed))
            return true;

        return false;
    }

    private bool IsWallAhead(int direction, float speed)
    {
        Bounds bounds = _bodyCollider.bounds;

        Vector2 origin = bounds.center;

        float distance = bounds.extents.x
            + _wallCheckDistance
            + speed * Time.fixedDeltaTime;

        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            Vector2.right * direction,
            distance,
            TerrainLayers
        );

        return hit.collider != null;
    }

    private bool HasGroundAhead(int direction, float speed)
    {
        Bounds bounds = _bodyCollider.bounds;

        float offset = bounds.extents.x
            + _edgeCheckOffset
            + speed * Time.fixedDeltaTime;

        Vector2 origin = new Vector2(
            bounds.center.x + offset * direction,
            bounds.min.y + 0.05f
        );

        RaycastHit2D hit = Physics2D.Raycast(
            origin,
            Vector2.down,
            _edgeCheckDistance,
            _groundLayer
        );

        return hit.collider != null;
    }

    // ==============================
    // Camera Detection
    // ==============================

    private bool IsInsideCamera()
    {
        if (_mainCamera == null)
            return false;

        Bounds bounds = _spriteRenderer != null
            ? _spriteRenderer.bounds
            : _bodyCollider.bounds;

        Plane[] planes =
            GeometryUtility.CalculateFrustumPlanes(_mainCamera);

        return GeometryUtility.TestPlanesAABB(
            planes,
            bounds
        );
    }

    // ==============================
    // Gizmos
    // ==============================

    private void OnDrawGizmosSelected()
    {
        // 플레이어 감지 범위
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            _detectionDistance
        );

        // 추격 해제 범위
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position,
            _loseTargetDistance
        );

        Collider2D body = _bodyCollider != null
            ? _bodyCollider
            : GetComponent<Collider2D>();

        if (body == null)
            return;

        Bounds bounds = body.bounds;

        int direction = Application.isPlaying
            ? _moveDirection
            : (int)_initialDirection;

        float speed = _currentState == EnemyState.Chase
            ? _chaseSpeed
            : _patrolSpeed;

        // 벽 감지
        Gizmos.color = Color.blue;

        Vector3 wallEnd = bounds.center
            + Vector3.right * direction
            * (bounds.extents.x
                + _wallCheckDistance
                + speed * Time.fixedDeltaTime);

        Gizmos.DrawLine(bounds.center, wallEnd);

        // 절벽 감지
        Gizmos.color = Color.green;

        Vector3 edgeOrigin = new Vector3(
            bounds.center.x + direction
            * (bounds.extents.x
                + _edgeCheckOffset

                + speed * Time.fixedDeltaTime),
            bounds.min.y + 0.05f,
            bounds.center.z
        );

        Gizmos.DrawLine(
            edgeOrigin,
            edgeOrigin + Vector3.down * _edgeCheckDistance
        );
    }

    private void OnValidate()
    {
        _loseTargetDistance = Mathf.Max(
            _detectionDistance,
            _loseTargetDistance
        );
    }
}
