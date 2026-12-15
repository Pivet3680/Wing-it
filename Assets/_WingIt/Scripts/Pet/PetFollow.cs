using UnityEngine;

public class PetFollow : MonoBehaviour
{
    [SerializeField] private Transform _playerTransform;
    [Header("Follow settings")]
    [SerializeField] private float _moveSpeed = 4f;
    [SerializeField] private Vector2 _follwOffset = new Vector2(-2f, 1f);
    [SerializeField] private float _smoothTime = 0.15f;
    [SerializeField, Min(0f)] private float _catchUpDistance = 3f;
    [SerializeField, Min(0.1f)] private float _speedDoublingDistance = 2f;
    [SerializeField, Min(1f)] private float _maxSpeedMultiplier = 8f;

    [Header("Floating Settings")]
    [SerializeField] private float _floatHeight = 0.15f;
    [SerializeField] private float _floatSpeed = 2f;
    [SerializeField] private SpriteRenderer _petSpriteRenderer;
    private Vector2 _velocity;
    private int _facingDirection = 1;
    private PlayerMovement2D _playerMovement;

    private void Awake()
    {
        _playerMovement = _playerTransform.GetComponent<PlayerMovement2D>();
    }

    private void OnEnable()
    {
        // 블록 변신 전의 추적 속도가 복귀 방향에 영향을 주지 않게 한다.
        _velocity = Vector2.zero;
    }

    public void SnapToPlayer()
    {
        _velocity = Vector2.zero;
        Vector2 target = FollowPosition(_playerMovement.FacingDirection);
        transform.position = new Vector3(target.x, target.y, transform.position.z);
    }

    private Vector2 FollowPosition(int facingDirection)
    {
        Vector2 offset = new Vector2(-facingDirection * _follwOffset.x, _follwOffset.y);
        offset.y += Mathf.Sin(Time.time * _floatSpeed) * _floatHeight;
        return (Vector2)_playerTransform.position + offset;
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f) return;

        if (_playerTransform == null) return;

        _facingDirection = _playerMovement.FacingDirection;

        Vector2 targetPosition = FollowPosition(_facingDirection);
        float distance = Vector2.Distance(transform.position, _playerTransform.position);
        float extraDistance = Mathf.Max(0f, distance - _catchUpDistance);
        float speedMultiplier = Mathf.Min(_maxSpeedMultiplier,
            Mathf.Pow(2f, extraDistance / _speedDoublingDistance));

        Vector2 nextPosition = Vector2.SmoothDamp(
            transform.position,
            targetPosition,
            ref _velocity,
            _smoothTime,
            _moveSpeed * speedMultiplier,
            Time.deltaTime
            );

        _petSpriteRenderer.flipX = _facingDirection == -1;

        transform.position = new Vector3(
            nextPosition.x,
            nextPosition.y,
            transform.position.z
            );
    }

}
