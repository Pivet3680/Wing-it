using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class AimCursorUI : MonoBehaviour
{
    // 조준선 UI의 RectTransform 컴포넌트 참조
    private RectTransform _rectTransform;
    private Canvas _canvas;
    private CanvasGroup _visibility;
    private bool _firstLateUpdate;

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
        _rectTransform = GetComponent<RectTransform>();
        _canvas = GetComponentInParent<Canvas>();
        _visibility = GetComponent<CanvasGroup>();
        if (_visibility == null)
            _visibility = gameObject.AddComponent<CanvasGroup>();
        _visibility.blocksRaycasts = false;
        _visibility.interactable = false;
    }

    private void OnEnable()
    {
        // A direct scene launch can render before the cursor canvas is ready.
        _visibility.alpha = 0f;
        _firstLateUpdate = true;
        Cursor.visible = false;
    }

    private void LateUpdate()
    {
        if (_firstLateUpdate)
        {
            // Finish layout and keep the cursor hidden through this frame.
            Canvas.ForceUpdateCanvases();
            UpdateCursorPosition();
            UpdateReloadGauge();
            _firstLateUpdate = false;
            return;
        }

        if (!UpdateCursorPosition())
            return;

        UpdateReloadGauge();
        _visibility.alpha = 1f;
    }

    private bool UpdateCursorPosition()
    {
        if (Mouse.current == null || _canvas == null ||
            !(_rectTransform.parent is RectTransform parent))
            return false;

        Camera eventCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : _canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(
            parent, Mouse.current.position.ReadValue(), eventCamera, out Vector3 worldPosition))
            return false;

        _rectTransform.position = worldPosition;
        return true;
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