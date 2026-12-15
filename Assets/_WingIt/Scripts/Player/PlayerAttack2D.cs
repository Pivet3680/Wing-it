using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

// Read the movement flags after PlayerMovement2D updates them for this frame.
[DefaultExecutionOrder(10)]
public class PlayerAttack2D : MonoBehaviour
{
    [Header("Pet")]
    [SerializeField]
    private PetTransform2D _petTransform;

    [Header("Ammo Setting")]
    [SerializeField, Min(1)]
    private int _maxAmmo = 9;

    [SerializeField, Min(0.01f)]
    private float _reloadDuration = 1.2f;
    // 현재 남은 탄약
    private int _currentAmmo;
    // 재장전 진행 여부
    private bool _isReloading;
    // 남은 재장전 시간
    private float _reloadRemaining;

    public int MaxAmmo => _maxAmmo;

    public int CurrentAmmo => _currentAmmo;

    public bool IsReloading => _isReloading;

    // 현재 탄창 비율 (0 ~ 1)
    public float AmmoRatio =>
        (float)_currentAmmo / _maxAmmo;

    // 재장전 진행률 (0 ~ 1)
    public float ReloadProgress =>
        _isReloading
        ? 1f - Mathf.Clamp01(
            _reloadRemaining / _reloadDuration)
        : 0f;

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
    private static readonly int RunShotHash = Animator.StringToHash("RunShot");
    private static readonly int RunningHash = Animator.StringToHash("isRunning");
    private static readonly int GroundedHash = Animator.StringToHash("isGrounded");
    private static readonly int CrouchingHash = Animator.StringToHash("isCrouching");

    // Thresholds in RunLoop's blend tree. Each motion shares the same footfalls.
    private enum RunPose { Normal, Forward, ForwardRecoil, Back, BackRecoil, ForwardLower, BackLower }
    private float _shotTime = float.NegativeInfinity;

    // 메인 카메라 컴포넌트 참조
    private Camera _mainCamera;

    private PlayerMovement2D _movement;

    private void Awake()
    {
        // MainCamera 태그가 지정된 카메라를 가져와 저장
        _mainCamera = Camera.main;
        _movement = GetComponent<PlayerMovement2D>();

        // 게임 시작 시 탄창을 가득 채울
        _currentAmmo = _maxAmmo;
    }

    private void Update()
    {
        // 일시정지 중에는 모든 처리 중단
        if (Time.timeScale == 0f)
            return;

        if (_shotTime != float.NegativeInfinity)
            UpdateRunShot();
        
        // 블록 상태라면 재장전 취소 및 사격 제한
        if(_petTransform != null && _petTransform.IsBlock)
        {
            CancelReload();
            return;
        }

        // 재장전 진행
        if(_isReloading)
        {
            UpdateReload();
            return;
        }

        // 피격 경직 중에는 새로운 공격 및 재장전 불가
        if (_movement != null && _movement.IsKnockedBack)
            return;

        // Q키 수동 재장전
        if(Keyboard.current != null &&
            Keyboard.current.qKey.wasPressedThisFrame)
        {
            StartReload();

            if (_isReloading)
                return;
        }

        // 탄약이 없다면 자동 재장전
        if(_currentAmmo <= 0)
        {
            StartReload();
            return;
        }

        if (Mouse.current == null)
            return;

        // 마우스 좌클릭 사격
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

        // 실제 사격에 성공했을 때만 탄약 감소
        _currentAmmo--;

        PlayShootAnimation(direction);

        // 마지막 탄약을 사용하면 자동 재장전
        if(_currentAmmo <= 0)
        {
            StartReload();
        }
    }

    private void StartReload()
    {
        // 이미 재장전 중이라면 실행하지 않음
        if (_isReloading)
            return;

        // 탄창이 가득 차 있다면 실행하지 않음
        if (_currentAmmo >= _maxAmmo)
            return;

        // 블록 상태에서는 재장전 불가
        if (_petTransform != null && _petTransform.IsBlock)
            return;

        _isReloading = true;

        _reloadRemaining = _reloadDuration;
    }

    private void UpdateReload()
    {
        _reloadRemaining -= Time.deltaTime;

        if(_reloadRemaining <= 0f)
        {
            CompleteReload();
        }
    }

    private void CompleteReload()
    {
        // 탄창을 최대치까지 채움
        _currentAmmo = _maxAmmo;

        _isReloading = false;

        _reloadRemaining = 0f;
    }

    private void CancelReload()
    {
        if (!_isReloading)
            return;

        _isReloading = false;

        _reloadRemaining = 0f;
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
        _shotTime = Time.time;
        if (!UpdateRunShot())
            _animator.SetTrigger(ShootHash);
    }

    private bool UpdateRunShot()
    {
        float age = Time.time - _shotTime;
        if (age >= .42f || !_animator.GetBool(GroundedHash) || _animator.GetBool(CrouchingHash) ||
            _movement.IsKnockedBack || _movement.IsKicking || _movement.IsDashing ||
            (_petTransform && _petTransform.IsBlock))
        {
            _shotTime = float.NegativeInfinity;
            _animator.SetFloat(RunShotHash, (float)RunPose.Normal);
            return false;
        }

        // Keep RunLoop's clock advancing even when repeated shots restart the recoil.
        bool forward = _movement._aimDirection == _movement.FacingDirection;
        RunPose pose;
        if (age >= .33f)
            pose = forward ? RunPose.ForwardLower : RunPose.BackLower;
        else if (age >= .033f && age < .13f)
            pose = forward ? RunPose.ForwardRecoil : RunPose.BackRecoil;
        else
            pose = forward ? RunPose.Forward : RunPose.Back;
        _animator.SetFloat(RunShotHash, (float)pose);
        return _animator.GetBool(RunningHash);
    }
}
