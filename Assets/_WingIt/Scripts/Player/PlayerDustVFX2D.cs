using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement2D), typeof(Rigidbody2D), typeof(BoxCollider2D))]
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public sealed class PlayerDustVFX2D : MonoBehaviour
{
    [Header("Run Dust")]
    [SerializeField] private bool _runDustEnabled = true;
    [SerializeField] private Color _runColor = Color.white;
    [SerializeField, Range(0.01f, 0.3f)] private float _runHeight = 0.11f;
    [SerializeField, Min(0.01f)] private float _runDuration = 0.25f;
    [SerializeField, Min(0f)] private float _runInterval = 0.125f;
    [SerializeField] private Vector2 _runOffset = new(-0.21f, 0.012f);
    [SerializeField, Min(0f)] private float _runSpreadSpeed = 0.95f;
    [SerializeField] private Sprite[] _runFrames;

    [Header("Landing Dust")]
    [SerializeField] private bool _landingDustEnabled = true;
    [SerializeField] private Color _landingColor = Color.white;
    [SerializeField, Range(0.01f, 0.4f)] private float _landingHeight = 0.18f;
    [SerializeField, Min(0.01f)] private float _landingDuration = 0.35f;
    [SerializeField] private Vector2 _landingOffset = new(0f, 0.012f);
    [SerializeField, Min(0f)] private float _landingSpreadSpeed = 1.6f;
    [SerializeField, Min(0f)] private float _minLandingSpeed = 3f;
    [Tooltip("점프 없이 걸어서 내려올 때 착지로 볼 최소 높이 차이입니다.")]
    [SerializeField, Min(0f)] private float _minLedgeDrop = 1.05f;
    [Tooltip("이 낙하 속도에서 크기와 확산 범위가 최대에 도달합니다.")]
    [SerializeField, Min(0.1f)] private float _fullIntensityLandingSpeed = 22f;
    [SerializeField, Range(0f, 1f)] private float _maxLandingStrength = 1f;
    [SerializeField] private Sprite[] _landingFrames;

    // StompBoost.anim drives the pulse at the original contact, even on a late input.
    [SerializeField, HideInInspector] private Sprite _stompFrame;
    private SpriteRenderer _stompBurst;

    // Hit.anim supplies the spark frames. Keep the burst at contact as Luna recoils.
    [SerializeField, HideInInspector] private Sprite _hitFrame;
    private SpriteRenderer _hitBurst;
    private bool _hitOnGround;

    private static readonly int RunLoop = Animator.StringToHash("Base Layer.RunLoop");
    private static readonly int IsRunning = Animator.StringToHash("isRunning");
    private static readonly int RunShot = Animator.StringToHash("RunShot");
    // Push-off occurs half a cycle apart, inside poses 11 and 23 of the 25-pose run.
    private static readonly float[] LoopFootfalls = { 0.43f, 0.93f };
    private static readonly float[] RunShotFootfalls = { 6f / 15, 12f / 15 };
    private const float MinimumAirTime = 0.085f;
    private const float MinimumFall = 0.16f;
    private const float MinimumRunSpeed = 0.65f;

    private struct Puff
    {
        public SpriteRenderer Renderer;
        public bool Landing;
        public Vector3 Origin;
        public float Age;
        public float Duration;
        public float Scale;
        public float Drift;
    }

    private readonly ContactPoint2D[] _contacts = new ContactPoint2D[16];
    private readonly Puff[] _puffs = new Puff[12];
    private PlayerMovement2D _movement;
    private Rigidbody2D _body;
    private BoxCollider2D _feet;
    private Animator _animator;
    private SpriteRenderer _playerArt;
    private GameObject _worldRoot;
    private float _referenceHeight;

    private bool _hasSample;
    private bool _supported;
    private bool _ignoreUntilGrounded = true;
    private bool _blocked;
    private Vector2 _position;
    private Vector2 _previousVelocity;
    private float _horizontalSpeed;
    private float _groundY;
    private float _airTime;
    private float _takeoffY;
    private float _highestY;
    private int _runState;
    private float _runPhase;
    private float _nextRunTime;

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement2D>();
        _body = GetComponent<Rigidbody2D>();
        _feet = GetComponent<BoxCollider2D>();
        _animator = GetComponent<Animator>();
        _playerArt = GetComponent<SpriteRenderer>();
        _referenceHeight = _playerArt.bounds.size.y;
    }

    private void FixedUpdate()
    {
        Vector2 position = _body.position;
        Vector2 velocity = _body.linearVelocity;
        Vector2 displacement = position - _position;
        float step = Time.fixedDeltaTime;
        if (_hasSample && (IsDiscontinuous(displacement.x, _previousVelocity.x, velocity.x, step) ||
                           IsDiscontinuous(displacement.y, _previousVelocity.y, velocity.y, step)))
            ResetAfterWarp();

        _horizontalSpeed = _hasSample ? displacement.x / step : 0f;
        bool supported = ReadSupport(out _groundY, out _blocked) && velocity.y < 1f;
        if (!_hasSample || _supported)
        {
            _airTime = 0f;
            _takeoffY = _hasSample ? _position.y : position.y;
            _highestY = _hasSample ? Mathf.Max(_position.y, position.y) : position.y;
        }

        if (!supported)
        {
            _hitOnGround = false;
            _airTime += step;
            _highestY = Mathf.Max(_highestY, position.y);
        }
        else
        {
            float impactSpeed = Mathf.Max(-_previousVelocity.y, -displacement.y / step);
            bool clearedStep = _highestY - _takeoffY >= MinimumFall || _takeoffY - position.y >= _minLedgeDrop;
            if (_hasSample && !_supported && !_ignoreUntilGrounded && _landingDustEnabled &&
                _airTime >= MinimumAirTime && _highestY - position.y >= MinimumFall &&
                clearedStep && impactSpeed >= _minLandingSpeed)
                EmitLanding(impactSpeed);

            _ignoreUntilGrounded = false;
        }

        _supported = supported;
        _position = position;
        _previousVelocity = velocity;
        _hasSample = true;
    }

    private static bool IsDiscontinuous(float distance, float previousSpeed, float speed, float step)
    {
        float expectedTravel = Mathf.Max(Mathf.Abs(previousSpeed), Mathf.Abs(speed)) * step;
        return Mathf.Abs(distance) > expectedTravel * 1.35f + 0.13f;
    }

    private bool ReadSupport(out float groundY, out bool blocked)
    {
        Bounds bounds = _feet.bounds;
        groundY = bounds.min.y;
        blocked = false;
        float nearest = float.PositiveInfinity;
        int count = _feet.GetContacts(_contacts);
        for (int i = 0; i < count; i++)
        {
            ContactPoint2D contact = _contacts[i];
            if (!contact.enabled)
                continue;

            float offsetX = contact.point.x - bounds.center.x;
            if (Mathf.Abs(contact.normal.x) > 0.78f && offsetX * _movement.FacingDirection > 0f)
                blocked = true;

            Collider2D surface = contact.collider == _feet ? contact.otherCollider : contact.collider;
            if (surface == null || (_movement.GroundLayers.value & (1 << surface.gameObject.layer)) == 0 ||
                Mathf.Abs(contact.normal.y) < 0.58f || contact.point.y > bounds.min.y + 0.16f)
                continue;

            float centerDistance = Mathf.Abs(offsetX);
            if (centerDistance < nearest)
            {
                nearest = centerDistance;
                groundY = contact.point.y;
            }
        }

        return !float.IsPositiveInfinity(nearest);
    }

    private void LateUpdate()
    {
        if (_hitBurst != null)
        {
            _hitBurst.sprite = _hitFrame;
            _hitBurst.enabled = _hitFrame != null && _animator.isActiveAndEnabled;
        }
        if (_stompBurst != null)
        {
            _stompBurst.sprite = _stompFrame;
            _stompBurst.enabled = _stompFrame != null && _animator.isActiveAndEnabled;
        }
        UpdatePuffs();
        if (Time.timeScale == 0f)
            return;

        AnimatorStateInfo state = _animator.IsInTransition(0)
            ? _animator.GetNextAnimatorStateInfo(0)
            : _animator.GetCurrentAnimatorStateInfo(0);
        int stateHash = state.fullPathHash;
        if (stateHash != RunLoop)
        {
            _runState = 0;
            return;
        }

        float phase = state.normalizedTime;
        float previous = stateHash == _runState ? _runPhase : Mathf.Floor(phase);
        _runState = stateHash;
        _runPhase = phase;
        if (!_runDustEnabled || !_supported || _blocked || _movement.IsDashing || _movement.IsKnockedBack ||
            _body.linearVelocity.y >= 1f || _horizontalSpeed * _movement.FacingDirection < MinimumRunSpeed ||
            !_animator.GetBool(IsRunning) || Time.time < _nextRunTime)
            return;

        var footfalls = _animator.GetFloat(RunShot) > 0f ? RunShotFootfalls : LoopFootfalls;
        foreach (float footfall in footfalls)
        {
            if (Mathf.Floor(phase - footfall) <= Mathf.Floor(previous - footfall))
                continue;

            int direction = _movement.FacingDirection;
            Vector3 origin = new(transform.position.x + _runOffset.x * direction,
                _groundY + _runOffset.y, transform.position.z);
            Emit(origin, -direction, _runHeight, _runSpreadSpeed, false);
            _nextRunTime = Time.time + _runInterval;
            break;
        }
    }

    internal void EmitStompBoost(Vector2 contact)
    {
        if (!isActiveAndEnabled) return;
        if (_stompBurst == null)
            _stompBurst = CreateRenderer("Stomp Pulse");

        _stompBurst.transform.position = new Vector3(contact.x, contact.y, transform.position.z);
    }

    internal void BeginHit(bool fromLeft)
    {
        if (!isActiveAndEnabled) return;
        _hitOnGround = _supported;
        if (_hitBurst == null)
        {
            _hitBurst = CreateRenderer("Hit Spark");
            _hitBurst.sortingOrder = _playerArt.sortingOrder + 1;
        }

        _hitBurst.flipX = fromLeft;
        _hitBurst.transform.position = transform.position + new Vector3(fromLeft ? -.48f : .48f, -.23f);
    }

    // Animation event at the hand plant. Real falls already emit their own landing dust.
    private void OnHitLanding()
    {
        if (!_hitOnGround || !_supported || !_landingDustEnabled || !isActiveAndEnabled) return;
        _hitOnGround = false;
        Vector3 center = new Vector3(_body.position.x, _groundY, transform.position.z) + (Vector3)_landingOffset;
        for (int side = -1; side <= 1; side += 2)
            Emit(center + Vector3.right * (.35f * side), side, _landingHeight * .65f,
                _landingSpreadSpeed, true, .26f);
    }

    private void EmitLanding(float impactSpeed)
    {
        EmitLanding(new Vector3(_body.position.x, _groundY, transform.position.z), impactSpeed);
    }

    private void EmitLanding(Vector3 contact, float impactSpeed)
    {
        float speedAtMax = Mathf.Max(_minLandingSpeed + 0.1f, _fullIntensityLandingSpeed);
        float intensity = Mathf.InverseLerp(_minLandingSpeed, speedAtMax, impactSpeed) * _maxLandingStrength;
        float height = _landingHeight * Mathf.Lerp(0.77f, 1.11f, intensity);
        float speed = _landingSpreadSpeed * Mathf.Lerp(0.60f, 1.10f, intensity);
        Vector3 center = contact + (Vector3)_landingOffset;
        Emit(center + Vector3.left * 0.095f, -1, height, speed, true);
        Emit(center + Vector3.right * 0.095f, 1, height, speed, true);
    }

    private void Emit(Vector3 origin, int direction, float height, float speed, bool landing, float duration = 0f)
    {
        Sprite[] frames = landing ? _landingFrames : _runFrames;
        if (frames == null || frames.Length == 0 || frames[0] == null)
            return;

        for (int i = 0; i < _puffs.Length; i++)
        {
            ref Puff puff = ref _puffs[i];
            if (puff.Renderer != null && puff.Renderer.enabled)
                continue;

            if (puff.Renderer == null)
                puff.Renderer = CreateRenderer($"Dust {i + 1}");

            puff.Renderer.flipX = direction < 0;
            puff.Landing = landing;
            puff.Origin = origin;
            puff.Age = 0f;
            puff.Duration = duration > 0f ? duration : (landing ? _landingDuration : _runDuration);
            puff.Scale = height * _referenceHeight / frames[0].bounds.size.y;
            puff.Drift = direction * speed;
            DrawPuff(ref puff, 0f);
            puff.Renderer.enabled = true;
            break;
        }
    }

    private SpriteRenderer CreateRenderer(string effectName)
    {
        if (_worldRoot == null)
        {
            _worldRoot = new GameObject("Player Dust (World)");
            if (_worldRoot.scene != gameObject.scene)
                SceneManager.MoveGameObjectToScene(_worldRoot, gameObject.scene);
        }

        GameObject instance = new(effectName);
        instance.transform.SetParent(_worldRoot.transform, false);
        instance.layer = gameObject.layer;
        SpriteRenderer renderer = instance.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = _playerArt.sharedMaterial;
        renderer.sortingLayerID = _playerArt.sortingLayerID;
        renderer.sortingOrder = _playerArt.sortingOrder - 1;
        return renderer;
    }

    private void UpdatePuffs()
    {
        for (int i = 0; i < _puffs.Length; i++)
        {
            ref Puff puff = ref _puffs[i];
            if (puff.Renderer == null || !puff.Renderer.enabled)
                continue;

            puff.Age += Time.deltaTime;
            float age = puff.Age / Mathf.Max(0.01f, puff.Duration);
            if (age >= 1f || (puff.Landing ? !_landingDustEnabled : !_runDustEnabled))
                puff.Renderer.enabled = false;
            else
                DrawPuff(ref puff, age);
        }
    }

    private void DrawPuff(ref Puff puff, float age)
    {
        Sprite[] frames = puff.Landing ? _landingFrames : _runFrames;
        Color color = puff.Landing ? _landingColor : _runColor;
        color.a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.37f, 1f, age));
        Sprite sprite = frames[Mathf.Min((int)(age * frames.Length), frames.Length - 1)];
        Transform item = puff.Renderer.transform;
        float spread = 1f - (1f - age) * (1f - age);
        item.position = puff.Origin + Vector3.right * (puff.Drift * puff.Duration * spread * 0.7f);
        item.localScale = Vector3.one * puff.Scale;
        puff.Renderer.sprite = sprite;
        puff.Renderer.color = color;
    }

    // 리스폰 및 명시적인 순간이동 후에는 첫 접지를 기준점으로 다시 잡습니다.
    public void ResetAfterWarp()
    {
        _hitOnGround = false;
        _stompFrame = null;
        if (_stompBurst != null)
            _stompBurst.enabled = false;
        _hitFrame = null;
        if (_hitBurst != null)
            _hitBurst.enabled = false;
        _hasSample = false;
        _supported = false;
        _ignoreUntilGrounded = true;
        _runState = 0;
        _nextRunTime = 0f;
        foreach (Puff puff in _puffs)
        {
            if (puff.Renderer != null)
                puff.Renderer.enabled = false;
        }
    }

    private void OnDisable() => ResetAfterWarp();

    private void OnDestroy()
    {
        if (_worldRoot != null)
            Destroy(_worldRoot);
    }
}
