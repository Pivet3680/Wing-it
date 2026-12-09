using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class AimCursorUI : MonoBehaviour
{
    // 조준선 UI의 RectTransform 컴포넌트 참조
    private RectTransform _rectTransform;

    [Header("Reload UI")]
    [SerializeField] private PlayerAttack2D _playerAttack;
    [SerializeField] private GameObject _reloadGauge;
    [SerializeField] private Image _ringFill;

    [Header("Gauge Colors")]
    [SerializeField] private Color _ammoColor = Color.white;
    [SerializeField]
    private Color _reloadColor =
        new Color(1f, 0.8f, 0.3f);
    
    private void Awake()
    {
        // 자신의 RectTransform 컴포넌트를 찾아 저장
        _rectTransform = GetComponent<RectTransform>();        
    }

    // 오브젝트와 스크립트가 활성화된 상태가 될 때 호출
    private void OnEnable()
    {
        // 기본 마우스 커서를 숨김
        Cursor.visible = false;
        
    }

    private void LateUpdate()
    {
        // 마우스 위치 추적
        if (Mouse.current != null)
        {
            _rectTransform.position =
                Mouse.current.position.ReadValue();
        }        

        UpdateReloadGauge();
    }

    private void UpdateReloadGauge()
    {
        if (_playerAttack == null ||
            _ringFill == null ||
            _reloadGauge == null)
            return;

        // 평상시에도 게이지 표시
        if (!_reloadGauge.activeSelf)
            _reloadGauge.SetActive(true);

        if (_playerAttack.IsReloading)
        {
            // 재장전 진행률 표시
            _ringFill.fillAmount =
                _playerAttack.ReloadProgress;

            _ringFill.color = _reloadColor;
        }
        else
        {
            // 남은 탄약 비율 표시
            _ringFill.fillAmount =
                _playerAttack.AmmoRatio;

            _ringFill.color = _ammoColor;
        }
    }

    // 활성화된 스크립트가 비활성화될 때 호출
    private void OnDisable()
    {
        // 기본 마우스 커서를 다시 표시
        Cursor.visible = true;
    }
}