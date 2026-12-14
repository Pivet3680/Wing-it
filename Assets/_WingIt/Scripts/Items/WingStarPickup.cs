using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(AudioSource))]
public sealed class WingStarPickup : MonoBehaviour
{
    [SerializeField] private Sprite[] _hover;
    [SerializeField] private Sprite[] _burst;
    [SerializeField] private AudioClip[] _chimes;

    private SpriteRenderer _art;
    private AudioSource _audio;
    private float _start;
    private bool _collected;

    private void Awake()
    {
        _art = GetComponent<SpriteRenderer>();
        _audio = GetComponent<AudioSource>();
        _start = Time.time - Mathf.Repeat(transform.position.x, 1f);
    }

    public void Play(int count)
    {
        // Let the trigger deactivate immediately while the detached art finishes.
        transform.SetParent(null, true);
        _start = Time.time;
        _collected = true;
        if (_chimes.Length > 0)
            _audio.PlayOneShot(_chimes[Mathf.Clamp(count - 1, 0, _chimes.Length - 1)]);
        UpdateFrame();
    }

    private void Update() => UpdateFrame();

    private void UpdateFrame()
    {
        float elapsed = Time.time - _start;
        if (!_collected)
        {
            if (_hover.Length > 0)
                _art.sprite = _hover[Mathf.FloorToInt(elapsed * 14f) % _hover.Length];
            return;
        }

        int frame = Mathf.FloorToInt(elapsed * 36f);
        if (frame < _burst.Length)
            _art.sprite = _burst[frame];
        else
        {
            _art.enabled = false;
            if (!_audio.isPlaying)
                Destroy(gameObject);
        }
    }
}
