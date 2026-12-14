using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class StageClearController : MonoBehaviour
{
    [Header("Silhouette Targets")]
    [SerializeField]
    private Transform[] _silhouetteRoots;

    [Header("Player Controls")]
    [SerializeField]
    private MonoBehaviour[] _disableOnClear;

    [Header("Storybook ending (optional)")]
    [SerializeField] private StorybookPortal _page;
    [SerializeField] private PetTransform2D _companion;
    [SerializeField] private Canvas _gameplayHud;

    [Header("Clear UI")]
    [SerializeField]
    private GameObject _clearUI;
    [SerializeField]
    private GameObject _pauseBtn;

    [Header("Clear Settings")]
    [SerializeField]
    private float _fadeDuration = 0.2f;

    [Header("Postcard")]
    [SerializeField] private string _stageId;
    [SerializeField] private string _resultTitle;
    [SerializeField] private Sprite _resultSilhouette;
    [SerializeField] private bool _insetIllustration;

    [Header("Result Data References")]
    [SerializeField]
    private StageTimer _stageTimer;
    [SerializeField]
    private PlayerHealth2D _playerHealth;
    [SerializeField]
    private StageCollectionManager _collectionManager;

    [SerializeField, Min(0f)]
    private float _targetClearTime = 0f;

    [Header("Result Scene")]
    [SerializeField]
    private string _resultSceneName = "StageResultScene";
    [SerializeField, Min(0f)]
    private float _clearBannerDuration = 1.5f;

    [SerializeField]
    private Color _silhouetteColor = Color.black;

    [SerializeField, Range(0f, 1f)]
    private float _silhouetteStrength = 0.65f;

    private bool _isCleared;
    public bool IsCleared => _isCleared;

    private void Awake()
    {
        _clearUI.SetActive(false);
    }

    public void ClearStage() => ClearStage(_page);

    internal void ClearStage(StorybookPortal page)
    {
        // 중복 클리어 방지
        if (_isCleared || (_playerHealth && _playerHealth.IsDead) || Time.timeScale == 0f)
            return;

        // 필수 참조 확인
        if(_stageTimer == null ||
            _playerHealth == null||
            _collectionManager == null)
        {
            Debug.LogError("결과 데이터 참조가 누락되었습니다.");
            return;
        }

        _isCleared = true;
        _playerHealth.LockForStageClear();

        // 클리어 순간 저장
        SaveResultData();

        StartCoroutine(ClearRoutine(page));
    }

    private IEnumerator ClearRoutine(StorybookPortal page)
    {
        // 플레이어 조작 차단
        foreach (MonoBehaviour script in _disableOnClear)
        {
            if (script != null)
                script.enabled = false;
        }

        // 일시 정지 버튼 숨김
        if (_pauseBtn != null)
            _pauseBtn.SetActive(false);

        // 게임 정지
        Time.timeScale = 0f;

        if (page && !_companion) _companion = FindAnyObjectByType<PetTransform2D>();
        if (page && page.Ready && _companion && Camera.main)
        {
            if (!_gameplayHud && _pauseBtn) _gameplayHud = _pauseBtn.GetComponentInParent<Canvas>(true);
            if (_gameplayHud) _gameplayHud.enabled = false;
            yield return page.Finish(_playerHealth, _companion, _resultSceneName);
            yield break;
        }

        // 실루엣 전환
        yield return StartCoroutine(FadeSilhouette());

        // 클리어 UI 표시
        _clearUI.SetActive(true);

        // 클리어 배너 표시 시간 대기
        yield return new WaitForSecondsRealtime(
            _clearBannerDuration);

        // 결과씬으로 이동
        SceneManager.LoadScene(_resultSceneName);
    }

    private IEnumerator FadeSilhouette()
    {
        float elapsed = 0f;

        while (elapsed < _fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / _fadeDuration);

            ApplySilhouette(t);

            yield return null;
        }

        ApplySilhouette(1f);
    }

    private void ApplySilhouette(float t)
    {
        foreach (Transform root in _silhouetteRoots)
        {
            if (root == null)
                continue;

            // 공통 실루엣 색상 계산
            Color color = Color.Lerp(
                Color.white,
                _silhouetteColor,
                t * _silhouetteStrength);

            // 일반 스프라이트
            SpriteRenderer[] sprites =
                root.GetComponentsInChildren<SpriteRenderer>();

            foreach (SpriteRenderer sprite in sprites)
            {
                color.a = sprite.color.a;
                sprite.color = color;
            }

            // 타일맵
            Tilemap[] tilemaps =
                root.GetComponentsInChildren<Tilemap>();

            foreach (Tilemap tilemap in tilemaps)
            {
                color.a = tilemap.color.a;
                tilemap.color = color;
            }

            // UI 이미지 및 텍스트 (추가)
            Graphic[] graphics =
                root.GetComponentsInChildren<Graphic>();

            foreach (Graphic graphic in graphics)
            {
                color.a = graphic.color.a;
                graphic.color = color;
            }
        }
    }

    private void SaveResultData()
    {
        // 타이머 중지
        _stageTimer.StopTimer();

        // 스테이지 정보
        StageResultData.StageName =
            SceneManager.GetActiveScene().name;
        StageResultData.StageTitle = $"{_stageId} {_resultTitle}".Trim();
        if (string.IsNullOrEmpty(StageResultData.StageTitle))
            StageResultData.StageTitle = StageResultData.StageName;
        StageResultData.ResultSilhouette = _resultSilhouette;
        StageResultData.InsetIllustration = _insetIllustration;

        // 클리어 시간
        StageResultData.ClearTime =
            _stageTimer.ElapsedTime;

        StageResultData.TargetTime =
            _targetClearTime;

        // 플레이어 체력
        StageResultData.CurrentHp =
            _playerHealth.CurrentHealth;

        StageResultData.MaxHp =
            _playerHealth.MaxHealth;

        // 수집품 획득 정보
        StageResultData.CollectedItems =
            new bool[_collectionManager.TotalCount];

        for(int i = 0;
            i < _collectionManager.TotalCount; i++)
        {
            StageResultData.CollectedItems[i] =
                _collectionManager.IsCollected(i);
        }

        StageResultData.HasResult = true;
    }
}
