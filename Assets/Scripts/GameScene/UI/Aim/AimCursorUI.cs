using UnityEngine;
using UnityEngine.InputSystem;

public class AimCursorUI : MonoBehaviour
{
    // 조준선 UI의 RectTransform 컴포넌트 참조
    private RectTransform _rectTransform;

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

    private void Update()
    {
        // 현재 마우스 장치가 없다면 이번 Update 종료
        if (Mouse.current == null) return;

        // 현재 마우스의 화면 좌표를 읽어
        // 조준선 UI의 위치를 갱신
        _rectTransform.position =
            Mouse.current.position.ReadValue();
    }

    // 활성화된 스크립트가 비활성화될 때 호출
    private void OnDisable()
    {
        // 기본 마우스 커서를 다시 표시
        Cursor.visible = true;
    }
}