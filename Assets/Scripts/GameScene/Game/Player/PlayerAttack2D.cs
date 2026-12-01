using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerAttack2D : MonoBehaviour
{
    // 총알 프리팹의 Projectile2D 컴포넌트 참조
    [SerializeField] private Projectile2D _bulletPrefab;

    // 총알이 생성될 위치의 Transform 참조
    [SerializeField] private Transform _firePoint;
    // 총알이 발사 위치 변동점
    [SerializeField] private float _fireOffset = 0.5f;
    //사격 애니메이션 제어
    [SerializeField] private Animator _animator;

    private static readonly int ShootHash =
        Animator.StringToHash("Shoot");

    private static readonly int AimAngleHash =
        Animator.StringToHash("AimAngle");
    private static readonly int ShootStateHash =
        Animator.StringToHash("ShootState");

    // 메인 카메라 컴포넌트 참조
    private Camera _mainCamera;

    private PlayerMovement2D _movement;

    private void Awake()
    {
        // MainCamera 태그가 지정된 카메라를 가져와 저장
        _mainCamera = Camera.main;
        _movement = GetComponent<PlayerMovement2D>();
    }

    private void Update()
    {
        // 마우스 장치가 없다면 이번 Update 종료
        if (Mouse.current == null) return;

        // 게임 시간 배율이 0이면 이번 Update 종료
        if (Time.timeScale == 0f) return;

        // 마우스 왼쪽 버튼을 새롭게 누른 순간 감지
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            Fire();
        }
    }

    private void Fire()
    {
        // 마우스의 화면 좌표를 게임 월드 좌표로 변환
        Vector2 mousePosition =
            _mainCamera.ScreenToWorldPoint(
                Mouse.current.position.ReadValue()
            );

        // FirePoint의 Vector3 좌표를 Vector2로 형 변환
        // 목표 위치 - 출발 위치로 방향 벡터 계산
        Vector2 direction =
            mousePosition - (Vector2)_firePoint.position;

        // 방향 벡터 길이의 제곱을 검사
        // 마우스와 발사 위치가 거의 동일하면 발사하지 않음
        if (direction.sqrMagnitude < 0.0001f) return;

        // 조준 방향에 따라 바뀔, 총알 생성 위치 게산
        Vector2 spawnPosition =
            (Vector2)_firePoint.position
            + direction.normalized * _fireOffset;

        // 총알 프리팹을 FirePoint 위치에 기본 회전값으로 생성
        // 생성된 Projectile2D 컴포넌트를 bullet 변수에 저장
        Projectile2D bullet = Instantiate(
            _bulletPrefab,
            spawnPosition,
            Quaternion.identity
        );

        // 생성된 총알의 Launch 메서드를 호출하여
        // 계산한 방향으로 발사
        bullet.Launch(direction);

        // 사격 애니메이션 재생
        PlayShootAnimation(direction);
    }

    private void PlayShootAnimation(Vector2 direction)
    {
        // 사격 방향을 이동 스크립트에 전달
        _movement.SetAimDirection(direction);

        float angle = Mathf.Atan2(
            direction.y,
            Mathf.Abs(direction.x)
          ) * Mathf.Rad2Deg;

        int aimAngle =
            Mathf.RoundToInt(angle / 45f) * 45;

        aimAngle = Mathf.Clamp(aimAngle, 0, 90);

        _animator.SetFloat(ShootStateHash, 0f);
        _animator.SetFloat(AimAngleHash, aimAngle);
        _animator.SetTrigger(ShootHash);
    }
}