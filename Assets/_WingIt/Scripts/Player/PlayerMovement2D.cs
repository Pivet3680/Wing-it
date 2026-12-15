using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

public class PlayerMovement2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 5f; // 플레이어의 이동속도 조절
    [SerializeField] private float _jumpPower = 10f;  // 플레이어의 점프 속도 조절

    [Header("Stomp Bounce Settings")]
    [FormerlySerializedAs("_stompBounceSpeed")]
    [SerializeField, Min(0f), Tooltip("추가 입력 없이 적을 밟았을 때의 수직 속도(유닛/초).")]
    private float _normalBounceVelocity = 12f;
    [SerializeField, Min(0f), Tooltip("밟는 순간 W를 새로 눌렀을 때의 수직 속도(유닛/초). 일반 반동보다 높게 설정하세요.")]
    private float _boostedBounceVelocity = 20.4f;
    [SerializeField, Min(0f), InspectorName("Pre-Stomp Input Buffer")]
    [Tooltip("밟기 전에 공중에서 새로 누른 W를 기억하는 시간(초). 지상 점프 입력은 제외됩니다.")]
    private float _preStompInputBuffer = 0.15f;
    [SerializeField, Min(0f), InspectorName("Post-Stomp Input Window")]
    [Tooltip("밟은 뒤 상승 중에 W를 새로 눌러 반동을 한 번 강화할 수 있는 시간(초).")]
    private float _postStompInputWindow = 0.10f;

    private double _stompInputUntil = -1;
    private double _stompUpgradeUntil = -1;
    private Vector2 _stompPoint;

    [Header("Hit Setting")]
    [SerializeField, Min(0f)]
    private float _knockbackX = 4f;
    [SerializeField, Min(0f)]
    private float _knockbackDuration = 0.15f;
    private bool _isknockedBack;
    private float _knockbackEndTime;
    private static readonly int HitState = Animator.StringToHash("Base Layer.Hit");
    private bool _hitFromLeft;
    public bool IsKnockedBack =>
        _isknockedBack && Time.time < _knockbackEndTime;

    [Header("Ground Check")]
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private Vector2 _checkSize = new Vector2(0.5f, 0.15f);
    [SerializeField] private LayerMask _groundLayer;

    [Header("Crouch Setting")]
    [SerializeField, Range(0.1f, 1)]
    private float _crouchHeightMultiplier = 0.5f;
    private BoxCollider2D _playerCollider;
    private Vector2 _originalColliderSize;
    private Vector2 _originalColliderOffset;
    private bool _isCrouching;

    [Header("Dash Settings")]
    [SerializeField] private float _dashSpeed = 15f;
    [SerializeField] private float _dashDistance = 3f;
    [SerializeField] private float _dashCooldown = 1f;
    [SerializeField] private float _dashMaxDuration = 0.5f;
    [SerializeField] private bool _dashDecelerates;
    private const float DashDistanceTolerance = 0.0001f;
    private const float DashInitialSpeedMultiplier = 1.9f;

    private Animator _animator;
    private Rigidbody2D _rb;
    private SpriteRenderer _spriteRenderer;
    private PlayerDashAfterimage2D _dashAfterimage;

    private static readonly int IsDashingParameter = Animator.StringToHash("isDashing");

    private bool _isGrounded;
    private bool _isDashing;

    private float _originalGravity;
    private float _nextDashTime;
    private float _dashStartX;
    private float _dashEndTime;
    private float _dashElapsed;
    private int _dashDirection;
    private Rigidbody2D _dashLaunchedBody;
    private CollisionDetectionMode2D _beforeDashCollisionDetection;

    [Header("Inky Kick")]
    [SerializeField] private PetLauncher2D _petLauncher;
    [SerializeField, Min(0f)] private float _kickRange = 0.25f;

    [SerializeField, Min(0.65f)] private float _kickInputLockTimeout = 0.9f;

    private static readonly int KickState = Animator.StringToHash("Base Layer.Kick");
    private bool _isKicking;
    private bool _kickAnimationStarted;
    private float _kickInputUnlockTime;
    private int _kickDirection;

    public int FacingDirection { get; private set; } = 1;
    public bool IsDashing => _isDashing;
    public LayerMask GroundLayers => _groundLayer;
    internal PetLauncher2D InkyLauncher => _petLauncher;
    internal bool IsKicking => _isKicking;
    internal bool CanKickInky => !_isKicking && !_isDashing && !IsKnockedBack &&
        _petLauncher != null && _petLauncher.CanPrepareKick(_playerCollider, _kickRange, out _);

    public int _aimDirection = 1;

    private static readonly int StompBoostState = Animator.StringToHash("Base Layer.StompBoost");
    private static readonly int RunJumpPhaseHash = Animator.StringToHash("RunJumpPhase");
    private static readonly int RunJumpStateHash = Animator.StringToHash("Base Layer.RunJump");
    private static readonly int ShootingStateHash =
        Animator.StringToHash("Base Layer.Shooting");

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _dashAfterimage = GetComponent<PlayerDashAfterimage2D>();

        _originalGravity = _rb.gravityScale;

        _playerCollider = GetComponent<BoxCollider2D>();

        _originalColliderSize = _playerCollider.size;
        _originalColliderOffset = _playerCollider.offset;
    }

    private void Update()
    {
        // 넉백 중에는 일반 이동 및 점프 입력 차단
        if (_isknockedBack)
        {
            if (Time.time < _knockbackEndTime) return;

            _isknockedBack = false;
        }

        // 대시 중 일반 이동과 점프 차단
        if (_isDashing)
            return;

        if (Time.timeScale == 0f)
        {
            ClearStompTiming();
            return;
        }

        // 바닥 감지
        _isGrounded = Physics2D.OverlapBox(
            _groundCheck.position,
            _checkSize,
            0f,
            _groundLayer
        );

        if (_isGrounded)
            ClearStompTiming();
        else if (_rb.linearVelocityY <= 0f)
            _stompUpgradeUntil = -1;

        if (_animator != null)
        {
            // Before the next physics step the ground probe can still overlap the takeoff point.
            int state = _animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            bool takingOff = _isGrounded && _rb.linearVelocityY > 0f &&
                (state == RunJumpStateHash || state == StompBoostState);
            bool grounded = _isGrounded && !takingOff;
            _animator.SetBool("isGrounded", grounded);

            // The apex is halfway through the pose sequence. Long drops hold the last pose.
            float phase = grounded ? 0f : Mathf.InverseLerp(_jumpPower, -_jumpPower, _rb.linearVelocityY);
            _animator.SetFloat(RunJumpPhaseHash, phase);
        }

        UpdateKickInputLock();

        if (_isKicking || Keyboard.current == null)
            return;

        float horizontal = 0f;

        if (Keyboard.current.aKey.isPressed)
            horizontal = -1f;

        if (Keyboard.current.dKey.isPressed)
            horizontal = 1f;

        bool isRunning = horizontal != 0f;

        bool wantsCrouch = Keyboard.current.sKey.isPressed && _isGrounded;

        SetCrouch(wantsCrouch);

        if (_animator != null)
            _animator.SetBool("isRunning", isRunning);

        if (horizontal != 0f)
            Face(horizontal > 0f ? 1 : -1);

        // Space 한 번으로 발차기와 대시 중 하나만 실행한다.
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (TryStartKick()) return;
            if (Time.time >= _nextDashTime)
            {
                StartDash();
                return;
            }
        }

        // 일반 이동
        _rb.linearVelocityX = horizontal * _moveSpeed;

        if (!Keyboard.current.wKey.wasPressedThisFrame || _isCrouching)
            return;

        if (_isGrounded)
        {
            _rb.linearVelocityY = _jumpPower;
            _animator.SetTrigger("isJumping");
        }
        else if (Time.timeAsDouble <= _stompUpgradeUntil)
        {
            // 이미 오른 높이를 빼서 늦게 눌러도 같은 정점에 도달한다.
            float rise = Mathf.Max(0f, _playerCollider.bounds.min.y - _stompPoint.y);
            BoostStomp(rise);
        }
        else if (_preStompInputBuffer > 0f)
        {
            _stompInputUntil = Time.timeAsDouble + _preStompInputBuffer;
        }
    }

    internal void BounceFromStomp()
    {
        double now = Time.fixedTimeAsDouble;
        _stompPoint = new Vector2(_rb.position.x, _playerCollider.bounds.min.y);
        if (now <= _stompInputUntil)
        {
            BoostStomp(0f);
            return;
        }

        _rb.linearVelocityY = _normalBounceVelocity;
        _stompUpgradeUntil = _postStompInputWindow > 0f ? now + _postStompInputWindow : -1;
    }

    private void BoostStomp(float rise)
    {
        ClearStompTiming();
        float gravity = Mathf.Abs(Physics2D.gravity.y * _rb.gravityScale);
        float speedSquared = _boostedBounceVelocity * _boostedBounceVelocity - 2f * gravity * rise;
        _rb.linearVelocityY = Mathf.Sqrt(Mathf.Max(0f, speedSquared));

        if (_animator != null && _animator.isActiveAndEnabled && !_isKicking && !_isDashing && !_isknockedBack)
            _animator.Play(StompBoostState, 0, 0f);

        if (TryGetComponent(out PlayerDustVFX2D dust))
            dust.EmitStompBoost(_stompPoint);
    }

    private void ClearStompTiming()
    {
        _stompInputUntil = _stompUpgradeUntil = -1;
    }

    private void LateUpdate()
    {
        if(_spriteRenderer == null || _animator == null)
        {
            return;
        }

        int state = _animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        if (state == HitState)
        {
            // Face the impact without changing the direction used by movement or dashing.
            _spriteRenderer.flipX = _hitFromLeft;
            return;
        }

        bool isShooting = state == ShootingStateHash;

        if(isShooting && !_isDashing && !_isKicking 
            && !_isCrouching && !_isknockedBack)
        {
            _spriteRenderer.flipX = _aimDirection < 0;
        }
        else
        {
            _spriteRenderer.flipX = FacingDirection < 0;
        }
    }

    private void Face(int direction)
    {
        FacingDirection = direction;
    }

    private bool TryStartKick()
    {
        if (_petLauncher == null || _animator == null || !_animator.HasState(0, KickState) ||
            !_petLauncher.TryPrepareKick(_playerCollider, _kickRange, out _kickDirection))
            return false;

        ClearStompTiming();
        _isKicking = true;
        _kickAnimationStarted = false;
        _kickInputUnlockTime = Time.time + _kickInputLockTimeout;
        Face(_kickDirection);
        _rb.linearVelocityX = 0f;
        _animator.SetBool("isRunning", false);
        _animator.Play(KickState, 0, 0f);
        return true;
    }

    // InkyLaunchKick의 부츠 접촉 프레임에서 호출한다.
    public void OnInkyKickContact()
    {
        if (_isKicking && _petLauncher != null)
            _petLauncher.LaunchPreparedKick(_playerCollider, _kickDirection, _kickRange);
    }

    // InkyLaunchKick의 회수 동작이 끝날 때 호출한다.
    public void FinishInkyKick()
    {
        if (!_isKicking) return;
        _isKicking = false;
        _kickAnimationStarted = false;
        _kickInputUnlockTime = 0f;
        _petLauncher?.CancelPreparedKick();
    }

    private void UpdateKickInputLock()
    {
        if (!_isKicking)
            return;

        // FinishInkyKick normally arrives at the recovery animation event.
        // If the state is interrupted or its event never arrives, restore input.
        if (Time.time >= _kickInputUnlockTime || _animator == null || !_animator.isActiveAndEnabled)
        {
            FinishInkyKick();
            return;
        }

        bool isInKick = _animator.GetCurrentAnimatorStateInfo(0).fullPathHash == KickState ||
            (_animator.IsInTransition(0) &&
             _animator.GetNextAnimatorStateInfo(0).fullPathHash == KickState);

        if (isInKick)
            _kickAnimationStarted = true;
        else if (_kickAnimationStarted)
            FinishInkyKick();
    }

    private void OnCollisionEnter2D(Collision2D collision) => HandleDashCollision(collision);

    private void OnCollisionStay2D(Collision2D collision) => HandleDashCollision(collision);

    private void HandleDashCollision(Collision2D collision)
    {
        if (!_isDashing)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contact = collision.GetContact(i);
            if (contact.normal.x * _dashDirection >= -0.75f || TryDashThroughBlock(contact.collider))
                continue;

            StopDash();
            return;
        }
    }

    private bool TryDashThroughBlock(Collider2D obstacle)
    {
        if (_petLauncher == null)
            return false;

        // 이미 발사한 블록은 이동하는 동안 계속 닿을 수 있다.
        if (_dashLaunchedBody != null)
            return obstacle.attachedRigidbody == _dashLaunchedBody && _petLauncher.IsLaunching;

        if (!_petLauncher.TryLaunchFromDash(_playerCollider, obstacle, _dashDirection))
            return false;

        _dashLaunchedBody = obstacle.attachedRigidbody;
        return true;
    }

    private void FixedUpdate()
    {
        if (!_isDashing)
            return;

        _dashAfterimage?.Sample(_rb.position);

        // 대시 시작 위치에서 얼마나 이동했는지 계산
        float movedDistance =
            Mathf.Abs(_rb.position.x - _dashStartX);

        float remainingDistance = _dashDistance - movedDistance;

        // 목표 거리 도달 또는 제한 시간 초과
        if (remainingDistance <= DashDistanceTolerance ||
            Time.time >= _dashEndTime)
        {
            StopDash();
            return;
        }

        float step = Time.fixedDeltaTime;
        float speed = _dashSpeed;
        if (_dashDecelerates)
        {
            _dashElapsed += step;
            float progress = Mathf.Clamp01(_dashElapsed * _dashSpeed / _dashDistance);
            // 경과 시간 1/3과 2/3 지점에서 각각 전체 거리의 52%, 84%를 이동한다.
            float distanceFraction = progress * (DashInitialSpeedMultiplier + progress * (-1.08f + 0.18f * progress));
            float targetDistance = _dashDistance * distanceFraction;
            speed = Mathf.Max(0f, (targetDistance - movedDistance) / step);
        }
        speed = Mathf.Min(speed, remainingDistance / step);

        // 대시 중 수직 속도는 0으로 유지한다.
        _rb.linearVelocity = new Vector2(
            _dashDirection * speed,
            0f
        );
    }

    public void ResetAfterRespawn()
    {
        ClearStompTiming();
        if (_isDashing)
            StopDash();
        _dashAfterimage?.Clear();

        FinishInkyKick();
        _isknockedBack = false;
        SetCrouch(false);
        if (_animator != null)
        {
            _animator.ResetTrigger("Hit");
            int state = _animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            if (state == HitState || state == StompBoostState)
                _animator.Play("Base Layer.Idle", 0, 0f);
        }
    }

    public void TakeHit(Vector2 enemyPosition)
    {
        ClearStompTiming();
        // 대시 중이라면, 대시 종료
        if (_isDashing)
            StopDash();

        // 잉키 발차기 중이라면, 발차기 종료
        FinishInkyKick();

        // 넉백 및 경직 상태 설정
        _knockbackEndTime = Time.time + _knockbackDuration;
        _isknockedBack = true;

        // 몬스터의 반대 방향으로 넉백
        float offsetX = transform.position.x - enemyPosition.x;

        float direction = Mathf.Abs(offsetX) < 0.01f
            ? -FacingDirection
            : Mathf.Sign(offsetX);

        // 수평 넉백만 적용
        _rb.linearVelocityX = direction * _knockbackX;

        // 피격 애니메이션 재생
        if(_animator != null)
        {
            _animator.SetBool("isRunning", false);

            _animator.ResetTrigger("isJumping");
            _animator.ResetTrigger("Shoot");

            _hitFromLeft = direction > 0f;
            if (TryGetComponent(out PlayerDustVFX2D dust))
                dust.BeginHit(_hitFromLeft);

            // An uninterruptible jump blend would otherwise outlast the knockback.
            if (_animator.IsInTransition(0))
                _animator.Play(HitState, 0, 0f);
            else
                _animator.SetTrigger("Hit");
        }
    }
    private void StartDash()
    {
        ClearStompTiming();
        _isDashing = true;
        _dashLaunchedBody = null;
        _beforeDashCollisionDetection = _rb.collisionDetectionMode;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        _dashDirection = FacingDirection;
        _dashStartX = _rb.position.x;
        _dashEndTime = Time.time + _dashMaxDuration;
        _dashElapsed = 0f;
        _nextDashTime = Time.time + _dashCooldown;

        // 중력 제거
        _rb.gravityScale = 0f;

        // 시작 순간에도 대시 속도 적용
        float initialSpeed = _dashDecelerates ? _dashSpeed * DashInitialSpeedMultiplier : _dashSpeed;
        _rb.linearVelocity = new Vector2(
            _dashDirection * initialSpeed,
            0f
        );

        // 대시 애니메이션
        if (_animator != null)
        {
            _animator.SetBool("isRunning", false);
            _animator.ResetTrigger("isJumping");
            _animator.SetBool(IsDashingParameter, true);
        }

        _dashAfterimage?.Begin(_rb.position, _dashDirection);
    }

    private void StopDash()
    {
        _isDashing = false;
        if (_animator != null)
            _animator.SetBool(IsDashingParameter, false);

        _dashAfterimage?.Sample(_rb.position);

        // 중력 복원
        _rb.gravityScale = _originalGravity;
        _rb.collisionDetectionMode = _beforeDashCollisionDetection;

        // 대시 속도 제거
        _rb.linearVelocity = Vector2.zero;
    }

    private void SetCrouch(bool crouch)
    {
        if (_isCrouching == crouch) return;

        _isCrouching = crouch;

        if (_isCrouching)
        {
            float newHeight =
                _originalColliderSize.y * _crouchHeightMultiplier;

            float heightDifference =
                _originalColliderSize.y - newHeight;

            _playerCollider.size = new Vector2(
                _originalColliderSize.x,
                newHeight);

            _playerCollider.offset = new Vector2(
                _originalColliderOffset.x,
                _originalColliderOffset.y - heightDifference / 2f);
        }
        else
        {
            _playerCollider.size = _originalColliderSize;
            _playerCollider.offset = _originalColliderOffset;
        }

        if (_animator != null)
        {
            _animator.SetBool("isCrouching", _isCrouching);
        }
    }

    private void OnDisable()
    {
        ClearStompTiming();
        if (_isDashing) StopDash();
        FinishInkyKick();
    }

    private void OnDrawGizmosSelected()
    {
        if (_groundCheck == null)
            return;

        Gizmos.color = _isGrounded ? Color.green : Color.red;

        Gizmos.DrawWireCube(
            _groundCheck.position,
            _checkSize
        );
    }

    public void SetAimDirection(Vector2 direction)
    {
        float horizontal = direction.normalized.x;

        if(horizontal < -0.05f)
        {
            _aimDirection = -1;
        }
        else if (horizontal > 0.05f)
        {
            _aimDirection = 1;
        }
        else
        {
            _aimDirection = _spriteRenderer.flipX ? -1 : 1;
        }
    }
}
