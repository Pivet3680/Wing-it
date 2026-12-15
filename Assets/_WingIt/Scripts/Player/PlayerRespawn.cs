using System;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerRespawn : MonoBehaviour
{
    [Header("Death Setting")]
    [SerializeField] private float _deathY = -10f;

    [Header("Respawn Setting")]
    [SerializeField] private Transform _spawnPoint;
    [SerializeField] private StageCheckpoint2D[] _checkpoints = Array.Empty<StageCheckpoint2D>();
    [SerializeField] private PetTransform2D _pet;

    private Rigidbody2D _rb;
    private PlayerHealth2D _health;
    private PlayerMovement2D _movement;
    private Vector2 _initialPosition;
    private StageCheckpoint2D _currentCheckpoint;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _health = GetComponent<PlayerHealth2D>();
        _movement = GetComponent<PlayerMovement2D>();
        _initialPosition = _rb.position;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || _rb.position.y >= _deathY)
            return;

        if (_health == null || _health.TakeFallDamage())
            Respawn();
    }

    public void ReachCheckpoint(StageCheckpoint2D checkpoint)
    {
        if (checkpoint == null || checkpoint.SpawnPoint == null || (_health != null && _health.IsDead))
            return;

        if (_currentCheckpoint != null && checkpoint.ProgressionIndex <= _currentCheckpoint.ProgressionIndex)
            return;

        if (Array.IndexOf(_checkpoints, checkpoint) < 0)
            return;

        _currentCheckpoint = checkpoint;
        foreach (var marker in _checkpoints)
            if (marker != null)
                marker.ShowProgress(checkpoint.ProgressionIndex, marker == checkpoint);
    }

    private void Respawn()
    {
        Transform spawn = _currentCheckpoint != null ? _currentCheckpoint.SpawnPoint : _spawnPoint;
        Vector2 target = spawn != null ? (Vector2)spawn.position : _initialPosition;
        Vector2 delta = target - _rb.position;

        _movement?.ResetAfterRespawn();
        _rb.linearVelocity = Vector2.zero;
        _rb.angularVelocity = 0f;
        _rb.position = target;
        transform.position = new Vector3(target.x, target.y, transform.position.z);
        if (TryGetComponent(out PlayerDustVFX2D dust))
            dust.ResetAfterWarp();
        CinemachineCore.OnTargetObjectWarped(transform, delta);
        _pet?.ReturnToPlayerAfterRespawn();
    }
}
