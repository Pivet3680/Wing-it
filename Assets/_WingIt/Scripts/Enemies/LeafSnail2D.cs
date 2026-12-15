using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyMovement2D), typeof(EnemyHealth2D), typeof(EnemyContactDamage2D))]
[RequireComponent(typeof(BoxCollider2D), typeof(Animator), typeof(SpriteRenderer))]
public sealed class LeafSnail2D : MonoBehaviour, IEnemyDefense2D
{
    public enum Phase { Idle, Patrol, Retreat, Shell, Emerge, Defeated }
    public Phase State { get; private set; }

    [Header("Defense")]
    [SerializeField, Min(.04f)] private float _retreatDuration = .14f;
    [SerializeField, Min(.05f)] private float _defenseDuration = 2f;
    [SerializeField, Min(.04f)] private float _emergeDuration = .28f;
    [SerializeField] private bool _contactDamageWhileHidden;

    [Header("Paper Feedback")]
    [SerializeField] private SpriteRenderer _effect;
    [SerializeField] private Sprite[] _deflection;
    [SerializeField] private Sprite[] _dust;
    [SerializeField] private Sprite[] _leaves;
    [SerializeField, Min(0f)] private float _impactEffectScale = 1f;
    [SerializeField] private AudioSource _source;
    [SerializeField] private AudioClip _tap, _fold, _thud;

    private static readonly int Rate = Animator.StringToHash("Rate");
    private EnemyMovement2D _movement;
    private EnemyContactDamage2D _contact;
    private Animator _animator;
    private BoxCollider2D _body;
    private Rigidbody2D _rb;
    private LayerMask _originalExclusions;
    private bool _passing, _wasMoving;
    private float _until, _nextTap, _deflectUntil;
    private double _lastStompStep = -1d;
    private Sprite[] _burst;
    private Vector3 _point;
    private float _start, _effectDuration;

    private void Awake()
    {
        _movement = GetComponent<EnemyMovement2D>();
        _contact = GetComponent<EnemyContactDamage2D>();
        _animator = GetComponent<Animator>();
        _body = GetComponent<BoxCollider2D>();
        _rb = GetComponent<Rigidbody2D>();
    }

    private void Play(Phase state, string clip, float duration = 0f)
    {
        State = state;
        _until = Time.time + duration;
        // Only Retreat and Emerge use normalized, one-second clips.
        _animator.SetFloat(Rate, state is Phase.Retreat or Phase.Emerge ? 1f / duration : 1f);
        _animator.Play(clip, 0, 0f);
    }

    private bool Exposed => State is Phase.Idle or Phase.Patrol;

    private void Retreat()
    {
        _wasMoving = _movement.enabled;
        _movement.enabled = false;
        _rb.linearVelocityX = 0f;
        _deflectUntil = 0f;
        if (!_passing)
        {
            // Luna passes through the body, but can still land on the head trigger.
            _originalExclusions = _body.excludeLayers;
            _body.excludeLayers = _originalExclusions.value | _contact.PlayerLayers.value;
            _passing = true;
        }
        Play(Phase.Retreat, "Retreat", _retreatDuration);
    }

    void IEnemyDefense2D.DefendStomp(PlayerMovement2D player)
    {
        // The head trigger and the solid body can both report a single landing.
        if (State == Phase.Defeated || _lastStompStep == Time.fixedTimeAsDouble) return;
        _lastStompStep = Time.fixedTimeAsDouble;

        bool enteringShell = Exposed;
        if (enteringShell) Retreat();
        player.BounceFromStomp();
        Burst(_dust, enteringShell ? _fold : _tap, new Vector2(_body.bounds.center.x, _body.bounds.max.y), .21f, false);
        _nextTap = Time.time + .09f;
    }

    void IEnemyDefense2D.Deflect(Vector2 point)
    {
        if (Exposed) Retreat();
        else if (Time.time < _nextTap) return;
        _nextTap = Time.time + .11f;
        if (State == Phase.Shell)
        {
            // Deflect is a visual accent, never a new defense interval.
            _animator.Play("Deflected", 0, 0f);
            _deflectUntil = Time.time + .12f;
        }
        Burst(_deflection, _tap, _body.ClosestPoint(point), .16f, point.x > _body.bounds.center.x);
    }

    void IEnemyDefense2D.OnLaunched(float direction)
    {
        State = Phase.Defeated;
        _animator.SetFloat(Rate, 1f);
        Burst(_leaves, _thud, _body.bounds.center, .36f, direction < 0f);
    }

    private void Update()
    {
        if (State == Phase.Defeated || Time.timeScale == 0f) return;
        if (State == Phase.Retreat && Time.time >= _until)
            Play(Phase.Shell, "Shell", _defenseDuration);
        else if (State == Phase.Shell)
        {
            if (Time.time >= _until)
                Play(Phase.Emerge, "Emerge", _emergeDuration);
            else if (_deflectUntil > 0f && Time.time >= _deflectUntil)
            {
                _deflectUntil = 0f;
                _animator.Play("Shell", 0, 0f);
            }
        }
        else if (State == Phase.Emerge && Time.time >= _until)
        {
            _movement.enabled = _wasMoving;
            Play(Phase.Idle, "Idle");
        }
        if (!Exposed) return;
        bool crawling = Mathf.Abs(_rb.linearVelocityX) > .02f;
        if (crawling && State == Phase.Idle) Play(Phase.Patrol, "Move");
        else if (!crawling && State == Phase.Patrol) Play(Phase.Idle, "Idle");
    }

    private void FixedUpdate()
    {
        if (!_passing || State == Phase.Defeated || (!Exposed && !_contactDamageWhileHidden)) return;
        // Never restore a solid collider through a player still crossing the shell.
        var bounds = _body.bounds;
        var player = Physics2D.OverlapBox(bounds.center, bounds.size, 0f, _contact.PlayerLayers);
        if (player)
        {
            if (_contactDamageWhileHidden && !Exposed) _contact.TryDamagePlayer(player);
            return;
        }
        if (!Exposed) return;
        _body.excludeLayers = _originalExclusions;
        _passing = false;
    }

    private void Burst(Sprite[] frames, AudioClip sound, Vector2 point, float duration, bool flip)
    {
        if (_source && sound)
        {
            _source.clip = sound;
            _source.Play();
        }
        if (!_effect || frames == null || frames.Length == 0) return;
        _burst = frames;
        _point = point;
        _start = Time.time;
        _effectDuration = duration;
        _effect.flipX = flip;
        _effect.enabled = true;
    }

    private void LateUpdate()
    {
        if (_burst == null) return;
        int frame = (int)((Time.time - _start) * _burst.Length / _effectDuration);
        if (frame >= _burst.Length)
        {
            _effect.enabled = false;
            _burst = null;
            return;
        }
        // Paper fragments stay at the impact point as the shell spins away.
        _effect.transform.SetPositionAndRotation(_point, Quaternion.identity);
        _effect.transform.localScale = Vector3.one * _impactEffectScale;
        _effect.sprite = _burst[frame];
    }
}
