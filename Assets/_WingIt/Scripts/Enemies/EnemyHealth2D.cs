using UnityEngine;

// Optional attack reactions. Only the launcher can bypass this defense.
internal interface IEnemyDefense2D
{
    void Deflect(Vector2 point);
    void DefendStomp(PlayerMovement2D player);
    void OnLaunched(float direction);
}

public class EnemyHealth2D : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1), Tooltip("적의 시작 체력. 기본 탄환 한 발의 피해는 1입니다.")] private int _maxHealth = 3;
    [SerializeField, Tooltip("사격 처치 시 Hit 애니메이션과 충돌 해제를 맡는 컴포넌트. 비워 두면 즉시 제거합니다.")]
    private EnemyStomp _shotDefeat;

    private int _currentHealth; // 현재 체력
    private bool _isDead;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => _maxHealth;
    public bool IsDead => _isDead;
    internal IEnemyDefense2D Defense { get; private set; }
    internal event System.Action<Vector2> ShotHit;
    internal event System.Action<bool> Defeated;

    private void Awake()
    {
        _currentHealth = _maxHealth;
        Defense = GetComponent<IEnemyDefense2D>();
    }

    public void TakeDamage(int damage) => TakeDamage(damage, transform.position);

    internal void TakeDamage(int damage, Vector2 point)
    {
        if (_isDead || damage <= 0)
            return;

        if (Defense != null)
        {
            Defense.Deflect(point);
            return;
        }

        _currentHealth = Mathf.Max(0, _currentHealth - damage);
        ShotHit?.Invoke(point);

        if(_currentHealth <= 0)
        {
            if (_shotDefeat && _shotDefeat.isActiveAndEnabled && _shotDefeat.TryDefeat())
                return;
            Die();
        }
    }

    public void Die()
    {
        if (TryMarkDead())
            Destroy(gameObject);
    }

    internal bool TryMarkDead(bool launchedBlock = false)
    {
        if (_isDead || (Defense != null && !launchedBlock))
            return false;

        _isDead = true;
        _currentHealth = 0;
        Defeated?.Invoke(launchedBlock);
        return true;
    }
}
