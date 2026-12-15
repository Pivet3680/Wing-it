using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PetTransform2D))]
public class PetLauncher2D : MonoBehaviour
{
    [Header("Launch Settings")]
    [SerializeField, Min(0f)] private float _kickLaunchSpeed = 15f;
    [SerializeField, Min(0f)] private float _dashLaunchSpeed = 20f;
    [SerializeField, Min(0f)] private float _maxLaunchDistance = 5f;
    [SerializeField, Min(0f)] private float _maxLaunchDuration = 0.6f;

    [Header("Launch Collision")]
    [SerializeField] private LayerMask _killableEnemyLayers;
    [SerializeField] private LayerMask _launchBlockingLayers;

    // 공격 판정 범위
    [SerializeField, Min(0f)] private float _hitPaddingX = 0.1f;
    [SerializeField, Min(0f)] private float _hitPaddingY = 0.2f;

    // 몬스터 검사 결과를 담을 리스트
    private readonly List<RaycastHit2D> _enemyHits = new(); 


    private static readonly int LaunchState = Animator.StringToHash("Base Layer.Launch");
    private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
    private const float ContactPoseTime = .10f / .64f;
    private InkyLaunchFeedback2D _feedback;

    private readonly List<RaycastHit2D> _launchHits = new();
    private Rigidbody2D _rb;
    private PetTransform2D _petTransform;
    private bool _kickPrepared;
    private int _launchDirection;
    private float _launchSpeed;
    private float _remainingDistance;
    private float _remainingTime;

    public bool IsLaunching { get; private set; }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _petTransform = GetComponent<PetTransform2D>();
        _feedback = GetComponent<InkyLaunchFeedback2D>();
    }

    public bool TryPrepareKick(Collider2D player, float range, out int direction)
    {
        if (!CanPrepareKick(player, range, out direction)) return false;

        _kickPrepared = true;
        PlayLaunchVisual(direction, 0f);
        return true;
    }

    // Let the tutorial check the same reach without preparing a kick or starting animation.
    internal bool CanPrepareKick(Collider2D player, float range, out int direction)
    {
        direction = 0;
        if (!CanLaunch(_kickLaunchSpeed) || _kickPrepared) return false;

        direction = _petTransform.BlockCollider.bounds.center.x >= player.bounds.center.x ? 1 : -1;
        return IsAlongside(player, direction, range);
    }

    public void LaunchPreparedKick(Collider2D player, int direction, float range)
    {
        if (!_kickPrepared) return;
        if (!CanLaunch(_kickLaunchSpeed) || !IsAlongside(player, direction, range))
        {
            CancelPreparedKick();
            return;
        }

        _kickPrepared = false;
        BeginLaunch(direction, _kickLaunchSpeed);
    }

    public void CancelPreparedKick()
    {
        if (!_kickPrepared) return;
        _kickPrepared = false;
        ResetLaunchVisual();
    }

    public bool TryLaunchFromDash(Collider2D player, Collider2D contacted, int direction)
    {
        if (!CanLaunch(_dashLaunchSpeed) || _kickPrepared || contacted.attachedRigidbody != _rb ||
            !IsAlongside(player, direction, 2f * Physics2D.defaultContactOffset))
            return false;

        PlayLaunchVisual(direction, ContactPoseTime);
        BeginLaunch(direction, _dashLaunchSpeed);
        return true;
    }

    private bool CanLaunch(float speed)
    {
        return isActiveAndEnabled && _petTransform.IsBlock && !IsLaunching &&
            speed > 0f && _maxLaunchDistance > 0f && _maxLaunchDuration > 0f;
    }

    private bool IsAlongside(Collider2D player, int direction, float range)
    {
        Bounds playerBounds = player.bounds;
        Bounds block = _petTransform.BlockCollider.bounds;
        float overlapY = Mathf.Min(playerBounds.max.y, block.max.y) -
            Mathf.Max(playerBounds.min.y, block.min.y);
        float gap = direction > 0 ? block.min.x - playerBounds.max.x : playerBounds.min.x - block.max.x;
        float contactTolerance = 2f * Physics2D.defaultContactOffset;
        return overlapY > contactTolerance && gap >= -contactTolerance && gap <= range;
    }

    private void BeginLaunch(int direction, float speed)
    {
        _petTransform.AnchorBlock();
        _launchDirection = direction;
        _launchSpeed = speed;
        _remainingDistance = _maxLaunchDistance;
        _remainingTime = _maxLaunchDuration;
        IsLaunching = true;
        if (_feedback && _petTransform.BlockAnimator &&
            _petTransform.BlockAnimator.TryGetComponent(out SpriteRenderer art))
            _feedback.Launch(art, _petTransform.BlockCollider.bounds, direction, speed);
    }

    private void FixedUpdate()
    {
        if (!IsLaunching) return;

        float stepTime = Mathf.Min(Time.fixedDeltaTime, _remainingTime);
        float distance = Mathf.Min(_launchSpeed * stepTime, _remainingDistance);
        Vector2 direction = Vector2.right * _launchDirection;
        Collider2D block = _petTransform.BlockCollider;
        Bounds bounds = block.bounds;
        // 착지 직후 바닥에 조금 겹치면 같은 CompositeCollider2D의 벽이 가려진다.
        // 벽 검사만 접촉 여유보다 높이고 실제 블록과 적중 범위는 그대로 둔다.
        float floorClearance = Mathf.Min(3f * Physics2D.defaultContactOffset, bounds.size.y * 0.1f);
        Vector2 center = (Vector2)bounds.center + Vector2.up * (floorClearance * 0.5f);
        Vector2 size = (Vector2)bounds.size - Vector2.up * floorClearance;
        ContactFilter2D filter = new() { useTriggers = true };
        filter.SetLayerMask(_launchBlockingLayers);
        Physics2D.BoxCast(center, size, 0f, direction, filter, _launchHits, distance);

        float blockingDistance = float.PositiveInfinity;
        foreach (RaycastHit2D hit in _launchHits)
        {
            if (hit.collider.attachedRigidbody == _rb || !Includes(_launchBlockingLayers, hit.collider))
                continue;

            Vector2 normal = hit.distance > 0f ? hit.normal : block.Distance(hit.collider).normal;
            if (Vector2.Dot(normal, direction) < -0.01f)
                blockingDistance = Mathf.Min(blockingDistance, hit.distance);
        }

        bool blocked = blockingDistance <= distance;
        float travel = blocked ? Mathf.Max(0f, blockingDistance - Physics2D.defaultContactOffset) : distance;
        CheckEnemyHits(bounds, direction, travel, blockingDistance);

        _rb.position += direction * travel;
        _remainingDistance -= travel;
        _remainingTime -= stepTime;
        if (blocked && _feedback && travel > 0f)
            _feedback.Bump(bounds.center + (Vector3)direction * (bounds.extents.x + travel));
        if (blocked || _remainingDistance <= 0.0001f || _remainingTime <= 0.0001f)
        {
            EndFlight();
            _petTransform.SetDefaultMode(stopLaunch: false);
        }
    }

    private void CheckEnemyHits
        (Bounds bounds, Vector2 direction, float travel, float blockingDistance)
    {
        // 잉키의 상하좌우 공격 판정 확장
        Vector2 hitSize = (Vector2)bounds.size + new Vector2(
            _hitPaddingX * 2f,
            _hitPaddingY * 2f
            );

        ContactFilter2D filter = new()
        {
            useTriggers = true
        };

        filter.SetLayerMask(_killableEnemyLayers);

        Physics2D.BoxCast(
            bounds.center,
            hitSize,
            0f,
            direction,
            filter,
            _enemyHits,
            travel
            );

        foreach(RaycastHit2D hit in _enemyHits)
        {
            if (hit.collider.attachedRigidbody == _rb ||
                hit.distance >= blockingDistance ||
                Includes(_launchBlockingLayers, hit.collider))
                continue;

            EnemyStomp enemy =
                hit.collider.GetComponentInParent<EnemyStomp>();

            if(enemy == null && hit.rigidbody != null)
            {
                enemy = hit.rigidbody.
                    GetComponentInChildren<EnemyStomp>();
            }

            if (!enemy) continue;
            // Snapshot the contact before the defeat disables the target's colliders.
            Bounds target = hit.collider.bounds;
            Vector3 point = target.center;
            point.x -= direction.x * target.extents.x;
            if (enemy.TryDefeatByBlock(direction.x, _feedback ? _feedback.HitStop : 0f) && _feedback)
                _feedback.Impact(point);
        }
    }

    private static bool Includes(LayerMask mask, Collider2D collider)
    {
        return (mask.value & (1 << collider.gameObject.layer)) != 0;
    }

    private void PlayLaunchVisual(int direction, float normalizedTime)
    {
        Animator animator = _petTransform.BlockAnimator;
        if (animator == null || !animator.HasState(0, LaunchState)) return;
        if (animator.TryGetComponent(out SpriteRenderer sprite))
            sprite.flipX = direction < 0;
        animator.Play(LaunchState, 0, normalizedTime);
    }

    private void ResetLaunchVisual()
    {
        Animator animator = _petTransform.BlockAnimator;
        if (animator == null || !animator.isActiveAndEnabled) return;
        if (animator.TryGetComponent(out SpriteRenderer sprite))
            sprite.flipX = false;
        if (animator.HasState(0, IdleState))
            animator.Play(IdleState, 0, 0f);
    }

    private void OnDisable() => StopLaunch();

    public void StopLaunch()
    {
        if (_feedback) _feedback.Clear();
        CancelPreparedKick();
        EndFlight();
    }

    private void EndFlight()
    {
        if (!IsLaunching) return;
        IsLaunching = false;
        if (_feedback) _feedback.EndFlight();
        ResetLaunchVisual();
    }
}
