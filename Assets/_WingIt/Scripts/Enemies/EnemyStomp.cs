using System.Collections;
using UnityEngine;

public class EnemyStomp : MonoBehaviour
{
    private static readonly int Launched = Animator.StringToHash("Base Layer.Launched");

    [Header("Enemy References")]
    [SerializeField] private GameObject _enemyRoot;
    [SerializeField] private Animator _enemyAnimator;
    [SerializeField] private Collider2D _bodyCollider;

    [Header("Stomp Settings")]
    [SerializeField, Tooltip("끄면 머리를 밟아도 반동이 생기지 않고 몸통 접촉 피해가 적용됩니다.")]
    private bool _canBeStomped = true;
    [SerializeField] private float _minimumFallSpeed = 0.1f;
    [SerializeField] private float _hitAnimationDuration = 0.5f;

    [Header("Block Defeat")]
    [SerializeField, Min(0f), Tooltip("잉키에게 맞은 적의 수평 비행 속도(유닛/초).")] private float _blockLaunchSpeed = 6.5f;
    [SerializeField, Min(0f), Tooltip("처치 직후 위로 튀는 속도(유닛/초).")] private float _blockLiftSpeed = 5.3f;
    [SerializeField, Min(0f), Tooltip("처치 연출의 하강 가속도(유닛/초²).")] private float _blockFallAcceleration = 24f;
    [SerializeField, Min(0f), Tooltip("날아가면서 회전하는 속도(도/초).")] private float _blockSpinSpeed = 270f;
    [SerializeField, Min(0.01f), Tooltip("정지 연출 이후 적이 사라지기까지의 비행 시간(초).")] private float _blockFlightDuration = 0.48f;

    private bool _isDead;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isDead || !_canBeStomped) return;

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

            float depth = enemyTop - playerFeet;
            if (depth > 0f && (_bodyCollider.excludeLayers.value & (1 << other.gameObject.layer)) != 0)
            {
                // A pass-through shell has no solid contact to stop a fast fall at its top.
                // Only correct a crossing from above during this physics step.
                if (depth > -playerRb.linearVelocityY * Time.fixedDeltaTime) return;
                playerRb.position += Vector2.up * depth;
            }
            else if (depth > 0.15f) return;
        }

        Bounce(player);
    }

    // A fast fall can cross the head trigger and hit the solid body in one physics step.
    internal bool TryTopContact(Collision2D hit)
    {
        if (_isDead || !_canBeStomped || !hit.collider.TryGetComponent(out PlayerMovement2D player) ||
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
        if (_enemyRoot && _enemyRoot.TryGetComponent(out EnemyHealth2D health) && health.Defense != null)
        {
            if (health.IsDead) return false;
            health.Defense.DefendStomp(player);
            return true;
        }
        // TryDefeat disables the collider immediately and also handles shot defeats.
        Bounds body = _bodyCollider ? _bodyCollider.bounds : new Bounds(transform.position, Vector3.zero);
        if (!TryDefeat()) return false;
        EnemyImpact2D.Stomp(new Vector2(body.center.x, body.min.y + .13f));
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

    public bool TryDefeatByBlock(float horizontalDirection, float hitStop = 0f)
    {
        if (_isDead || !gameObject.activeInHierarchy || _enemyRoot == null)
            return false;

        if (_enemyRoot.TryGetComponent(out EnemyHealth2D health) && !health.TryMarkDead(launchedBlock: true))
            return false;

        _isDead = true;
        if (health) health.Defense?.OnLaunched(Mathf.Sign(horizontalDirection));
        StartCoroutine(Die(Mathf.Sign(horizontalDirection), hitStop));
        return true;
    }

    private IEnumerator Die(float launchDirection = 0f, float hitStop = 0f)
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

        // No gameplay interactions while the defeat pose is still visible.
        if (_enemyRoot.TryGetComponent(out EnemyMovement2D movement))
            movement.enabled = false;
        if (_enemyRoot.TryGetComponent(out EnemyContactDamage2D damage))
            damage.enabled = false;

        // Only controllers with a dedicated airborne pose opt into it.
        if (_enemyAnimator != null)
        {
            if (launchDirection != 0f && _enemyAnimator.HasState(0, Launched))
                _enemyAnimator.Play(Launched, 0, 0f);
            else
                _enemyAnimator.SetTrigger("Hit");
        }

        // 애니메이션이 끝날 때까지 대기
        if (launchDirection != 0f)
        {
            Transform root = _enemyRoot.transform;
            SpriteRenderer art = root.GetComponentInChildren<SpriteRenderer>();
            Vector3 pivot = art ? art.bounds.center - root.position : Vector3.zero;
            Vector3 center = root.position + pivot;
            Quaternion initialRotation = root.rotation;
            Vector3 size = root.localScale;
            Color tint = art ? art.color : Color.white;
            if (art)
            {
                // Keep the victim in front when the faster block overtakes it.
                art.sortingOrder += 2;
                art.color = tint * new Color(1.65f, 1.35f, 1.08f, 1);
            }
            // Count the local pause on the same clock so a frame crossing
            // the end of hit stop contributes its remainder to the flight.
            float elapsed = -Mathf.Max(0f, hitStop);

            while (root != null && elapsed < _blockFlightDuration)
            {
                yield return null;
                if (root == null)
                    yield break;

                elapsed = Mathf.Min(elapsed + Time.deltaTime, _blockFlightDuration);
                if (elapsed <= 0f) continue;
                float x = launchDirection * _blockLaunchSpeed * elapsed;
                float y = _blockLiftSpeed * elapsed -
                    0.5f * _blockFallAcceleration * elapsed * elapsed;
                float fade = Mathf.InverseLerp(_blockFlightDuration * .72f, _blockFlightDuration, elapsed);
                float scale = 1f - .26f * fade;
                var spin = Quaternion.AngleAxis(-launchDirection * _blockSpinSpeed * elapsed, Vector3.forward);
                root.localScale = size * scale;
                root.SetPositionAndRotation(center + new Vector3(x, y, 0f) - spin * (pivot * scale),
                    spin * initialRotation);
                if (art) art.color = new Color(tint.r, tint.g, tint.b, tint.a * (1 - fade));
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
