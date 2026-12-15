using UnityEngine;

public class EnemyContactDamage2D : MonoBehaviour
{
    [Header("Damage Settings")]
    [SerializeField, Min(1), Tooltip("루나가 몸통에 닿았을 때 잃는 체력.")] private int _damage = 1;

    [SerializeField] private LayerMask _playerLayers;
    internal LayerMask PlayerLayers => _playerLayers;

    private EnemyHealth2D _enemyHealth;
    private EnemyStomp _head;

    private void Awake()
    {
        _head = GetComponentInChildren<EnemyStomp>();
        _enemyHealth =
            GetComponent<EnemyHealth2D>();
    }

    // 일반 Collider 최초 충돌
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (_head && _head.isActiveAndEnabled && _head.TryTopContact(collision)) return;
        TryDamagePlayer(collision.collider);
    }

    // 일반 Collider 지속 충돌
    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.collider);
    }

    internal void TryDamagePlayer(Collider2D other)
    {
        // 죽은 몬스터는 피해를 줄 수 없음
        if (!isActiveAndEnabled || (_enemyHealth != null && _enemyHealth.IsDead))
            return;

        // 플레이어 레이어인지 검사
        int targetLayer = 1 << other.gameObject.layer;

        if((_playerLayers.value & targetLayer) == 0)
        {
            return;
        }

        // 플레이어 체력 컴포넌트 가져오기
        PlayerHealth2D player =
            other.GetComponentInParent<PlayerHealth2D>();

        if (player == null)
            return;

        // 플레이어에게 피해 전달
        player.TakeDamage(_damage, transform.position);
    }

}
