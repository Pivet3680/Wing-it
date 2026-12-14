using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class StageCheckpoint2D : MonoBehaviour
{
    [SerializeField, Min(1), Tooltip("Unique stage order. Also register this checkpoint with the player's PlayerRespawn.")]
    private int _progressionIndex = 1;
    [SerializeField] private Transform _spawnPoint;

    [Header("Rolled Paper")]
    [FormerlySerializedAs("_quill"), SerializeField] private SpriteRenderer _flag;
    [SerializeField, Tooltip("Ordered from wrapped to fully open. The pole has its own fixed renderer.")]
    private Sprite[] _paper;
    [SerializeField, Min(.1f)] private float _unfoldDuration = 1.05f;
    [SerializeField] private AudioSource _chime;
    [SerializeField] private Material _activatedPaper;

    private bool _activated;
    private bool _unfolding;
    private float _startTime;

    public int ProgressionIndex => _progressionIndex;
    public Transform SpawnPoint => _spawnPoint;

    private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    private void Awake()
    {
        if (!_activated && _flag && _paper != null && _paper.Length > 0)
            _flag.sprite = _paper[0];
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.attachedRigidbody != null &&
            other.attachedRigidbody.TryGetComponent(out PlayerRespawn player))
            player.ReachCheckpoint(this);
    }

    public void ShowProgress(int current, bool playEffect)
    {
        if (_activated || current < _progressionIndex)
            return;

        _activated = true;
        if (!_flag || _paper == null || _paper.Length == 0)
            return;

        if (_activatedPaper)
            _flag.sharedMaterial = _activatedPaper;

        // Loading a retry restores the final pose without releasing the paper again.
        if (!playEffect)
        {
            _flag.sprite = _paper[_paper.Length - 1];
            return;
        }

        _startTime = Time.time;
        _unfolding = true;
        if (_chime)
            _chime.Play();
    }

    private void Update()
    {
        if (!_unfolding)
            return;

        float t = Mathf.Clamp01((Time.time - _startTime) / _unfoldDuration);
        int frame = Mathf.RoundToInt(t * (_paper.Length - 1));
        _flag.sprite = _paper[frame];
        if (t >= 1f)
            _unfolding = false;
    }
}
