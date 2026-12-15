using System;
using UnityEngine;

public class PlayerHealth2D : MonoBehaviour
{
    [Header("Health Setting")]
    [SerializeField, Min(1)] private int _maxHealth = 3;

    [Header("Damage Setting")]
    [SerializeField, Min(0f)] private float _invincibleDuration = 1.5f;

    private int _currentHealth;
    private bool _isDead;
    private bool _stageComplete;
    internal void LockForStageClear() => _stageComplete = true;
    private float _invincibleUntil;
    private PlayerMovement2D _movement;

    public int MaxHealth => _maxHealth;
    public int CurrentHealth => _currentHealth;
    public bool IsDead => _isDead;

    // 현재 체력 또는 최대 체력이 변경되면 호출
    public event Action<int, int> OnHealthChanged;
    
    // ㅕㅑdp guswo cpfur wjdqh wjsekf
    private void NotifyHealthChanged()
    {
        OnHealthChanged?.Invoke(_currentHealth, _maxHealth);
    }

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
        if (!IsInvincible && ApplyDamage(damage))
            _movement?.TakeHit(damageSource);
    }

    // 낙사는 피격 무적 중에도 한 칸을 잃는다. 살아남은 경우에만 복귀한다.
    internal bool TakeFallDamage() => ApplyDamage(1);

    private bool ApplyDamage(int damage)
    {
        if (_stageComplete || _isDead || damage <= 0)
            return false;

        if (damage >= _currentHealth)
        {
            Die();
            return false;
        }

        _currentHealth -= damage;
        _invincibleUntil = Time.time + _invincibleDuration;
        NotifyHealthChanged();
        Debug.Log($"Player Hp : {_currentHealth}/{_maxHealth}");
        return true;
    }

    public void Heal(int amount)
    {
        if(_stageComplete || _isDead || amount <= 0)
            return;

        _currentHealth = Mathf.Min(
            _maxHealth, 
            _currentHealth + amount
            );

        NotifyHealthChanged();
        
    }

    public void Die()
    {
        if (_isDead || _stageComplete)
            return;

        _isDead = true;
        _currentHealth = 0;

        NotifyHealthChanged();

        Debug.Log("Player Dead");
        게임오버트렌지션.Play(this);
    }

    public void ResetHealth()
    {
        _stageComplete = false;
        _currentHealth = _maxHealth;
        _isDead = false;
        _invincibleUntil = 0f;

        NotifyHealthChanged();
    }

    public void ChangeMaxHealth(
        int amount,
        bool healAddedHealth = true)
    {
        if (amount == 0)
            return;

        int previousMax = _maxHealth;

        // 최대 체력은 최소 1
        _maxHealth = Mathf.Max(
            1,
            _maxHealth + amount
            );

        int difference = _maxHealth - previousMax;

        // 최대 체력이 증가하면 증가량만큼 회복
        if(difference > 0 && healAddedHealth && !_isDead)
        {
            _currentHealth += difference;
        }

        // 현재 체력이 최대 체력을 초과하지 않도록 제한
        _currentHealth = Mathf.Clamp(
            _currentHealth,
            0,
            _maxHealth
            );

        // 최대 체력 변경 시 UI 갱신
        NotifyHealthChanged();
    }
}
