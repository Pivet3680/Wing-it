using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class CollectionUI : MonoBehaviour
{
    [SerializeField]
    private StageCollectionManager _collectionManager;

    [SerializeField] private Image[] _icons;
    [SerializeField] private Sprite _emptySlot;
    private Vector3[] _baseScales;

    [Header("Icon Colors")]
    [SerializeField]
    private Color _uncollectedColor =
        new Color(0.2f, 0.1f, 0.25f, 0.3f);

    [SerializeField]
    private Color _collectedColor = Color.white;

    private void OnEnable()
    {
        _collectionManager.OnCollected += OnCollected;
        if (_baseScales != null)
            Refresh();
    }

    private void Start()
    {
        _baseScales = new Vector3[_icons.Length];
        for (int i = 0; i < _icons.Length; i++)
            _baseScales[i] = _icons[i].rectTransform.localScale;
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _icons.Length; i++)
        {
            UpdateIcon(i);
        }
    }

    private void OnDisable()
    {
        _collectionManager.OnCollected -= OnCollected;
        StopAllCoroutines();
        if (_baseScales != null)
            for (int i = 0; i < _icons.Length; i++)
                if (_icons[i] != null)
                    _icons[i].rectTransform.localScale = _baseScales[i];
    }

    private void OnCollected(int id)
    {
        if (id < 0 || id >= _icons.Length)
            return;

        UpdateIcon(id);
        if (_baseScales != null)
            StartCoroutine(Pulse(_icons[id].rectTransform, _baseScales[id]));
    }

    private static IEnumerator Pulse(RectTransform icon, Vector3 scale)
    {
        const float duration = 0.36f;
        for (float t = 0; t < 1; t += Time.deltaTime / duration)
        {
            float bounce = Mathf.Sin(t * Mathf.PI * 2f) * (1 - t) * (1 - t);
            icon.localScale = scale * (1 + 0.48f * bounce);
            yield return null;
        }
        icon.localScale = scale;
    }

    private void UpdateIcon(int id)
    {
        bool collected =
            _collectionManager.IsCollected(id);

        _icons[id].overrideSprite = collected ? null : _emptySlot;
        _icons[id].color = collected
            ? _collectedColor
            : _uncollectedColor;
    }
}
