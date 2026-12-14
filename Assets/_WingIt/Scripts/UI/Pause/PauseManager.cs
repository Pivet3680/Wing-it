using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject _pauseMenu;
    [SerializeField] private GameObject _aimCursorUI;
    [SerializeField] private GameObject _resumeButton;

    // 추가: 스테이지 클리어 상태 참조
    [Header("Stage State")]
    [SerializeField]
    private StageClearController _stageClearController;

    [Header("Scene Settings")]
    [SerializeField] private string _stageSelectSceneName;
    [SerializeField] private string _titleSceneName;

    private bool _isPaused = false;

    public bool Ispause => _isPaused;

    // 추가: 일시정지 기능 사용 가능 여부
    private bool CanPause =>
        _stageClearController == null ||
        !_stageClearController.IsCleared;

    private void Awake()
    {
        _pauseMenu.SetActive(false);
    }

    private void Update()
    {
        // 추가: 클리어 이후 입력 차단
        if (!CanPause)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TogglePause();
        }
    }

    public void TogglePause()
    {
        // 추가: UI 버튼을 통한 호출도 차단
        if (!CanPause)
            return;

        if (_isPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        // 추가
        if (!CanPause)
            return;

        _isPaused = true;
        Time.timeScale = 0f;

        _pauseMenu.SetActive(true);

        if (_resumeButton != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(_resumeButton);

        if (_aimCursorUI != null)
            _aimCursorUI.SetActive(false);

        Cursor.visible = true;
    }

    public void Resume()
    {
        // 추가
        if (!CanPause)
            return;

        _isPaused = false;
        Time.timeScale = 1f;

        _pauseMenu.SetActive(false);

        // 조준점 활성화
        if (_aimCursorUI != null)
            _aimCursorUI.SetActive(true);

        // 일반 마우스 커서 숨김
        Cursor.visible = _aimCursorUI == null;
    }

    public void RestartStage()
    {
        if (_isPaused && CanPause)
            LoadScene(gameObject.scene.path);
    }

    // 스테이지 선택창 이동
    public void GoToStageSelect()
    {
        LoadScene(_stageSelectSceneName);
    }

    // 타이틀 화면 이동
    public void GotoTitle()
    {
        LoadScene(_titleSceneName);
    }

    // 공통 씬 전환 처리
    private void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"불러 올 수 없는 씬 : {sceneName}");
            return;
        }

        Time.timeScale = 1f;
        Cursor.visible = true;

        SceneManager.LoadScene(sceneName);
    }

    // 게임 종료
    public void QuitGame()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
    }
}
