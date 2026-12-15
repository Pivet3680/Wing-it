using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class StageResultController : MonoBehaviour
{
    [Header("Postcard")]
    [SerializeField] private CanvasGroup _heading;
    [SerializeField] private TMP_Text _stageTitle;
    [SerializeField] private UnityEngine.UI.Image _silhouette;
    [SerializeField] private RectTransform _skyInk;
    [SerializeField] private CanvasGroup[] _rows;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _healthText;
    [SerializeField] private TMP_Text _prompt;
    [SerializeField] private UnityEngine.UI.Image[] _collectionIcons;
    [SerializeField] private Sprite _collectedIcon;
    [SerializeField] private Sprite _emptySlot;

    [Header("Wax seals")]
    [SerializeField] private CanvasGroup _rank;
    [SerializeField] private UnityEngine.UI.Image _medal;
    [SerializeField] private Sprite _sealC, _sealB, _sealA, _sealS;
    [SerializeField] private UnityEngine.UI.Image[] _sparkles;
    [SerializeField] private AudioSource _stampSound;

    [Header("Scene")]
    [SerializeField] private string _stageSelectSceneName = "StageSelectScene";

    private const float Impact = 1.03f;
    private const float Duration = 1.46f;
    private float _elapsed;
    private bool _isLeaving;
    private bool _perfect;
    private bool _revealed;
    private bool _keyboardReady;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
    }

    private void Start()
    {
        // Direct scene previews use blanks and never create a gameplay result.
        bool valid = StageResultData.HasResult;
        if (valid && StageResultData.ResultSilhouette)
        {
            _silhouette.sprite = StageResultData.ResultSilhouette;
            if (StageResultData.InsetIllustration)
            {
                // Keep the lower left corner fixed and leave the entire scorecard clear.
                var art = _silhouette.rectTransform;
                var size = art.sizeDelta * .8f;
                art.anchoredPosition -= (art.sizeDelta - size) * .5f;
                art.sizeDelta = size;
                _silhouette.preserveAspect = true;
                _skyInk.anchoredPosition = new Vector2(-397, 175);
                _skyInk.localScale = Vector3.one * .64f;
            }
        }
        if (_stageTitle)
        {
            _stageTitle.text = valid ? StageResultData.StageTitle : string.Empty;
            _stageTitle.gameObject.SetActive(!string.IsNullOrEmpty(_stageTitle.text));
        }
        int seconds = Mathf.FloorToInt(StageResultData.ClearTime);
        _timeText.text = valid ? $"{seconds / 60:00}:{seconds % 60:00}" : "--:--";
        _healthText.text = valid ? $"{StageResultData.CurrentHp}/{StageResultData.MaxHp}" : "-/-";
        var collected = StageResultData.CollectedItems;
        for (int i = 0; i < _collectionIcons.Length; i++)
        {
            bool full = valid && collected != null && i < collected.Length && collected[i];
            _collectionIcons[i].sprite = full ? _collectedIcon : _emptySlot;
        }

        _medal.sprite = StageResultData.Rank switch
        {
            "S" => _sealS, "A" => _sealA, "B" => _sealB, _ => _sealC
        };
        _perfect = valid && StageResultData.Rank == "S";
        _rank.gameObject.SetActive(valid);
        Reveal(0);
        _prompt.alpha = 0;
    }

    private void OnApplicationFocus(bool focused)
    {
        _keyboardReady = false;
    }

    private void Update()
    {
        if (_isLeaving || StoryPageTurn.IsTurning) return;

        float previous = _elapsed;
        _elapsed += Time.unscaledDeltaTime;
        if (!_revealed)
        {
            if (previous < Impact && _elapsed >= Impact && StageResultData.HasResult && _stampSound)
                _stampSound.Play();
            Reveal(_elapsed);
            if (_elapsed >= Duration) _revealed = true;
            return;
        }

        _prompt.alpha = .66f + .34f * Mathf.Cos((_elapsed - Duration) * 3.7f);

        // Observe a neutral frame after the reveal before accepting a new press.
        var keyboard = Keyboard.current;
        if (!_keyboardReady || keyboard == null)
        {
            _keyboardReady = keyboard != null && !keyboard.anyKey.isPressed;
            return;
        }
        if (keyboard.anyKey.wasPressedThisFrame)
            ReturnToStageSelect();
    }

    private static float Ease(float x) => Mathf.SmoothStep(0, 1, x);

    private void Reveal(float time)
    {
        float title = Ease(time / .3f);
        _heading.alpha = Ease(time / .16f);
        _heading.transform.localScale = Vector3.one * (.86f + title * .14f + .048f * Mathf.Sin(title * Mathf.PI));

        for (int i = 0; i < _rows.Length; i++)
        {
            float t = Ease((time - .21f - .135f * i) / .18f);
            _rows[i].alpha = t;
            _rows[i].transform.localScale = Vector3.one * (.95f + .05f * t);
        }

        for (int i = 0; i < _collectionIcons.Length; i++)
        {
            var icon = _collectionIcons[i];
            float t = Ease((time - .53f - i * .085f) / .155f);
            bool full = icon.sprite == _collectedIcon;
            icon.color = new Color(1, 1, 1, t * (full ? 1 : .54f));
            icon.rectTransform.localScale = Vector3.one * (t + (full ? .21f : .08f) * Mathf.Sin(Mathf.PI * t));
        }

        float fall = Mathf.Clamp01((time - Impact + .175f) / .175f);
        float settle = Ease((time - Impact) / .13f);
        _rank.alpha = Ease(fall * 1.6f);
        _medal.rectTransform.localRotation = Quaternion.Euler(0, 0, 10 * (1 - fall));
        _medal.rectTransform.localScale = Vector3.one * (1.4f - .46f * fall * fall + .06f * settle);
        for (int i = 0; i < _sparkles.Length; i++)
        {
            float t = Mathf.Clamp01((time - Impact - i * .038f) / .28f);
            float light = _perfect && t < 1 ? Mathf.Sin(Mathf.PI * t) : 0;
            _sparkles[i].enabled = light > 0;
            _sparkles[i].rectTransform.localScale = Vector3.one * light;
        }
    }

    private void ReturnToStageSelect()
    {
        if (!Application.CanStreamedLevelBeLoaded(_stageSelectSceneName))
        {
            Debug.LogWarning($"불러올 수 없는 씬 : {_stageSelectSceneName}");
            return;
        }
        _isLeaving = true;
        StageResultData.HasResult = false;
        StageResultData.ResultSilhouette = null;
        SceneManager.LoadScene(_stageSelectSceneName);
    }
}
