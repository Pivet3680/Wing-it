using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class PaperContactShadow2D : MonoBehaviour
{
    [SerializeField] private Collider2D _body;
    [SerializeField] private LayerMask _ground;
    [SerializeField, Tooltip("World-space adjustment after ground projection.")] private Vector2 _positionOffset;
    [SerializeField, Min(.1f)] private float _width = 1.6f;
    [SerializeField, Min(.1f)] private float _fadeHeight = 2.65f;
    [SerializeField, Range(0f, 1f)] private float _opacity = .64f;

    private SpriteRenderer _shadow;

    private void Awake() => _shadow = GetComponent<SpriteRenderer>();

    private void OnDisable() => _shadow.enabled = false;

    private void LateUpdate()
    {
        if (!_body || !_body.isActiveAndEnabled)
        {
            _shadow.enabled = false;
            return;
        }

        var bounds = _body.bounds;
        Vector2 foot = new(bounds.center.x, bounds.min.y);
        var hit = Physics2D.Raycast(foot + Vector2.up * .12f, Vector2.down, _fadeHeight + .12f, _ground);
        if (!hit || hit.normal.y < .8f)
        {
            _shadow.enabled = false;
            return;
        }

        float lift = Mathf.Clamp01((foot.y - hit.point.y) / _fadeHeight);
        float width = _width * (1f - lift * .48f);
        // 발 아래 단면에서 양옆의 빈 공간을 제외한다. 틈 위로 그림자가 이어지지 않는다.
        Vector2 probe = hit.point + Vector2.down * .055f;
        float left = Edge(probe, Vector2.left, width * .42f);
        float right = Edge(probe, Vector2.right, width * .58f);
        transform.position = new Vector3(hit.point.x + (right - left) * .5f, hit.point.y - .045f, .01f)
            + (Vector3)_positionOffset;
        var size = _shadow.sprite.bounds.size;
        transform.localScale = new Vector3((left + right) / size.x, (.32f - lift * .07f) / size.y, 1f);
        _shadow.color = new Color(1f, 1f, 1f, _opacity * (1f - lift));
        _shadow.enabled = true;
    }

    private float Edge(Vector2 origin, Vector2 side, float reach)
    {
        var edge = Physics2D.Raycast(origin + side * reach, -side, reach, _ground);
        return edge ? reach - edge.distance : reach;
    }
}
