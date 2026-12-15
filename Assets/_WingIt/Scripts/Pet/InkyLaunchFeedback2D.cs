using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class InkyLaunchFeedback2D : MonoBehaviour
{
    [Header("Launch Feedback")]
    [SerializeField, Range(.05f, .35f), Tooltip("발사 직후 잉키가 원래 비율로 돌아오는 시간(초).")]
    private float _launchDuration = .17f;
    [SerializeField, Min(0), Tooltip("부츠 또는 대시가 닿은 지점의 종이 섬광 크기.")]
    private float _launchEffectScale = .88f;
    [SerializeField, Range(0, .2f), Tooltip("출발 시 가로로 압축되는 비율. 충돌 크기는 유지합니다.")]
    private float _squash = .09f;
    [SerializeField, Range(0, .2f), Tooltip("가속할 때 가로로 늘어나는 비율.")]
    private float _stretch = .12f;
    [SerializeField, Range(0, .16f), Tooltip("속도선이 표시하는 이동 시간(초).")]
    private float _trailDuration = .095f;
    [SerializeField, Range(0, 1), Tooltip("속도선의 최대 불투명도.")]
    private float _trailOpacity = .87f;

    [Header("Enemy Impact")]
    [SerializeField, Min(0), Tooltip("적과 접촉할 때 터지는 별과 종이 조각의 크기.")]
    private float _impactEffectScale = 1.32f;
    [SerializeField, Tooltip("처치된 적의 비행 시작만 잠시 늦춥니다.")]
    private bool _hitStopEnabled = true;
    [SerializeField, Range(0, .08f), Tooltip("적의 국소 정지 시간(초). 루나와 잉키는 계속 이동합니다.")]
    private float _hitStopDuration = .04f;
    [SerializeField, Tooltip("적중할 때 진행 방향으로 한 번 짧게 카메라를 움직입니다.")]
    private bool _cameraImpulseEnabled = true;
    [SerializeField, Range(0, .16f), Tooltip("카메라의 최대 이동량(월드 단위). 연속 타격 시 누적하지 않습니다.")]
    private float _cameraImpulseStrength = .065f;
    [SerializeField, Range(0, 1), Tooltip("발차기와 대시 발사음의 크기.")]
    private float _launchVolume = .68f;
    [SerializeField, Range(0, 1), Tooltip("적중음과 뒤따르는 종이 소리의 크기.")]
    private float _impactVolume = .8f;

    [Header("Paper and Sound")]
    [SerializeField] private Sprite _flash;
    [SerializeField] private Sprite _chip;
    [SerializeField] private Sprite _streaks;
    [SerializeField] private AudioClip _flick;
    [SerializeField] private AudioClip _crack;
    [SerializeField] private AudioClip _flutter;
    [SerializeField] private CinemachineCamera _camera;

    internal float HitStop => isActiveAndEnabled && _hitStopEnabled ? _hitStopDuration : 0f;

    private struct Scrap
    {
        public SpriteRenderer Art;
        public Vector3 Origin, Velocity;
        public float Age, Life, Scale, Spin;
    }

    private readonly Scrap[] _paper = new Scrap[28];
    private SpriteRenderer _source, _print, _trail;
    private AudioSource _sound;
    private CinemachineCameraOffset _offset;
    private float _launchX, _speed, _age, _pulse;
    private int _direction;
    private int _impactFrame = -1;
    private bool _flying, _hasPaper;

    private SpriteRenderer MakeSprite(string label, Transform parent, int order)
    {
        var item = new GameObject(label);
        item.layer = gameObject.layer;
        item.transform.SetParent(parent, false);
        var art = item.AddComponent<SpriteRenderer>();
        art.sortingLayerID = _source.sortingLayerID;
        art.sortingOrder = _source.sortingOrder + order;
        art.enabled = false;
        return art;
    }

    internal void Launch(SpriteRenderer source, Bounds box, int direction, float speed)
    {
        if (!isActiveAndEnabled || !source) return;
        _source = source;
        if (!_print)
        {
            // BlockVisual carries the collider. Only its temporary print is stretched.
            _print = MakeSprite("Inky in flight", source.transform, 0);
            _print.sharedMaterial = source.sharedMaterial;
            _trail = MakeSprite("Paper wake", transform, -1);
            _trail.sprite = _streaks;
            _sound = gameObject.AddComponent<AudioSource>();
            _sound.playOnAwake = false;
            _sound.spatialBlend = 0;
        }
        _flying = true;
        _age = 0f;
        _speed = speed;
        _direction = direction;
        _launchX = transform.position.x;
        _source.forceRenderingOff = true;
        _print.enabled = true;
        var contact = box.center - Vector3.right * (direction * box.extents.x);
        contact.y -= box.extents.y * .4f;
        Burst(contact, _launchEffectScale, 4);
        if (_flick) _sound.PlayOneShot(_flick, _launchVolume);
    }

    internal void Impact(Vector3 contact)
    {
        if (!isActiveAndEnabled || !_flying) return;
        EnemyImpact2D.Inky(contact, _direction, _impactEffectScale, _source);
        // Simultaneous hits each get paper, but identical audio peaks would add up.
        if (_impactFrame == Time.frameCount) return;
        _impactFrame = Time.frameCount;
        if (_crack) _sound.PlayOneShot(_crack, _impactVolume);
        if (_flutter) StartCoroutine(ReleaseSound());
        if (!_cameraImpulseEnabled || !_camera) return;
        if (!_offset) _offset = _camera.gameObject.AddComponent<CinemachineCameraOffset>();
        _pulse = .115f;
    }

    internal void Bump(Vector3 contact)
    {
        if (!isActiveAndEnabled || !_flying) return;
        Burst(contact, _launchEffectScale * .65f, 3);
        if (_crack && _impactFrame != Time.frameCount)
            _sound.PlayOneShot(_crack, _impactVolume * .38f);
    }

    private IEnumerator ReleaseSound()
    {
        yield return new WaitForSeconds(.135f);
        _sound.PlayOneShot(_flutter, _impactVolume * .62f);
    }

    private void Update()
    {
        if (_pulse <= 0 || !_offset) return;
        float t = 1f - _pulse / .115f;
        float kick = Mathf.Cos(t * 6f) * (1f - t) * (1f - t);
        _pulse = Mathf.Max(0, _pulse - Time.deltaTime);
        _offset.Offset = _pulse > 0 && _cameraImpulseEnabled && Time.timeScale > 0
            ? new Vector3(_direction, .32f, 0) * (_cameraImpulseStrength * kick)
            : Vector3.zero;
    }

    private void Burst(Vector3 point, float scale, int count)
    {
        if (scale <= 0) return;
        _hasPaper = true;
        int n = 0;
        for (int i = 0; i < _paper.Length && n <= count; i++)
        {
            ref Scrap piece = ref _paper[i];
            if (piece.Art && piece.Art.enabled) continue;
            if (!piece.Art) piece.Art = MakeSprite("Paper fleck", transform, 5);
            bool core = n == 0;
            piece.Art.sprite = core ? _flash : _chip;
            piece.Art.flipX = _direction < 0;
            piece.Art.enabled = true;
            piece.Origin = point;
            piece.Age = 0;
            piece.Life = core ? .13f : .21f + n % 4 * .029f;
            piece.Scale = scale * (core ? 1 : .105f + n % 3 * .036f);
            piece.Spin = core ? -55 * _direction : (n % 2 == 0 ? 520 : -650);
            float angle = (n * 137.5f + 15f) * Mathf.Deg2Rad;
            piece.Velocity = new Vector3((Mathf.Cos(angle) * 6 + 2) * _direction,
                Mathf.Sin(angle) * 5 + 3.5f, 0);
            n++;
        }
    }

    private void LateUpdate()
    {
        if (_flying)
        {
            float t = Mathf.Clamp01(_age / _launchDuration);
            float strain = t < .28f ? Mathf.Lerp(-_squash, _stretch, t / .28f)
                : Mathf.SmoothStep(_stretch, 0, (t - .28f) / .72f);
            _print.sprite = _source.sprite;
            _print.flipX = _source.flipX;
            _print.color = _source.color;
            _print.transform.localScale = new Vector3(1 + strain, 1 - strain * .72f, 1);
            _print.transform.localPosition = Vector3.down * (.75f * strain);
            float length = Mathf.Min(Mathf.Abs(transform.position.x - _launchX), _speed * _trailDuration);
            _trail.enabled = length > .05f && _trailOpacity > 0;
            _trail.flipX = _direction < 0;
            _trail.color = new Color(1, 1, 1, _trailOpacity);
            _trail.transform.localScale = new Vector3(length + .25f, 1.17f, 1);
            _trail.transform.localPosition = new Vector3(-_direction * (.94f + length * .5f), -.13f, 0);
            _age += Time.deltaTime;
        }

        if (!_hasPaper) return;
        _hasPaper = false;
        for (int i = 0; i < _paper.Length; i++)
        {
            ref Scrap piece = ref _paper[i];
            if (!piece.Art || !piece.Art.enabled) continue;
            float t = piece.Age / piece.Life;
            if (t >= 1) { piece.Art.enabled = false; continue; }
            _hasPaper = true;
            bool core = piece.Art.sprite == _flash;
            Vector3 pos = piece.Origin;
            if (!core)
                pos += piece.Velocity * (.042f + piece.Age * (1 - .38f * t))
                    + Vector3.down * (10f * piece.Age * piece.Age);
            piece.Art.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, piece.Spin * piece.Age));
            piece.Art.transform.localScale = Vector3.one * (piece.Scale * (core ? 1 + .48f * t : 1 - .45f * t));
            piece.Art.color = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, t));
            piece.Age += Time.deltaTime;
        }
    }

    internal void EndFlight()
    {
        _flying = false;
        if (_source) _source.forceRenderingOff = false;
        if (_print) _print.enabled = false;
        if (_trail) _trail.enabled = false;
    }

    internal void Clear()
    {
        EndFlight();
        StopAllCoroutines();
        if (_sound) _sound.Stop();
        _pulse = 0;
        _hasPaper = false;
        if (_offset) _offset.Offset = Vector3.zero;
        foreach (var piece in _paper)
            if (piece.Art) piece.Art.enabled = false;
    }

    private void OnDisable() => Clear();
    private void OnDestroy() { if (_offset) Destroy(_offset); }
}
