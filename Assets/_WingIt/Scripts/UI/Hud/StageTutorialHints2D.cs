using System;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StageTutorialHints2D : MonoBehaviour
{
    private const string StompBoostCard = "Stomp Boost";

    [Serializable]
    private struct Cue
    {
        public float startX;
        public float endX;
        public GameObject card;
    }

    [SerializeField] private Transform _player;
    [SerializeField] private StageClearController _stageClear;
    [SerializeField] private float _lowestVisibleY = -5.6f;
    [SerializeField] private Cue[] _cues = Array.Empty<Cue>();

    [Header("Prompt Placement")]
    [SerializeField, Range(1f, 1.6f)] private float _promptScale = 1.3f;

    private GameObject _visibleCard;

    private void OnEnable()
    {
        if (transform is RectTransform layout)
        {
            layout.anchorMin = layout.anchorMax = Vector2.one * 0.5f;
            layout.anchoredPosition = new Vector2(0f, 54f);
        }

        foreach (Cue cue in _cues)
        {
            if (cue.card == null)
                continue;

            cue.card.SetActive(false);
            PreparePrompt(cue.card);
            if (cue.card.transform is RectTransform card &&
                cue.card.GetComponentInChildren<TutorialInputGlyph2D>(true) != null)
            {
                card.anchorMin = card.anchorMax = Vector2.one * 0.5f;
                card.localScale = new Vector3(_promptScale, _promptScale, 1f);
                // The pivot is at the top; center the icon-and-label group, not the pivot.
                float lift = card.name == StompBoostCard || card.name == "Inky Launch" ||
                             card.name == "Fire" ? 148f : 0f;
                card.anchoredPosition = new Vector2(0f, 45f * _promptScale + lift);
            }
        }
    }

    private static void PreparePrompt(GameObject card)
    {
        if (card.GetComponentInChildren<TutorialInputGlyph2D>(true) != null)
            return;

        TutorialInputGlyph2D.Prompt prompt;
        string label;
        switch (card.name)
        {
            case "Block": prompt = TutorialInputGlyph2D.Prompt.Block; label = "블록 변신"; break;
            case "Recall": prompt = TutorialInputGlyph2D.Prompt.Block; label = "다시 소환"; break;
            case "Move": prompt = TutorialInputGlyph2D.Prompt.Move; label = "이동"; break;
            case StompBoostCard: prompt = TutorialInputGlyph2D.Prompt.Jump; label = "밟는 순간 점프"; break;
            case "Jump":
            case "Spikes and Stairs": prompt = TutorialInputGlyph2D.Prompt.Jump; label = "점프"; break;
            case "Air Dash": prompt = TutorialInputGlyph2D.Prompt.Dash; label = "대시"; break;
            case "Shoot": prompt = TutorialInputGlyph2D.Prompt.Fire; label = "발사"; break;
            case "Fire": prompt = TutorialInputGlyph2D.Prompt.Fire; label = "발사"; break;
            case "Inky Launch": prompt = TutorialInputGlyph2D.Prompt.Launch; label = "잉키 발사"; break;
            default: return;
        }

        // Reuse the scene's Korean font and layout anchor without saving unrelated scene edits.
        Text title = card.transform.Find("Control")?.GetComponent<Text>();
        if (title == null || title.font == null)
            return;

        foreach (Transform child in card.transform)
            if (child != title.transform)
                child.gameObject.SetActive(false);

        bool showStomp = card.name == "Shoot";
        float panelWidth = prompt switch
        {
            TutorialInputGlyph2D.Prompt.Jump when card.name == StompBoostCard => 218f,
            TutorialInputGlyph2D.Prompt.Block => 172f,
            TutorialInputGlyph2D.Prompt.Launch => 166f,
            TutorialInputGlyph2D.Prompt.Fire => showStomp ? 270f : 120f,
            TutorialInputGlyph2D.Prompt.Dash => 224f,
            TutorialInputGlyph2D.Prompt.Move => 150f,
            _ => 116f
        };
        TutorialInputGlyph2D panel = AddImage<TutorialInputGlyph2D>(
            card.transform, "Prompt Panel", new Vector2(0, -45), new Vector2(panelWidth, 126));
        panel.Configure(TutorialInputGlyph2D.Prompt.Panel);
        panel.transform.SetAsFirstSibling();

        TutorialInputGlyph2D icon = AddImage<TutorialInputGlyph2D>(
            card.transform, "Input Icons", new Vector2(showStomp ? -67 : 0, -31), new Vector2(200, 64));
        icon.Configure(prompt);

        float titleX = showStomp ? -67 : 0;
        StyleLabel(title, title.font, label, titleX, -78, 27);
        if (prompt is TutorialInputGlyph2D.Prompt.Block or TutorialInputGlyph2D.Prompt.Launch || card.name == StompBoostCard)
            title.rectTransform.sizeDelta = new Vector2(panelWidth - 7f, 38);
        title.transform.SetAsLastSibling();

        if (showStomp)
        {
            TutorialInputGlyph2D stomp = AddImage<TutorialInputGlyph2D>(
                card.transform, "Stomp Demo", new Vector2(67, -31), new Vector2(80, 82));
            stomp.Configure(TutorialInputGlyph2D.Prompt.Stomp);

            Text stompLabel = AddImage<Text>(card.transform, "Stomp Label", Vector2.zero, Vector2.zero);
            StyleLabel(stompLabel, title.font, "밟기", 67, -78, 27);
            Text either = AddImage<Text>(card.transform, "Either", Vector2.zero, Vector2.zero);
            StyleLabel(either, title.font, "또는", 0, -35, 20);
        }

        switch (prompt)
        {
            case TutorialInputGlyph2D.Prompt.Move:
                AddKeyLetter(card.transform, title.font, "A", -28, 24);
                AddKeyLetter(card.transform, title.font, "D", 28, 24);
                break;
            case TutorialInputGlyph2D.Prompt.Jump:
                AddKeyLetter(card.transform, title.font, "W", 0, 24);
                break;
            case TutorialInputGlyph2D.Prompt.Launch:
                AddKeyLetter(card.transform, title.font, "Space", 0, 21);
                break;
            case TutorialInputGlyph2D.Prompt.Dash:
                AddKeyLetter(card.transform, title.font, "W", -66, 24);
                AddKeyLetter(card.transform, title.font, "Space", 40, 21);
                break;
        }
    }

    private static void StyleLabel(Text title, Font font, string label, float x, float y, int size)
    {
        title.font = font;
        title.text = label;
        title.color = new Color32(61, 43, 68, 255);
        title.fontSize = size;
        title.fontStyle = FontStyle.Bold;
        title.alignment = TextAnchor.MiddleCenter;
        title.raycastTarget = false;
        Place(title.rectTransform, new Vector2(x, y), new Vector2(100, 38));
        if (title.TryGetComponent<Outline>(out var outline))
            outline.enabled = false;
    }

    private static void AddKeyLetter(Transform parent, Font font, string letter, float x, int size)
    {
        Text text = AddImage<Text>(parent, letter, new Vector2(x, -29), new Vector2(95, 38));
        text.font = font;
        text.fontStyle = FontStyle.Bold;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color32(61, 43, 68, 255);
        text.text = letter;
    }

    private static T AddImage<T>(Transform parent, string name, Vector2 position, Vector2 size)
        where T : Graphic
    {
        GameObject item = new(name, typeof(RectTransform), typeof(CanvasRenderer));
        item.layer = parent.gameObject.layer;
        item.transform.SetParent(parent, false);
        T graphic = item.AddComponent<T>();
        graphic.raycastTarget = false;
        Place(graphic.rectTransform, position, size);
        return graphic;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }


    private void LateUpdate()
    {
        GameObject nextCard = null;
        if (_player != null && Time.timeScale > 0f &&
            (_stageClear == null || !_stageClear.IsCleared))
        {
            Vector3 position = _player.position;
            if (position.y >= _lowestVisibleY)
            {
                foreach (Cue cue in _cues)
                {
                    if (position.x < cue.startX || position.x >= cue.endX)
                        continue;

                    nextCard = cue.card;
                    break;
                }
            }
        }

        SetCard(nextCard);
    }

    private void OnDisable() => SetCard(null);

    private void SetCard(GameObject card)
    {
        if (_visibleCard == card)
            return;

        if (_visibleCard != null)
            _visibleCard.SetActive(false);

        _visibleCard = card;
        if (_visibleCard != null)
            _visibleCard.SetActive(true);
    }
}
