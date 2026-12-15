using UnityEngine;

// 이 스크립트에 Rigidbody2D 컴포넌트가 반드시 필요함.
// typeof는 Rigidbody2D의 타입 정보를 반환함.
[RequireComponent(typeof(Rigidbody2D))]
public class Projectile2D : MonoBehaviour
{
    // 총알의 이동 속력
    [SerializeField] private float _speed = 20f;

    // 총알이 제거되기까지의 시간
    [SerializeField] private float _lifeTime = 2f;

    // 총알의 공격력
    [SerializeField, Min(1)] private int _damage = 1;

    // 공격 가능한 대상의 레이어
    [SerializeField] private LayerMask _enemyLayers;

    // 총알을 막는 지형의 레이어
    [SerializeField] private LayerMask _blockingLayers;

    // 중복 충돌 처리 방지
    private bool _hasHit;

    // Rigidbody2D 컴포넌트 참조 변수
    private Rigidbody2D _rigidbody;

    private void Awake()
    {
        // 자신의 Rigidbody2D 컴포넌트를 찾아 저장
        _rigidbody = GetComponent<Rigidbody2D>();
    }

    // 활성화된 상태에서 첫 Update 이전에 한 번 호출
    private void Start()
    {
        // 현재 시점으로부터 _lifeTime초 후
        // 자신을 포함한 게임 오브젝트를 파괴
        Destroy(gameObject, _lifeTime);
    }

    // 외부에서 총알의 발사 방향을 전달받는 함수
    public void Launch(Vector2 direction)
    {
        // 방향 벡터의 길이를 1로 정규화한 뒤
        // _speed를 곱하여 일정한 이동 속력을 설정
        _rigidbody.linearVelocity =
            direction.normalized * _speed;
    }

    // 총알 충돌 감지
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_hasHit)
            return;

        int targetLayer = 1 << other.gameObject.layer;

        // 공격가능한 몬스터와 충돌
        if((_enemyLayers.value & targetLayer) != 0)
        {
            EnemyHealth2D enemy =
                other.GetComponentInParent<EnemyHealth2D>();

            if(enemy != null && !enemy.IsDead)
            {
                _hasHit = true;

                var point = other.ClosestPoint(_rigidbody.position);
                int health = enemy.CurrentHealth;
                enemy.TakeDamage(_damage, _rigidbody.position);
                if (enemy.CurrentHealth < health)
                    EnemyImpact2D.Shot(point, _rigidbody.linearVelocity);

                Destroy(gameObject);
                return;
            }
        }

        // 총알을 막는 지형과 충돌
        if((_blockingLayers.value & targetLayer) != 0)
        {
            _hasHit = true;

            Destroy(gameObject);
        }
    }
}
