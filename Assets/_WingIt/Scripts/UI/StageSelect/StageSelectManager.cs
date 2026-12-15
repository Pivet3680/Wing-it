using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StageSelectManager : MonoBehaviour
{
    [SerializeField] private StageNodeUI[] _stageNodes;
    [SerializeField] private RectTransform _book, _folio;
    [SerializeField] private AudioSource _audio;
    [Header("Stage information")]
    [SerializeField] private TMP_Text _stageNameText, _stageStatusText, _number, _rankLabel, _quillCount;
    [SerializeField] private Image _heading, _rank;
    [SerializeField] private GameObject _tick;
    [SerializeField] private Sprite _emptySeal, _quill, _missing;
    [SerializeField] private Image[] _quills;

    private int _selectedIndex;
    private bool _isLoading;
    private StageNodeUI _stamping;
    private StageMapRecord _run;
    private float _time, _fallHeight, _runUntil;
    private bool BelowBest(StageNodeUI node) =>
        _run.Achievements < node.Best.Achievements || _run.Quills < node.Best.Quills;
    private Vector2 _focus, _folioOrigin;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _folioOrigin = _folio.anchoredPosition;
        int index = 0;
        for (int i = 0; i < _stageNodes.Length; i++)
        {
            var node = _stageNodes[i];
            node.LoadRecord();
            if (StageResultData.HasResult && StageResultData.StageName == node.SceneName)
                index = i;
        }
        SelectStage(index);
        var selected = _stageNodes[index];
        if (!StageResultData.HasResult || StageResultData.StageName != selected.SceneName) return;

        _run = StageMapRecord.CurrentResult();
        var before = StageResultData.ConsumePreviousBest(selected.Best);
        if (!selected.BeginReveal(before))
        {
            // A weaker run only changes the book caption, never the map itself.
            if (BelowBest(selected))
            {
                ShowDetails(selected, _run, showRun: true);
                _runUntil = Time.unscaledTime + 1.1f;
            }
            return;
        }

        _stamping = selected;
        _time = -.8f;
        var nodeRect = (RectTransform)selected.transform;
        Vector2 point = nodeRect.anchoredPosition;
        Vector2 limit = _book.rect.size * .25f;
        _focus = new Vector2(Mathf.Clamp(point.x, -limit.x, limit.x),
            Mathf.Clamp(point.y + 88, -limit.y, limit.y));
        _fallHeight = 48 + (limit.y + _focus.y - point.y) / nodeRect.localScale.y;
        selected.Animate(_time, _time, _audio, _fallHeight);
        ShowDetails(selected, before, arriving: !before.Cleared);
    }

    private void AdvanceClear()
    {
        float previous = _time;
        float reveal = _stamping.RevealTime;
        _time += Mathf.Min(Time.unscaledDeltaTime, .05f);
        float zoom = Mathf.SmoothStep(0, 1, (_time + .66f) / .58f)
            * Mathf.SmoothStep(1, 0, (_time - reveal - .53f) / .61f);
        _book.localScale = Vector3.one * (1 + zoom);
        _book.anchoredPosition = -_focus * (zoom * (1 + zoom));
        _folio.anchoredPosition = _folioOrigin + Vector2.down * (257 * Mathf.SmoothStep(0, 1, zoom / .7f));
        _stamping.Animate(previous, _time, _audio, _fallHeight);
        bool lower = BelowBest(_stamping);
        if (previous < reveal && _time >= reveal)
            ShowDetails(_stamping, _run, showRun: lower);
        if (_time >= reveal + (lower ? 1.94f : 1.16f)) FinishClear();
    }

    private void FinishClear()
    {
        if (!_stamping) return;
        _book.localScale = Vector3.one;
        _book.anchoredPosition = Vector2.zero;
        _folio.anchoredPosition = _folioOrigin;
        _stamping.Restore();
        ShowDetails(_stamping, _stamping.Best);
        _stamping = null;
    }

    private void ShowDetails(StageNodeUI node, StageMapRecord record, bool arriving = false, bool showRun = false)
    {
        _heading.sprite = node.Title;
        _heading.gameObject.SetActive(node.Title);
        _stageNameText.gameObject.SetActive(!node.Title);
        if (!node.Title) _stageNameText.text = node.StageName;
        _number.text = node.Number;
        bool clear = !arriving && record.Cleared;
        _tick.SetActive(clear);
        _stageStatusText.text = arriving ? "STAGE CLEAR" : clear ? "CLEARED" : "NOT CLEARED";
        _stageStatusText.color = clear ? new Color32(69,101,66,255) : new Color32(130,98,65,255);
        _stageStatusText.rectTransform.anchoredPosition = new Vector2(clear ? -176 : -186, -22);
        _rank.sprite = clear ? node.Seal(record) : _emptySeal;
        _rank.rectTransform.sizeDelta = clear ? new Vector2(61,73) : new Vector2(64,64);
        _rankLabel.text = showRun || arriving ? "RUN" : "BEST";
        int count = clear ? Mathf.Min(record.Quills, _quills.Length) : 0;
        _quillCount.text = $"{count}/{_quills.Length} QUILLS";
        for (int i = 0; i < _quills.Length; i++)
        {
            bool earned = i < count;
            _quills[i].sprite = earned ? _quill : _missing;
            _quills[i].color = earned ? Color.white : new Color(1f, 1f, 1f, .33f);
        }
    }

    private void Update()
    {
        if (_stamping) AdvanceClear();
        if (_runUntil > 0 && Time.unscaledTime >= _runUntil)
        {
            _runUntil = 0;
            var node = _stageNodes[_selectedIndex];
            ShowDetails(node, node.Best);
        }
        var keys = Keyboard.current;
        if (keys == null) return;
        if (keys.aKey.wasPressedThisFrame) SelectStage(_selectedIndex - 1);
        else if (keys.dKey.wasPressedThisFrame) SelectStage(_selectedIndex + 1);
        if (keys.spaceKey.wasPressedThisFrame) StartStage();
    }

    public void SelectStage(int index)
    {
        if (_isLoading || index < 0 || index >= _stageNodes.Length) return;
        FinishClear();
        _runUntil = 0;
        _selectedIndex = index;
        for (int i = 0; i < _stageNodes.Length; i++) _stageNodes[i].SetSelected(i == index);
        ShowDetails(_stageNodes[index], _stageNodes[index].Best);
    }

    public void StartStage()
    {
        // 시작 버튼에 포커스가 있으면 UI Submit도 Enter를 전달한다.
        var keyboard = Keyboard.current;
        if (keyboard != null && !keyboard.spaceKey.wasPressedThisFrame &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            return;

        // 중복 실행 방지
        if (_isLoading)
            return;

        if (_selectedIndex < 0 ||
            _selectedIndex >= _stageNodes.Length)
            return;

        // 현재 선택한 노드의 씬 이름 가져오기
        string sceneName =
            _stageNodes[_selectedIndex].SceneName;

        // 개발 중인 Stage 1-1이 빌드 목록에 없으면 기존 프로토타입을 연다.
        if (sceneName == "Stage 1-1" &&
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            sceneName = "GameScene";
        }

        // 씬을 불러올수 있는지 확인
        if(string.IsNullOrWhiteSpace(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning($"불러올 수 없는 씬 : {sceneName}");
            return;
        }

        _isLoading = true;

        SceneManager.LoadScene(sceneName);
    }
}
