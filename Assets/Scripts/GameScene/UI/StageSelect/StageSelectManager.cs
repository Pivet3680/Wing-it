using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class StageSelectManager : MonoBehaviour
{
    [Header("Stage Nodes")]
    [SerializeField] private StageNodeUI[] _stageNodes;

    [Header("Stage Information UI")]
    [SerializeField] private TMP_Text _stageNameText;

    private int _selectedIndex;
    private bool _isLoading;

    private void Start()
    {
        SelectStage(0);
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.aKey.wasPressedThisFrame)
        {
            SelectStage(_selectedIndex - 1);
        }
        else if (Keyboard.current.dKey.wasPressedThisFrame)
        {
            SelectStage(_selectedIndex + 1);
        }

        // Enter 키로 스테이지 입장
        if(Keyboard.current.enterKey.wasPressedThisFrame ||
            Keyboard.current.numpadEnterKey.wasPressedThisFrame)
        {
            StartStage();
        }
    }

    public void SelectStage(int index)
    {
        // 배열의 범위를 벗어나면, 선택하지 않음
        if(index < 0 || index >= _stageNodes.Length)
        {
            return;
        }

        // 현재 선택한 스테이지 번호 저장
        _selectedIndex = index;

        // 선택된 노드만 강조
        for(int i = 0; i < _stageNodes.Length; i++)
        {
            _stageNodes[i].SetSelected(i == _selectedIndex);
        }

        // 하단 스테이지 이름 변경
        _stageNameText.text =
            _stageNodes[_selectedIndex].StageName;
    }

    public void StartStage()
    {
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
