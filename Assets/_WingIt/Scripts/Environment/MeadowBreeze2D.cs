using UnityEngine;

// Only paper decorations move. Each parallax root still owns its layer's position.
[DisallowMultipleComponent]
public sealed class MeadowBreeze2D : MonoBehaviour
{
    [SerializeField] private Transform[] _kites = System.Array.Empty<Transform>();
    [SerializeField] private Transform[] _oats = System.Array.Empty<Transform>();
    private Vector3[] _origins;
    private Vector3[] _roots;
    private float[] _heights;

    private void Awake()
    {
        _origins = System.Array.ConvertAll(_kites, kite => kite.localPosition);
        _heights = System.Array.ConvertAll(_oats, stalk =>
            stalk.GetComponent<SpriteRenderer>().bounds.extents.y * .9f);
        _roots = new Vector3[_oats.Length];
        for (int i = 0; i < _oats.Length; i++)
            _roots[i] = _oats[i].localPosition - Vector3.up * _heights[i];
    }

    private void LateUpdate()
    {
        float t = Time.time;
        for (int i = 0; i < _kites.Length; i++)
        {
            float phase = t * .88f + i * 2.4f;
            _kites[i].localPosition = _origins[i] +
                new Vector3(.28f * Mathf.Sin(phase), .17f * Mathf.Cos(phase * 1.7f));
            _kites[i].localRotation = Quaternion.Euler(0, 0, 7f * Mathf.Sin(phase * 1.36f));
        }

        for (int i = 0; i < _oats.Length; i++)
        {
            var stalk = _oats[i];
            float phase = 2.6f * t - .82f * _roots[i].x;
            float angle = 3.2f * Mathf.Sin(phase) + 1.5f * Mathf.Sin(phase * 1.7f);
            var rotation = Quaternion.Euler(0, 0, angle);
            stalk.SetLocalPositionAndRotation(_roots[i] + rotation * (Vector3.up * _heights[i]), rotation);
        }
    }
}
