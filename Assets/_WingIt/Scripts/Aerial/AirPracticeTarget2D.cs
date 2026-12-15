using UnityEngine;

// A reusable, non-lethal contact target for the free-flight test scene.
[RequireComponent(typeof(CircleCollider2D))]
public sealed class AirPracticeTarget2D : MonoBehaviour, IWindBladeReceiver
{
    [SerializeField] private SpriteRenderer _seal;
    private Vector3 _rest;
    private float _pulse;
    public int Hits { get; private set; }

    private void Awake() => _rest = _seal.transform.localPosition;

    public void ReceiveBlade(int damage, Vector2 contact)
    {
        Hits++;
        _pulse = 1;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<AirRide2D>(out var ride)) ride.ReactToHit();
    }

    private void Update()
    {
        if (_pulse <= 0) return;
        _pulse = Mathf.Max(0, _pulse - Time.deltaTime * 5.6f);
        _seal.transform.localPosition = _rest + Vector3.right * (.17f * _pulse);
        _seal.transform.localRotation = Quaternion.Euler(0, 0, -15 * _pulse);
        _seal.color = Color.Lerp(Color.white, new Color(.58f, .89f, 1), _pulse);
    }
}
