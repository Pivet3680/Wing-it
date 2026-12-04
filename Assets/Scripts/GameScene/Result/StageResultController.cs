using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class StageResultController : MonoBehaviour
{
    [Header("Result UI")]
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _healthText;
    [SerializeField] private TMP_Text _rankText;

    [SerializeField] private Image[] _collectionIcons;

    [Header("Collection Colors")]
    [SerializeField]
    private Color _collectedColor = Color.white;

    [SerializeField]
    private Color _uncollectedColor =
        new Color(0.2f, 0.1f, 0.25f, 0.3f);


    [Header("Scene Settings")]
    [SerializeField]
    private string _stageSelectSceneName =
        "StageSelectScene";

    [Header("Input Settings")]
    [SerializeField, Min(0f)]
    private float _inputDelay = 0.5f;

    private float _elapsedTime;
    private bool _isLeaving;

    private void Awake()
    {
        // 게임 시간 복구
        Time.timeScale = 1f;

        // 일반 마우스 커서 표시
        Cursor.visible = true;
    }

    private void Start()
    {
        if (!StageResultData.HasResult)
        {
            Debug.LogWarning("클리어 결과 데이터가 없습니다");
            return;
        }

        DisplayResult();
    }

    private void DisplayResult()
    {
        // 클리어 타임
        int totalSeconds = Mathf.FloorToInt(
            StageResultData.ClearTime);

        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;

        _timeText.text =
            $"Time : {minutes:00} : {seconds:00}";

        // 남은 체력
        _healthText.text =
            $"HP : {StageResultData.CurrentHp}" +
            $" / {StageResultData.MaxHp}";

        // 수집품 표시
        for (int i = 0;
            i < _collectionIcons.Length; i++)
        {
            bool collected =
                StageResultData.CollectedItems != null &&
                i < StageResultData.CollectedItems.Length &&
                StageResultData.CollectedItems[i];

            _collectionIcons[i].color = collected
                ? _collectedColor
                : _uncollectedColor;
        }

        // 랭크 표시
        _rankText.text =
            $"Rank : {StageResultData.Rank}";
    }

    private void Update()
    {
        if (_isLeaving)
            return;

        // 결과 화면 진입 직후 클릭 방지
        _elapsedTime += Time.unscaledDeltaTime;

        if (_elapsedTime < _inputDelay)
            return;

        // 마우스 입력 확인
        if (Mouse.current == null)
            return;

        // 마우스 왼쪽 클릭
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            ReturnToStageSelect();
        }
    }

    public void ReturnToStageSelect()
    {
        if (_isLeaving)
            return;

        if (!Application.CanStreamedLevelBeLoaded(
            _stageSelectSceneName))
        {
            Debug.LogWarning(
                $"불러올 수 없는 씬 : {_stageSelectSceneName}");
            return;
        }

        _isLeaving = true;

        StageResultData.HasResult = false;

        SceneManager.LoadScene(_stageSelectSceneName);
    }
}