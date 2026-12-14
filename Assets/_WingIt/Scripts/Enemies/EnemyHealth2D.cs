using UnityEngine;

public class EnemyHealth2D : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField, Min(1)] private int _maxHealth = 3;

    private int _currentHealth; // 현재 체력
    private bool _isDead;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => _maxHealth;
    public bool IsDead => _isDead;

    private void Awake()
    {
        _currentHealth = _maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (_isDead || damage <= 0)
            return;

        _currentHealth = Mathf.Max(0, _currentHealth - damage);

        if(_currentHealth <= 0)
        {
            Die();
        }
    }

    public void Die()
    {
        if (TryMarkDead())
            Destroy(gameObject);
    }

    internal bool TryMarkDead()
    {
        if (_isDead)
            return false;

        _isDead = true;
        _currentHealth = 0;
        return true;
    }
}
