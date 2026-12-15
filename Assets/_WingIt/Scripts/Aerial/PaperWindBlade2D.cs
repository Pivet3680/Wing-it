using UnityEngine;

public interface IWindBladeReceiver
{
    void ReceiveBlade(int damage, Vector2 contact);
}

public sealed class PaperWindBlade2D : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _slice, _spark;
    [SerializeField] private AudioSource _impact;
    [SerializeField] private LayerMask _hitLayers;
    [SerializeField, Min(.01f)] private float _radius = .21f;
    [SerializeField, Min(1)] private int _damage = 1;
    private float _speed, _remaining, _age;
    private Vector2 _direction;
    private bool _spent;
    private Vector3 _scale;

    public void Launch(Vector2 direction, float speed, float lifetime)
    {
        _direction = direction.sqrMagnitude > .000001f ? direction.normalized : Vector2.right;
        transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg);
        _speed = speed;
        _remaining = lifetime;
        _scale = _slice.transform.localScale;
        _spark.enabled = false;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        _age += dt;
        if (_spent)
        {
            float t = Mathf.Clamp01(_age / .15f);
            _spark.transform.localScale = Vector3.one * Mathf.Lerp(.38f, 1.07f, t) / _spark.sprite.bounds.size.x;
            _spark.transform.localRotation = Quaternion.Euler(0, 0, -24 * t);
            _spark.color = new Color(1, 1, 1, 1 - t * t);
            if (t >= 1) Destroy(gameObject);
            return;
        }

        // Sweep the full step so fast crescents cannot tunnel through a narrow target.
        float step = _speed * Mathf.Min(dt, _remaining);
        RaycastHit2D hit = Physics2D.CircleCast(transform.position, _radius, _direction, step, _hitLayers);
        if (hit.collider)
        {
            _spent = true;
            _age = 0;
            _slice.enabled = false;
            _spark.enabled = true;
            transform.position = hit.point;
            if (_impact) _impact.Play();
            var receiver = hit.collider.GetComponentInParent<IWindBladeReceiver>();
            if (receiver != null) receiver.ReceiveBlade(_damage, hit.point);
            else if (hit.collider.GetComponentInParent<EnemyHealth2D>() is { } enemy)
                enemy.TakeDamage(_damage, hit.point);
            return;
        }

        transform.position += (Vector3)(_direction * step);
        _slice.transform.localScale = _scale * Mathf.Lerp(.48f, 1, _age / .055f);
        _remaining -= dt;
        if (_remaining <= 0) Destroy(gameObject);
    }
}
