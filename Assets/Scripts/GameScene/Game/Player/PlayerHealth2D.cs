using UnityEngine;

public class PlayerHealth2D : MonoBehaviour
{
    [Header("Health Setting")]
    [SerializeField, Min(1)] private int _maxHealth = 3;

    [Header("Damage Setting")]
    [SerializeField, Min(0f)] private float _invincibleDuration = 1.5f;

    private int _currentHealth;
    private bool _isDead;
    private float _invincibleUntil;
    private PlayerMovement2D _movement;

    public int MaxHealth => _maxHealth;
    public int CurrentHealth => _currentHealth;
    public bool IsDead => _isDead;

    public bool IsInvincible =>
        Time.time < _invincibleUntil;

    public void Awake()
    {
        _currentHealth = _maxHealth;

        _movement = GetComponent<PlayerMovement2D>();
    }

    public void TakeDamage(int damage)
    {
        TakeDamage(damage, transform.position);
    }
    public void TakeDamage(int damage, Vector2 damageSource)
    {
        // 사망, 무적, 잘못된 피해량 검사
        if(_isDead || IsInvincible || damage <= 0)
        {
            return;
        }

        // 현재 체력 감소
        _currentHealth = Mathf.Max(0, _currentHealth - damage);

        Debug.Log($"Player Hp : {_currentHealth}/{_maxHealth}");

        // 사망처리
        if(_currentHealth <= 0)
        {
            Die();
            return;
        }

        // 무적 시간 설정
        _invincibleUntil = Time.time + _invincibleDuration;

        // 넉백 및 피격 애니메이션 실행
        if(_movement != null)
        {
            _movement.TakeHit(damageSource);
        }
    }

    public void Heal(int amount)
    {
        if(_isDead || amount <= 0)        
            return;

        _currentHealth = Mathf.Min(
            _maxHealth, _currentHealth + amount);
        
    }

    public void Die()
    {
        if (_isDead)
            return;

        _isDead = true;
        _currentHealth = 0;

        Debug.Log("Player Dead");
        게임오버트렌지션.Play(this);
    }

    public void ResetHealth()
    {
        _currentHealth = _maxHealth;
        _isDead = false;
        _invincibleUntil = 0f;
    }
}
