using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StageNodeUI : MonoBehaviour
{
    [Header("Stage")]
    [SerializeField] private string _stageName;
    [SerializeField] private string _sceneName;
    [SerializeField] private Sprite _title;
    [SerializeField] private GameObject _normal, _emphasis, _socket;
    [SerializeField] private TMP_Text _number;

    [Header("Ink and quills")]
    [SerializeField] private RectTransform _ink;
    [SerializeField] private RawImage _bottle;
    [SerializeField] private Image _shadow, _tap;
    [SerializeField] private MapQuillUI[] _pens;
    [SerializeField] private Image _medal;
    [SerializeField] private Sprite[] _seals; // C, B, A, S
    [SerializeField] private RectTransform[] _sparks;

    [Header("Sound")]
    [SerializeField] private AudioClip _landing, _sweep, _twirl, _press;
    [SerializeField] private AudioClip[] _notes;

    public string StageName => _stageName;
    public string SceneName => _sceneName;
    public Sprite Title => _title;
    public string Number => _number.text;
    public StageMapRecord Best { get; private set; }
    public int SlotCount => _pens.Length;
    public Sprite Seal(StageMapRecord record) => record.Cleared ? _seals[record.Achievements] : null;

    private const float Landing = .74f;
    private static readonly float[] Hits = { 1.67f, 2.11f, 2.72f };
    private int Count(StageMapRecord record) => Mathf.Min(record.Quills, SlotCount);
    private StageMapRecord _before;
    private int ExistingPens => _before.Cleared ? Count(_before) : 0;
    private bool StampRank => Best.Achievements > _before.Achievements;
    public float RevealTime { get; private set; }

    // On a replay start with the first NEW pen, without waiting for old slots.
    private float HitTime(int index) => _before.Cleared
        ? .82f + (Hits[index] - Hits[ExistingPens])
        : Hits[index];

    public bool BeginReveal(StageMapRecord before)
    {
        _before = before;
        int count = Count(Best);
        if (count > ExistingPens)
            RevealTime = HitTime(count - 1) + (StampRank ? .54f : 0f);
        else if (StampRank)
            RevealTime = before.Cleared ? .36f : 1.43f;
        else
            return false;
        return true;
    }

    public void LoadRecord()
    {
        Best = StageMapRecord.Load(_sceneName);
        Restore();
    }

    public void Restore()
    {
        _before = Best;
        RevealTime = 0;
        Display(6, 0);
    }

    public void SetSelected(bool selected)
    {
        _normal.SetActive(!selected);
        _emphasis.SetActive(selected);
        _number.color = selected ? new Color32(255,242,209,255) : new Color32(88,53,55,255);
    }

    internal static float Spring(float t, float frequency, float damping)
    {
        return t <= 0 ? 0 : Mathf.Sin(frequency * t) * Mathf.Exp(-damping * t);
    }

    public void Animate(float previous, float time, AudioSource audio, float fallHeight)
    {
        Display(time, fallHeight);
        if (!_before.Cleared && previous < Landing && time >= Landing)
            audio.PlayOneShot(_landing, .49f);
        for (int i = ExistingPens; i < Count(Best); i++)
        {
            float hit = HitTime(i);
            float whoosh = hit - (i == 2 ? .355f : .16f);
            if (previous < whoosh && time >= whoosh) audio.PlayOneShot(i == 2 ? _twirl : _sweep, .6f);
            if (previous < hit && time >= hit) audio.PlayOneShot(_notes[i], .45f);
        }
        if (StampRank && previous < RevealTime && time >= RevealTime)
            audio.PlayOneShot(_press, .48f);
    }

    private void Display(float time, float fallHeight)
    {
        // Hold a previously placed bottle on its settled frame, even during zoom-in.
        float a = _before.Cleared ? 6f : time - Landing;
        bool visible = Best.Cleared && (_before.Cleared || time >= .12f);
        _ink.gameObject.SetActive(visible);
        _shadow.gameObject.SetActive(visible);
        _socket.SetActive(!Best.Cleared || a < 0);
        float q = time - RevealTime;
        bool oldSeal = _before.Cleared && (!StampRank || q < -.13f);
        bool stamped = oldSeal || (StampRank && q >= -.13f);
        _medal.gameObject.SetActive(stamped);
        float flex = 0;
        if (visible)
        {
            float descent = Mathf.Clamp01(1 + a / .715f);
            float altitude = fallHeight * (1 - descent * descent);
            float rock = 0, lastHit = 1;
            if (!_before.Cleared)
                flex = 10.5f * Spring(a, 27, 12) + 3.8f * Spring(a - .26f, 33, 18);
            int count = Count(Best);
            int existing = ExistingPens;
            float spread = existing > 0 && existing < count
                ? Mathf.SmoothStep(0, 1, (time - HitTime(existing) + .36f) / .32f) : 1f;
            for (int i = 0; i < _pens.Length; i++)
            {
                bool newPen = i >= existing && i < count;
                float age = newPen ? time - HitTime(i) : 6f;
                float recoil = 0;
                for (int j = Mathf.Max(existing, i + 1); j < count; j++)
                    recoil += (j == 2 && i == 1 ? 14 : -12) * Spring(time - HitTime(j), 30, 8);
                _pens[i].Pose(i, count, age, recoil, existing, spread);
                if (!newPen || age < 0) continue;
                lastHit = age;
                if (_before.Cleared) continue;
                rock += (i == 0 ? -1 : 1) * Spring(age, 29, 13);
                flex += (i == 2 ? 3.9f : 2.55f) * Spring(age, 32, 16);
            }

            // 8 x 8, 30 fps. Frame 18 is the instant the glass touches the paper.
            int frame = Mathf.Clamp(Mathf.RoundToInt(18 + 30 * a), 0, 63);
            _bottle.uvRect = new Rect((frame % 8) / 8f, (7 - frame / 8) / 8f, .125f, .125f);
            _ink.anchoredPosition = new Vector2(28 * (1 - descent), altitude - flex);
            _ink.localRotation = Quaternion.Euler(0, 0, -3.25f * rock);
            _shadow.rectTransform.anchoredPosition = new Vector2(altitude * .38f, 0);
            _shadow.rectTransform.localScale = Vector3.one * (1 + Mathf.Clamp01(altitude / 140));
            _shadow.color = new Color(1, 1, 1, Mathf.Exp(-altitude / 108));
            float flash = Mathf.Clamp01(lastHit / .34f);
            _tap.gameObject.SetActive(flash < 1);
            _tap.rectTransform.localScale = Vector3.one * (.57f + flash);
            _tap.color = new Color(1, 1, 1, Mathf.SmoothStep(1, 0, flash));
        }

        var offset = new Vector2(0, -16 - flex * .5f);
        ((RectTransform)_normal.transform).anchoredPosition = offset;
        ((RectTransform)_emphasis.transform).anchoredPosition = offset;
        float slide = _before.Cleared ? 1f : Best.Cleared ? Mathf.SmoothStep(0, 1, (q + .14f) / .18f) : 0;
        _number.rectTransform.anchoredPosition = new Vector2(-10 * slide, -39 - flex * .5f);
        if (oldSeal)
        {
            float shrink = StampRank ? Mathf.SmoothStep(0, 1, (q + .27f) / .14f) : 0;
            _medal.sprite = Seal(_before);
            _medal.color = Color.white;
            _medal.rectTransform.anchoredPosition = new Vector2(37, -41);
            _medal.rectTransform.localScale = Vector3.one * (1 - .27f * shrink);
        }
        else if (stamped)
        {
            float v = Mathf.Clamp01((q + .13f) / .13f);
            float scale = q < 0 ? 1.8f - .92f * v * v : 1 - .12f * Mathf.Cos(36 * q) * Mathf.Exp(-16 * q);
            _medal.sprite = Seal(Best);
            _medal.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, v * 2));
            _medal.rectTransform.anchoredPosition = new Vector2(37, -41 + 14 * (1 - v));
            _medal.rectTransform.localScale = Vector3.one * scale;
        }
        for (int i = 0; i < _sparks.Length; i++)
        {
            float p = (q - i * .014f) / .35f;
            bool show = StampRank && stamped && p > 0 && p < 1;
            _sparks[i].gameObject.SetActive(show);
            if (show) _sparks[i].localScale = Vector3.one * Mathf.Sin(p * Mathf.PI);
        }
    }
}
