using UnityEngine;
using UnityEngine.UI;

public class CollectionUI : MonoBehaviour
{
    [SerializeField]
    private StageCollectionManager _collectionManager;

    [SerializeField] private Image[] _icons;

    [Header("Icon Colors")]
    [SerializeField]
    private Color _uncollectedColor =
        new Color(0.2f, 0.1f, 0.25f, 0.3f);

    [SerializeField]
    private Color _collectedColor = Color.white;

    private void OnEnable()
    {
        _collectionManager.OnCollected += UpdateIcon;
    }

    private void Start()
    {
        for (int i = 0; i < _icons.Length; i++)
        {
            UpdateIcon(i);
        }
    }

    private void OnDisable()
    {
        _collectionManager.OnCollected -= UpdateIcon;
    }

    private void UpdateIcon(int id)
    {
        if (id < 0 || id >= _icons.Length)
            return;

        bool collected =
            _collectionManager.IsCollected(id);

        _icons[id].color = collected
            ? _collectedColor
            : _uncollectedColor;
    }
}
