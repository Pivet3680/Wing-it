using Unity.Cinemachine;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CinemachinePositionComposer))]
public sealed class FallFollowDamping2D : CinemachineExtension
{
    [Header("Fast fall (units/sec)")]
    [SerializeField, Min(0.01f)] private float _fastFallStartSpeed = 10f;
    [SerializeField, Min(0.01f)] private float _fullFallSpeed = 18f;
    [SerializeField, Min(0f)] private float _fallYDamping = 0.25f;

    [Header("Fast horizontal movement (units/sec)")]
    [SerializeField, Min(0.01f)] private float _horizontalSpeedThreshold = 8f;
    [SerializeField, Min(0.01f)] private float _fullHorizontalSpeed = 15f;
    [SerializeField, Min(0f)] private float _fastXDamping = 0.25f;

    [Header("Blend times (seconds)")]
    [SerializeField, Min(0.01f)] private float _engageSeconds = 0.06f;
    [SerializeField, Min(0.01f)] private float _releaseSeconds = 0.20f;

    private CinemachinePositionComposer _composer;
    private Vector3? _savedDamping;
    private Vector2 _boost;

    protected override void Awake()
    {
        base.Awake();
        _composer = GetComponent<CinemachinePositionComposer>();
    }

    public override void PrePipelineMutateCameraStateCallback(
        CinemachineVirtualCameraBase vcam, ref CameraState state, float deltaTime)
    {
        if (!Application.isPlaying || vcam != ComponentOwner || _composer == null)
            return;

        RestoreDamping();
        if (deltaTime < 0f || vcam.Follow == null ||
            !vcam.Follow.TryGetComponent(out Rigidbody2D target))
        {
            _boost = Vector2.zero;
            return;
        }

        if (deltaTime == 0f)
            return;

        Vector2 speed = target.linearVelocity;
        float horizontal = BoostFor(Mathf.Abs(speed.x), _horizontalSpeedThreshold, _fullHorizontalSpeed);
        float fall = BoostFor(-speed.y, _fastFallStartSpeed, _fullFallSpeed);

        _boost.x = Blend(_boost.x, horizontal, deltaTime);
        _boost.y = Blend(_boost.y, fall, deltaTime);

        if (_boost == Vector2.zero)
            return;

        Vector3 normal = _composer.Damping;
        _savedDamping = normal;
        _composer.Damping = new Vector3(
            Mathf.Lerp(normal.x, Mathf.Min(normal.x, _fastXDamping), _boost.x),
            Mathf.Lerp(normal.y, Mathf.Min(normal.y, _fallYDamping), _boost.y),
            normal.z);
    }

    protected override void PostPipelineStageCallback(
        CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage == CinemachineCore.Stage.Finalize && vcam == ComponentOwner)
            RestoreDamping();
    }

    private static float BoostFor(float speed, float threshold, float fullSpeed)
    {
        return Mathf.InverseLerp(threshold, Mathf.Max(threshold + 0.01f, fullSpeed), speed);
    }

    private float Blend(float current, float target, float deltaTime)
    {
        float seconds = target > current ? _engageSeconds : _releaseSeconds;
        return Mathf.MoveTowards(current, target, deltaTime / Mathf.Max(0.01f, seconds));
    }

    private void OnDisable()
    {
        RestoreDamping();
        _boost = Vector2.zero;
    }

    private void RestoreDamping()
    {
        if (_savedDamping is Vector3 normal && _composer != null)
            _composer.Damping = normal;

        _savedDamping = null;
    }
}
