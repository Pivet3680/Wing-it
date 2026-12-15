using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator), typeof(Rigidbody2D), typeof(EnemyHealth2D))]
public class PaperEnemyAnimation2D : MonoBehaviour
{
    private static readonly int Walking = Animator.StringToHash("Walking");
    private static readonly int Pace = Animator.StringToHash("Pace");
    private static readonly int Damaged = Animator.StringToHash("Base Layer.Damaged");
    private static readonly int HitSpeed = Animator.StringToHash("HitSpeed");

    [SerializeField, Min(.04f), Tooltip("피격 속도 파라미터를 사용하는 적의 일반 피격 동작 길이(초).")]
    private float _hitReactionDuration = .16f;
    private bool _usesHitSpeed;
    private Animator _animator;
    private Rigidbody2D _body;
    private EnemyHealth2D _health;
    private int _lastHp;

    protected void Awake()
    {
        _animator = GetComponent<Animator>();
        _body = GetComponent<Rigidbody2D>();
        _health = GetComponent<EnemyHealth2D>();
        _lastHp = _health.MaxHealth;
        foreach (var parameter in _animator.parameters)
        {
            if (parameter.nameHash != HitSpeed) continue;
            _usesHitSpeed = true;
            break;
        }
    }

    protected virtual float WalkPace(float speed) => Mathf.Clamp(speed / .75f, .5f, 1.8f);

    protected void Update()
    {
        // Defeat poses belong to EnemyStomp, not the locomotion controller.
        if (_health.IsDead) return;

        float speed = Mathf.Abs(_body.linearVelocityX);
        _animator.SetBool(Walking, speed > .05f);
        _animator.SetFloat(Pace, WalkPace(speed));
        if (_health.CurrentHealth < _lastHp)
        {
            // Only controllers with a normalized one-second reaction use HitSpeed.
            if (_usesHitSpeed)
                _animator.SetFloat(HitSpeed, 1f / Mathf.Max(.04f, _hitReactionDuration));
            _animator.Play(Damaged, 0, 0f);
        }
        _lastHp = _health.CurrentHealth;
    }
}
