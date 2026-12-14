using System.Collections;
using UnityEngine;

public class EnemyStomp : MonoBehaviour
{
    [Header("Enemy References")]
    [SerializeField] private GameObject _enemyRoot;
    [SerializeField] private Animator _enemyAnimator;
    [SerializeField] private Collider2D _bodyCollider;

    [Header("Stomp Settings")]
    [SerializeField] private float _minimumFallSpeed = 0.1f;
    [SerializeField] private float _hitAnimationDuration = 0.5f;

    [Header("Block Defeat")]
    [SerializeField, Min(0f)] private float _blockLaunchSpeed = 6.5f;
    [SerializeField, Min(0f)] private float _blockLiftSpeed = 5.3f;
    [SerializeField, Min(0f)] private float _blockFallAcceleration = 24f;
    [SerializeField, Min(0f)] private float _blockSpinSpeed = 270f;
    [SerializeField, Min(0.01f)] private float _blockFlightDuration = 0.48f;

    private bool _isDead;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isDead) return;

        PlayerMovement2D player =
            other.GetComponent<PlayerMovement2D>();

        if (player == null) return;

        Rigidbody2D playerRb =
            player.GetComponent<Rigidbody2D>();

        if (playerRb == null) return;

        // 내려오는 중일 때만 밟기 가능
        if (playerRb.linearVelocityY >= -_minimumFallSpeed) 
            return;

        // 플레이어의 발이 몬스터 몸체 위쪽에 있는 경우에만 밟기 성공
        if(_bodyCollider != null)
        {
            float playerFeet = other.bounds.min.y;
            float enemyTop = _bodyCollider.bounds.max.y;

            if (playerFeet < enemyTop - 0.15f) return;
        }

        Bounce(player);
    }

    // A fast fall can cross the head trigger and hit the solid body in one physics step.
    internal bool TryTopContact(Collision2D hit)
    {
        if (_isDead || !hit.collider.TryGetComponent(out PlayerMovement2D player) ||
            hit.relativeVelocity.y >= -_minimumFallSpeed || !_bodyCollider ||
            hit.collider.bounds.min.y < _bodyCollider.bounds.max.y - .15f)
            return false;
        for (int i = 0; i < hit.contactCount; i++)
            if (hit.GetContact(i).normal.y < -.7f)
                return Bounce(player);
        return false;
    }

    private bool Bounce(PlayerMovement2D player)
    {
        if (!TryDefeat()) return false;
        player.BounceFromStomp();
        return true;
    }

    public bool TryDefeat()
    {
        if (_isDead || !gameObject.activeInHierarchy || _enemyRoot == null)
            return false;

        if (_enemyRoot.TryGetComponent(out EnemyHealth2D health) && !health.TryMarkDead())
            return false;
        _isDead = true;
        StartCoroutine(Die());
        return true;
    }

    public bool TryDefeatByBlock(float horizontalDirection)
    {
        if (_isDead || !gameObject.activeInHierarchy || _enemyRoot == null)
            return false;

        if (_enemyRoot.TryGetComponent(out EnemyHealth2D health) && !health.TryMarkDead())
            return false;

        _isDead = true;
        StartCoroutine(Die(Mathf.Sign(horizontalDirection)));
        return true;
    }

    private IEnumerator Die(float launchDirection = 0f)
    {
        // 몬스터의 모든 충돌 판정 비활성화
        Collider2D[] colliders =
            _enemyRoot.GetComponentsInChildren<Collider2D>();

        foreach(Collider2D col in colliders)
        {
            col.enabled = false;
        }

        // 사망 후 물리 이동 중단
        Rigidbody2D enemyRb =
            _enemyRoot.GetComponent<Rigidbody2D>();

        if(enemyRb != null)
        {
            enemyRb.linearVelocity = Vector2.zero;
            enemyRb.simulated = false;
        }

        // 피격 애니메이션 재생
        if(_enemyAnimator != null)
        {
            _enemyAnimator.SetTrigger("Hit");
        }

        // 애니메이션이 끝날 때까지 대기
        if (launchDirection != 0f)
        {
            // The enemy is already defeated; only the visual motion continues.
            if (_enemyRoot.TryGetComponent(out EnemyMovement2D movement))
                movement.enabled = false;

            Transform root = _enemyRoot.transform;
            Vector3 origin = root.position;
            Quaternion initialRotation = root.rotation;
            float elapsed = 0f;

            while (root != null && elapsed < _blockFlightDuration)
            {
                yield return null;
                if (root == null)
                    yield break;

                elapsed = Mathf.Min(elapsed + Time.deltaTime, _blockFlightDuration);
                float x = launchDirection * _blockLaunchSpeed * elapsed;
                float y = _blockLiftSpeed * elapsed -
                    0.5f * _blockFallAcceleration * elapsed * elapsed;
                root.SetPositionAndRotation(
                    origin + new Vector3(x, y, 0f),
                    Quaternion.AngleAxis(-launchDirection * _blockSpinSpeed * elapsed, Vector3.forward) *
                        initialRotation);
            }

            Destroy(_enemyRoot);
            yield break;
        }

        yield return new WaitForSeconds(
            _hitAnimationDuration);

        // 몬스터 제거
        Destroy(_enemyRoot);
    }


}
