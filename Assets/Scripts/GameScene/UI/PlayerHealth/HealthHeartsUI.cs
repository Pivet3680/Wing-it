
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HealthHeartsUI : MonoBehaviour
{
    [Header("Health Reference")]
    [SerializeField] private PlayerHealth2D _playerHealth;

    [Header("UI References")]
    [SerializeField] private RectTransform _healthBar;
    [SerializeField] private RectTransform _heartContainer;
    [SerializeField] private Image _heartPrefab;

    [Header("Heart Sprites")]
    [SerializeField] private Sprite _fullHeart;
    [SerializeField] private Sprite _emptyHeart;

    [Header("Layout Settings")]
    [SerializeField, Min(1f)] private float _heartSize = 32f;
    [SerializeField, Min(0f)] private float _spacing = 4f;
    [SerializeField, Min(0f)] private float _horizontalPadding = 16f;
    [SerializeField, Min(1f)] private float _barHeight = 52f;

    private readonly List<Image> _hearts = new();

    private void OnEnable()
    {
        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged += Refresh;
        }
    }

    private void Start()
    {
        if (_playerHealth == null ||
            _healthBar == null ||
            _heartContainer == null ||
            _heartPrefab == null ||
            _fullHeart == null ||
            _emptyHeart == null)
        {
            Debug.LogError(
                "HealthHeartsUI: Inspector 참조가 누락되었습니다.",
                this
            );

            enabled = false;
            return;
        }

        // 최초 체력 UI 생성
        Refresh(
            _playerHealth.CurrentHealth,
            _playerHealth.MaxHealth
        );
    }

    private void OnDisable()
    {
        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged -= Refresh;
        }
    }

    // 체력이 변경되면 자동 호출
    private void Refresh(int currentHealth, int maxHealth)
    {
        maxHealth = Mathf.Max(1, maxHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        UpdateHeartCount(maxHealth);
        UpdateHeartSprites(currentHealth);
        UpdateBarSize(maxHealth);
    }

    // 최대 체력에 맞춰 하트 개수 변경
    private void UpdateHeartCount(int maxHealth)
    {
        while (_hearts.Count < maxHealth)
        {
            Image heart = Instantiate(
                _heartPrefab,
                _heartContainer
            );

            heart.gameObject.SetActive(true);
            heart.raycastTarget = false;

            heart.rectTransform.sizeDelta =
                new Vector2(_heartSize, _heartSize);

            _hearts.Add(heart);
        }

        while (_hearts.Count > maxHealth)
        {
            int lastIndex = _hearts.Count - 1;

            Image heart = _hearts[lastIndex];
            _hearts.RemoveAt(lastIndex);

            heart.gameObject.SetActive(false);
            Destroy(heart.gameObject);
        }
    }

    // 현재 체력에 따라 Full / Empty 변경
    private void UpdateHeartSprites(int currentHealth)
    {
        for (int i = 0; i < _hearts.Count; i++)
        {
            _hearts[i].sprite =
                i < currentHealth
                ? _fullHeart
                : _emptyHeart;

            _hearts[i].rectTransform.sizeDelta =
                new Vector2(_heartSize, _heartSize);
        }
    }

    // 최대 체력에 맞춰 배경과 컨테이너 크기 변경
    private void UpdateBarSize(int maxHealth)
    {
        float heartsWidth =
            maxHealth * _heartSize +
            (maxHealth - 1) * _spacing;

        float barWidth =
            heartsWidth + _horizontalPadding * 2f;

        // 배경 바 크기 변경
        _healthBar.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            barWidth
        );

        _healthBar.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            _barHeight
        );

        // 하트 컨테이너 크기 변경
        _heartContainer.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            heartsWidth
        );

        _heartContainer.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            _heartSize
        );

        // 배경 왼쪽 기준으로 위치 고정
        _heartContainer.anchorMin = new Vector2(0f, 0.5f);
        _heartContainer.anchorMax = new Vector2(0f, 0.5f);
        _heartContainer.pivot = new Vector2(0f, 0.5f);

        _heartContainer.anchoredPosition =
            new Vector2(_horizontalPadding, 0f);
    }
}
