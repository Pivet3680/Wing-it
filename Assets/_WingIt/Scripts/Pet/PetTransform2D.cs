
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PetTransform2D : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private GameObject _defaultVisual;
    [SerializeField] private GameObject _blockVisual;

    [Header("Follow")]
    [SerializeField] private PetFollow _petFollow;

    [Header("Block Physics")]
    [SerializeField] private bool _blockModeEnabled = true;
    [SerializeField] private bool _assistBlockPlacement;
    [SerializeField] private float _blockGravity = 3f;

    [Header("Enemy Push Off")]
    [SerializeField, Min(0f)] private float _enemyPushOffSpeed = 10f;
    [SerializeField, Min(0f)] private float _enemyPushOffClearance = 0.04f;

    private readonly List<Collider2D> _enemyOverlaps = new();
    private readonly List<RaycastHit2D> _enemyPushHits = new();
    private readonly HashSet<Rigidbody2D> _pushedEnemies = new();
    private ContactFilter2D _enemyPushFilter;

    [Header("Block Cooldown")]
    [SerializeField, Min(0f)]
    private float _blockCooldown = 2f;

    private float _nextBlockTime;

    // 남은 쿨타임
    public float RemainingCooldown =>
        Mathf.Max(0f, _nextBlockTime - Time.time);

    // 블록 생성 가능여부
    public bool BlockModeEnabled => _blockModeEnabled;
    public bool CanCreateBlock =>
        _blockModeEnabled && !_isBlock && RemainingCooldown <= 0f;

    // 쿨타임 UI에 사용할 값(0 ~ 1)
    public float CooldownProgress =>
        _blockCooldown > 0f
        ? 1f - Mathf.Clamp01(RemainingCooldown / _blockCooldown)
        : 1f;

    private Rigidbody2D _rb;
    private BoxCollider2D _collider;
    private BoxCollider2D _blockVisualCollider;
    private PetLauncher2D _launcher;
    private Camera _mainCamera;
    private SpriteRenderer _blockRenderer;
    private readonly Plane[] _cameraPlanes = new Plane[6];
    private bool _isBlock;
    private int _groundLayer;
    public bool IsBlock => _isBlock;
    public Animator BlockAnimator { get; private set; }
    public BoxCollider2D BlockCollider => _blockVisualCollider != null &&
        _blockVisualCollider.isActiveAndEnabled ? _blockVisualCollider : _collider;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<BoxCollider2D>();
        _blockVisualCollider = _blockVisual.GetComponent<BoxCollider2D>();
        _blockRenderer = _blockVisual.GetComponent<SpriteRenderer>();
        BlockAnimator = _blockVisual.GetComponent<Animator>();
        _launcher = GetComponent<PetLauncher2D>();
        _mainCamera = Camera.main;
        _groundLayer = LayerMask.NameToLayer("Ground");
        _enemyPushFilter = new ContactFilter2D { useTriggers = false };
        _enemyPushFilter.SetLayerMask(LayerMask.GetMask("Enemy", "InkyDefeatable", "InkyBlocker"));

        _petFollow = GetComponent<PetFollow>();

        SetDefaultMode();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (Mouse.current == null)
            return;

        if (!Mouse.current.middleButton.wasPressedThisFrame)
            return;

        if (_isBlock)
        {
            SetDefaultMode();
            return;
        }

        // 쿨타임 중이라면, 블록 생성 불가
        if (!CanCreateBlock)
            return;

        Vector2 mousePosition =
            Mouse.current.position.ReadValue();

        Vector3 worldPosition =
            _mainCamera.ScreenToWorldPoint(
                new Vector3(
                    mousePosition.x,
                    mousePosition.y
                    - _mainCamera.transform.position.z
                    )
                );

        Vector2 target = worldPosition;
        if (!_assistBlockPlacement || TryPlaceBlock(ref target))
            SetBlockMode(target);
    }

    private void LateUpdate()
    {
        if (!_isBlock || Time.timeScale == 0f)
            return;

        if (!_mainCamera || !_mainCamera.isActiveAndEnabled)
            _mainCamera = Camera.main;
        if (!_mainCamera)
            return;

        // 블록 그림이 화면 가장자리에 걸쳐 있는 동안은 발판을 유지한다.
        Bounds bounds = _blockRenderer && _blockRenderer.sprite
            ? _blockRenderer.bounds : BlockCollider.bounds;
        GeometryUtility.CalculateFrustumPlanes(_mainCamera, _cameraPlanes);
        if (!GeometryUtility.TestPlanesAABB(_cameraPlanes, bounds))
            SetDefaultMode();
    }

    // At a step, nudge the requested position clear of the riser and turf.
    private bool TryPlaceBlock(ref Vector2 target)
    {
        BoxCollider2D box = _blockVisualCollider ? _blockVisualCollider : _collider;
        Vector2 size = Vector2.Scale(box.size, box.transform.lossyScale);
        Vector2 offset = Vector2.Scale(box.offset, box.transform.lossyScale);
        size += Vector2.one * .08f;
        int solid = LayerMask.GetMask("Ground", "Player");
        for (int ring = 0; ring <= 10; ring++)
        {
            for (int dx = -ring; dx <= ring; dx++)
            {
                Vector2 point = target + new Vector2(dx, ring - Mathf.Abs(dx)) * .25f;
                if (Physics2D.OverlapBox(point + offset, size, 0f, solid)) continue;
                target = point;
                return true;
            }
        }
        return false;
    }

    private void SetBlockMode(Vector2 targetPosition)
    {
        _isBlock = true;

        // 기존 따라오기 중지
        if (_petFollow != null)
            _petFollow.enabled = false;

        // 기존 물리 상태 초기화
        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.constraints = RigidbodyConstraints2D.None;
        _rb.gravityScale = 0f;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;

        // 마우스로 지정한 위치에 이동
        _rb.position = targetPosition;
        _rb.SetRotation(0f);

        // 스프라이트 전환
        _defaultVisual.SetActive(false);
        _blockVisual.SetActive(true);

        // 블록 물리 설정
        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.gravityScale = _blockGravity;

        // X축 고정, 회전 방지
        _rb.constraints = RigidbodyConstraints2D.FreezePositionX |
            RigidbodyConstraints2D.FreezeRotation;

        _collider.enabled = true;
    }

    private void FixedUpdate()
    {
        if (!_isBlock || _enemyPushOffSpeed <= 0f || (_launcher != null && _launcher.IsLaunching))
            return;

        BoxCollider2D block = BlockCollider;
        if (block == null || !block.isActiveAndEnabled)
            return;

        Bounds blockBounds = block.bounds;
        // Check the volume and a thin strip above it, where resting bodies
        // can be separated from the surface by the physics contact offset.
        float topPadding = 2f * Physics2D.defaultContactOffset;
        Vector2 center = (Vector2)blockBounds.center + Vector2.up * (topPadding * 0.5f);
        Vector2 size = (Vector2)blockBounds.size + Vector2.up * topPadding;
        Physics2D.OverlapBox(center, size, 0f, _enemyPushFilter, _enemyOverlaps);
        _pushedEnemies.Clear();

        foreach (Collider2D candidate in _enemyOverlaps)
        {
            if (candidate == null || candidate.isTrigger)
                continue;

            Rigidbody2D enemy = candidate.attachedRigidbody;
            if (enemy == null || enemy == _rb || !enemy.simulated ||
                enemy.bodyType != RigidbodyType2D.Dynamic ||
                (enemy.constraints & RigidbodyConstraints2D.FreezePositionX) != 0 ||
                _pushedEnemies.Contains(enemy))
                continue;

            Bounds body = candidate.bounds;
            float leftExit = body.max.x - blockBounds.min.x;
            float rightExit = blockBounds.max.x - body.min.x;
            if (leftExit <= 0f || rightExit <= 0f || body.max.y <= blockBounds.min.y ||
                body.min.y > blockBounds.max.y + topPadding)
                continue;

            // Touching vertical sides does not count. A body strictly inside the
            // volume (e.g. summoned over it), or sitting on top, does.
            bool overlaps = body.min.y < blockBounds.max.y - topPadding;
            bool onTop = body.center.y > blockBounds.center.y;
            if (!overlaps && !onTop)
                continue;

            int direction = leftExit < rightExit ? -1 : 1;
            float preferred = (direction < 0 ? leftExit : rightExit) + _enemyPushOffClearance;
            float other = (direction < 0 ? rightExit : leftExit) + _enemyPushOffClearance;
            float clear = GetPushClearance(enemy, candidate.gameObject.layer, direction, preferred);

            if (clear < preferred)
            {
                float alternate = GetPushClearance(enemy, candidate.gameObject.layer, -direction, other);
                if (alternate >= other)
                {
                    direction = -direction;
                    clear = alternate;
                }
            }

            float step = Mathf.Min(clear, _enemyPushOffSpeed * Time.fixedDeltaTime);
            if (step <= 0f)
                continue;

            // Move separately from the enemy's walk velocity so its AI cannot
            // cancel the push on the same physics step.
            enemy.position += Vector2.right * (direction * step);
            _pushedEnemies.Add(enemy);
        }
    }

    private float GetPushClearance(Rigidbody2D enemy, int layer, int direction, float distance)
    {
        Vector2 axis = Vector2.right * direction;
        ContactFilter2D filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(Physics2D.GetLayerCollisionMask(layer));
        enemy.Cast(axis, filter, _enemyPushHits, distance);
        float allowed = distance;
        foreach (RaycastHit2D hit in _enemyPushHits)
        {
            Collider2D obstacle = hit.collider;
            if (obstacle == null || obstacle.attachedRigidbody == _rb ||
                obstacle.attachedRigidbody == enemy || Vector2.Dot(hit.normal, axis) >= -0.1f)
                continue;

            allowed = Mathf.Min(allowed, Mathf.Max(0f, hit.distance - Physics2D.defaultContactOffset));
        }
        return allowed;
    }

    private void OnCollisionEnter2D(Collision2D collision) => AnchorOnGround(collision);

    private void OnCollisionStay2D(Collision2D collision) => AnchorOnGround(collision);

    private void AnchorOnGround(Collision2D collision)
    {
        if (!_isBlock || _rb.bodyType != RigidbodyType2D.Dynamic ||
            collision.gameObject.layer != _groundLayer)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                AnchorBlock();
                return;
            }
        }
    }

    // 소환한 블록이 지형에 안착하거나 발사를 시작하면 위치를 직접 제어한다.
    public void AnchorBlock()
    {
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        _rb.gravityScale = 0f;
        _rb.bodyType = RigidbodyType2D.Kinematic;
    }


    internal SpriteRenderer PrepareForPage()
    {
        // Keep the current position, including a kick in progress, for the entrance arc.
        if (_isBlock) SetDefaultMode();
        _launcher?.StopLaunch();
        if (_launcher) _launcher.enabled = false;
        if (_petFollow) _petFollow.enabled = false;
        enabled = false;
        _rb.simulated = false;
        if (_defaultVisual.TryGetComponent(out Animator animator)) animator.enabled = false;
        return _defaultVisual.GetComponent<SpriteRenderer>();
    }

    public void ReturnToPlayerAfterRespawn()
    {
        if (_isBlock)
            SetDefaultMode();

        _petFollow?.SnapToPlayer();
    }

    internal void SetDefaultMode(bool stopLaunch = true)
    {
        // 블록 상태에서 복귀할 때만 쿨타임 시작
        if (_isBlock)
        {
            _nextBlockTime = Time.time + _blockCooldown;
        }

        // 기본형으로 상태 변경
        _isBlock = false;

        // 정상 종료 시 마지막 타격의 파편과 소리는 끝까지 재생한다.
        if (stopLaunch)
            _launcher?.StopLaunch();

        _rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        // 블록 물리 해제
        _collider.enabled = false;

        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.gravityScale = 0f;
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;

        // 기본형 스프라이트 복귀
        _blockVisual.SetActive(false);
        _defaultVisual.SetActive(true);

        // 따라오기 재개
        if (_petFollow != null)
            _petFollow.enabled = true;
    }

}
