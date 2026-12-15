using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class StageResultController : MonoBehaviour
{
    [Header("Postcard")]
    [SerializeField] private CanvasGroup _heading;
    [SerializeField] private TMP_Text _stageTitle;
    [SerializeField] private Image _silhouette;
    [SerializeField] private RectTransform _skyInk;
    [SerializeField] private CanvasGroup[] _rows;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private TMP_Text _healthText;
    [SerializeField] private TMP_Text _prompt;
    [SerializeField] private Image[] _collectionIcons;
    [SerializeField] private Sprite _collectedIcon;
    [SerializeField] private Sprite _emptySlot;

    [Header("Passed conditions - time, health, quills")]
    [SerializeField] private Image[] _checks;
    [SerializeField] private Image[] _checkRays;
    [SerializeField] private AudioClip _checkTap;

    [Header("Wax seals")]
    [SerializeField] private CanvasGroup _rank;
    [SerializeField] private Image _medal;
    [SerializeField] private Sprite _sealC, _sealB, _sealA, _sealS;
    [SerializeField] private Image[] _sparkles;
    [SerializeField] private Image _rankRays, _sweep;
    [SerializeField] private AudioSource _stampSound;
    [SerializeField] private AudioClip _rush, _crown;

    [Header("Scene")]
    [SerializeField] private string _stageSelectSceneName = "StageSelectScene";

    // The graphic and its sound share an impact time, even at low frame rates.
    private static readonly float[] CheckHits = { .405f, .68f, 1.085f };
    private static readonly float[] RankHits = { 1.42f, 1.71f, 2f, 2.81f };
    private readonly bool[] _passed = new bool[3];
    private int _finalTier;
    private Vector2 _rest;
    private float _elapsed, _duration;
    private bool _isLeaving;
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

        _passed[0] = valid && StageResultData.IsTimeClear;
        _passed[1] = valid && StageResultData.IsHealthClear;
        _passed[2] = valid && StageResultData.IsCollectionClear;
        _finalTier = valid ? StageResultData.AchievementCount : -1;
        _duration = valid ? RankHits[_finalTier] + (_finalTier == 3 ? .56f : .38f) : 1.46f;
        _rest = _medal.rectTransform.anchoredPosition;
        _rank.gameObject.SetActive(valid);
        Reveal(0, 0);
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
        if (!_revealed)
        {
            _elapsed += Mathf.Min(Time.unscaledDeltaTime, .06f);
            Reveal(previous, _elapsed);
            if (_elapsed >= _duration) _revealed = true;
            return;
        }

        _elapsed += Time.unscaledDeltaTime;
        _prompt.alpha = .66f + .34f * Mathf.Cos((_elapsed - _duration) * 3.7f);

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

    private void Reveal(float previous, float time)
    {
        float title = Ease(time / .3f);
        _heading.alpha = Ease(time / .16f);
        _heading.transform.localScale = Vector3.one * (.86f + title * .14f + .048f * Mathf.Sin(title * Mathf.PI));

        for (int i = 0; i < _rows.Length; i++)
        {
            float t = Ease((time - .14f - .265f * i) / .16f);
            _rows[i].alpha = t;
            float age = time - CheckHits[i];
            float kick = _passed[i] && age > 0 ? Mathf.Sin(age * 44) * Mathf.Exp(-19 * age) : 0;
            float size = .95f + .05f * t;
            _rows[i].transform.localScale = new Vector3(size + .014f * kick, size - .08f * kick, 1);
            if (!_passed[i]) continue;

            var check = _checks[i];
            float fall = Mathf.Clamp01(1 + age / .125f);
            check.enabled = fall > 0;
            check.color = new Color(1, 1, 1, Ease(fall * 1.7f));
            check.rectTransform.localScale = Vector3.one * StampSize(age, fall, 1.65f);
            check.rectTransform.localRotation = Quaternion.Euler(0, 0, (i == 1 ? 4 : -5) + 14 * (1 - fall));
            Burst(_checkRays[i], age, .22f, 1);
            if (previous < CheckHits[i] && age >= 0)
                Play(_checkTap, .73f, i == 0 ? 1 : i == 1 ? 1.122f : 1.26f);
        }

        for (int i = 0; i < _collectionIcons.Length; i++)
        {
            var icon = _collectionIcons[i];
            float t = Ease((time - .7f - i * .074f) / .15f);
            bool full = icon.sprite == _collectedIcon;
            icon.color = new Color(1, 1, 1, t * (full ? 1 : .54f));
            icon.rectTransform.localScale = Vector3.one * (t + (full ? .21f : .08f) * Mathf.Sin(Mathf.PI * t));
        }

        if (_finalTier >= 0) RevealRank(previous, time);
    }

    private void RevealRank(float previous, float time)
    {
        _rank.alpha = Ease((time - RankHits[0] + .22f) / .15f);
        int tier = 0;
        for (int i = 0; i <= _finalTier; i++)
        {
            // Keep the last impression visible until the next seal enters the frame.
            if (time >= RankHits[i] - (i == 3 ? .19f : .115f)) tier = i;
            if (previous < RankHits[i] && time >= RankHits[i])
            {
                if (i == 3) Play(_crown, 1.13f);
                else Play(_stampSound.clip, 1 + .1f * i, .86f + .07f * i);
            }
        }

        bool gold = tier == 3;
        float age = time - RankHits[tier];
        float fall = Mathf.Clamp01(1 + age / (gold ? .19f : .115f));
        float scale = StampSize(age, fall, gold ? 1.45f : 1.25f);
        if (_finalTier == 3)
        {
            float start = RankHits[3] - .65f;
            if (previous < start && time >= start) Play(_rush, 1);
            float charge = Mathf.Clamp01((time - start) / .65f);
            if (tier == 2) scale *= 1 - .15f * Ease(charge * 1.5f);
            _sweep.enabled = time >= start && time < RankHits[3];
            if (_sweep.enabled)
            {
                _sweep.rectTransform.localRotation = Quaternion.Euler(0, 0, -430 * charge * charge);
                _sweep.rectTransform.localScale = Vector3.one * Mathf.Lerp(.89f, .64f, charge * charge);
                _sweep.color = new Color(1, 1, 1, Ease(charge * 4) * (1 - Ease((charge - .66f) / .16f)));
            }
        }

        _medal.sprite = tier switch { 3 => _sealS, 2 => _sealA, 1 => _sealB, _ => _sealC };
        _medal.color = new Color(1, 1, 1, Ease(fall * 3));
        var rect = _medal.rectTransform;
        // Keep the wax over the rank area as the ribbon scales outwards.
        float lift = (1 - fall * fall) * (gold ? -23 : 2);
        rect.anchoredPosition = _rest + Vector2.up * lift;
        rect.localRotation = Quaternion.Euler(0, 0, (tier % 2 == 0 ? 8 : -8) * (1 - fall));
        rect.localScale = Vector3.one * scale;
        Burst(_rankRays, age, gold ? .42f : .17f, gold ? 1f : .83f);
        for (int i = 0; i < _sparkles.Length; i++)
        {
            float t = Mathf.Clamp01((age - .03f - i * .042f) / .36f);
            float light = gold && t < 1 ? Mathf.Sin(Mathf.PI * t) : 0;
            _sparkles[i].enabled = light > 0;
            _sparkles[i].rectTransform.localScale = Vector3.one * light;
        }
    }

    private static float StampSize(float age, float fall, float startSize)
    {
        if (age < 0) return Mathf.Lerp(startSize, .85f, fall * fall);
        return 1 - .15f * Mathf.Exp(-18 * age) * Mathf.Cos(41 * age);
    }

    private static void Burst(Image rays, float age, float duration, float size)
    {
        float t = age / duration;
        rays.enabled = t >= 0 && t < 1;
        if (!rays.enabled) return;
        rays.rectTransform.localScale = Vector3.one * (size * (.65f + .35f * (1 - (1 - t) * (1 - t))));
        rays.color = new Color(1, 1, 1, 1 - Ease((t - .24f) / .76f));
    }

    private void Play(AudioClip clip, float gain, float pitch = 1)
    {
        _stampSound.pitch = pitch;
        _stampSound.PlayOneShot(clip, gain);
    }

    private void ReturnToStageSelect()
    {
        if (!Application.CanStreamedLevelBeLoaded(_stageSelectSceneName))
        {
            Debug.LogWarning($"불러올 수 없는 씬 : {_stageSelectSceneName}");
            return;
        }
        _isLeaving = true;
        // The map consumes HasResult once, after it has selected the cleared node.
        StageResultData.ResultSilhouette = null;
        SceneManager.LoadScene(_stageSelectSceneName);
    }
}
