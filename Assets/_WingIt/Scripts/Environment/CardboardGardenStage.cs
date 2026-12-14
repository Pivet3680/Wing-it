using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class CardboardGardenStage : MonoBehaviour
{
    [SerializeField] private Rigidbody2D _player;
    [SerializeField] private PlayerMovement2D _movement;
    [SerializeField] private Transform _pet;
    [SerializeField] private Transform _finish;
    [SerializeField] private Transform _backdrop;
    [SerializeField] private Vector2 _cameraLimits = new Vector2(1.5f, 38.4f);
    [SerializeField] private float _fallHeight = -6f;

    private Vector2 _spawn;
    private Vector3 _petOffset;
    private Vector3 _backdropOrigin;
    private Vector3 _backdropScale;
    private float _cameraOrigin;
    private float _cameraHeight;
    private float _cameraVelocity;
    private Camera _camera;
    private Collider2D _playerCollider;
    private bool _finished;

    private void Awake()
    {
        _camera = GetComponent<Camera>();
        _playerCollider = _player.GetComponent<Collider2D>();
        _spawn = _player.position;
        _petOffset = _pet.position - _player.transform.position;
        _cameraOrigin = transform.position.x;
        _cameraHeight = transform.position.y;
        if (_backdrop != null)
        {
            _backdropOrigin = _backdrop.position;
            _backdropScale = _backdrop.localScale;
        }
    }

    private void LateUpdate()
    {
        var keyboard = Keyboard.current;
        if (_player.position.y < _fallHeight || (keyboard != null && keyboard.rKey.wasPressedThisFrame))
            Restart();

        float feet = _playerCollider.bounds.min.y;
        if (Mathf.Abs(_player.position.x - _finish.position.x) < 0.65f &&
            Mathf.Abs(feet - _finish.position.y) < 0.2f)
            _finished = true;

        Vector3 cameraPosition = transform.position;
        float target = Mathf.Clamp(_player.transform.position.x + 2f, _cameraLimits.x, _cameraLimits.y);
        cameraPosition.x = Mathf.SmoothDamp(cameraPosition.x, target, ref _cameraVelocity, 0.19f);
        cameraPosition.y = _cameraHeight + Mathf.SmoothStep(0f, 0.67f,
            Mathf.InverseLerp(11f, 27f, cameraPosition.x));
        transform.position = cameraPosition;

        if (_backdrop != null)
        {
            float aspectScale = Mathf.Max(1f, _camera.aspect / (16f / 9f));
            _backdrop.localScale = new Vector3(_backdropScale.x * aspectScale, _backdropScale.y, 1f);
            _backdrop.position = _backdropOrigin +
                new Vector3((cameraPosition.x - _cameraOrigin) * 0.96f, cameraPosition.y - _cameraHeight, 0f);
        }
    }

    private void Restart()
    {
        _movement.enabled = false;
        _player.position = _spawn;
        _player.transform.position = _spawn;
        _player.linearVelocity = Vector2.zero;
        _movement.enabled = true;
        _pet.position = _player.transform.position + _petOffset;
        var cameraPosition = transform.position;
        cameraPosition.x = _cameraOrigin;
        cameraPosition.y = _cameraHeight;
        transform.position = cameraPosition;
        _cameraVelocity = 0f;
        _finished = false;
    }

    private void OnGUI()
    {
        if (!_finished)
            return;

        var box = new Rect(Screen.width * 0.5f - 108f, 24f, 216f, 64f);
        GUI.Box(box, GUIContent.none);
        var heading = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 19 };
        var hint = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
        GUI.Label(new Rect(box.x, box.y + 7f, box.width, 28f), "Stage Clear", heading);
        GUI.Label(new Rect(box.x, box.y + 35f, box.width, 20f), "R  Replay", hint);
    }
}
