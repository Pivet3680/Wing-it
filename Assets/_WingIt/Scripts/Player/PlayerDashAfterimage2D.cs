using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class PlayerDashAfterimage2D : MonoBehaviour
{
    private const int StampCount = 3;
    private const float Spacing = 1.55f;
    private const float MinimumTravel = 0.2f;
    private const float Lifetime = 0.24f;
    private const float HoldTime = 0.045f;
    private static readonly Color PaperColor = new(1f, 0.95f, 0.82f);

    [SerializeField] private Sprite _dashPose;
    [SerializeField] private Shader _paperShader;

    private readonly SpriteRenderer[] _stamps = new SpriteRenderer[StampCount];
    private readonly float[] _spawnTimes = new float[StampCount];
    private SpriteRenderer _player;
    private Material _paperMaterial;
    private Vector2 _origin;
    private int _direction;
    private int _nextStamp = StampCount;

    private void Awake()
    {
        if (_dashPose == null || _paperShader == null)
            return;

        _player = GetComponent<SpriteRenderer>();
        _paperMaterial = new Material(_paperShader);
        for (int i = 0; i < StampCount; i++)
        {
            var effect = new GameObject("Dash Paper " + (i + 1));
            effect.transform.SetParent(transform.parent, false);
            effect.layer = gameObject.layer;

            var renderer = effect.AddComponent<SpriteRenderer>();
            renderer.sprite = _dashPose;
            renderer.sharedMaterial = _paperMaterial;
            renderer.enabled = false;
            _stamps[i] = renderer;
        }
    }

    public void Begin(Vector2 origin, int direction)
    {
        Clear();
        _origin = origin;
        _direction = direction;
        _nextStamp = 0;
    }

    public void Sample(Vector2 position)
    {
        if (!isActiveAndEnabled || _paperMaterial == null || _nextStamp == StampCount)
            return;

        float travel = (position.x - _origin.x) * _direction;
        if (travel < MinimumTravel)
            return;

        // 실제 대시가 통과한 지점에만 종이 실루엣을 남긴다.
        while (_nextStamp < StampCount && travel >= _nextStamp * Spacing)
        {
            Vector2 point = Vector2.Lerp(_origin, position, _nextStamp * Spacing / travel);
            SpriteRenderer stamp = _stamps[_nextStamp];
            stamp.transform.SetPositionAndRotation(new Vector3(point.x, point.y, transform.position.z), transform.rotation);
            stamp.transform.localScale = transform.localScale;
            stamp.sortingLayerID = _player.sortingLayerID;
            stamp.sortingOrder = _player.sortingOrder - 1;
            stamp.flipX = _direction < 0;
            stamp.color = GetColor(_nextStamp, 1f);
            stamp.enabled = true;
            _spawnTimes[_nextStamp] = Time.time;
            _nextStamp++;
        }
    }

    private void LateUpdate()
    {
        for (int i = 0; i < _nextStamp; i++)
        {
            SpriteRenderer stamp = _stamps[i];
            if (stamp == null || !stamp.enabled)
                continue;

            float remaining = Fade(_spawnTimes[i]);
            stamp.enabled = remaining > 0f;
            stamp.color = GetColor(i, remaining);
        }
    }

    private static float Fade(float start)
    {
        float progress = (Time.time - start - HoldTime) / (Lifetime - HoldTime);
        return 1f - Mathf.SmoothStep(0f, 1f, progress);
    }

    private static Color GetColor(int index, float opacity)
    {
        Color color = PaperColor;
        color.a = (0.82f - index * 0.12f) * opacity;
        return color;
    }

    public void Clear()
    {
        _nextStamp = StampCount;
        foreach (SpriteRenderer stamp in _stamps)
        {
            if (stamp != null)
                stamp.enabled = false;
        }
    }

    private void OnDisable() => Clear();

    private void OnDestroy()
    {
        foreach (SpriteRenderer stamp in _stamps)
        {
            if (stamp != null)
                Destroy(stamp.gameObject);
        }

        if (_paperMaterial != null)
            Destroy(_paperMaterial);
    }
}
