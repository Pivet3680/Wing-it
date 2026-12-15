
using System.Collections;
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
    [SerializeField] private Sprite[] _hitFrames;
    [SerializeField] private Sprite[] _healFrames;

    [Header("Layout Settings")]
    [SerializeField, Min(1f)] private float _heartSize = 32f;
    [SerializeField, Min(0f)] private float _spacing = 4f;
    [SerializeField, Min(0f)] private float _horizontalPadding = 16f;
    [SerializeField, Min(1f)] private float _barHeight = 52f;
    [SerializeField, Min(1f)] private float _maxBarWidth = 464f;

    [Header("Damage Feedback")]
    [SerializeField, Range(0f, 1f)] private float _hitStrength = .72f;
    [SerializeField, Range(0f, 1f)] private float _lastHeartStrength = .70f;
    [SerializeField, Min(1f)] private float _pulsePeriod = 1.65f;
    [SerializeField] private AudioClip _heartbeatClip;
    [SerializeField, Range(0f, 1f)] private float _heartbeatVolume = .19f;

    private readonly List<Image> _hearts = new();
    private int _shown = -1;
    private Canvas _hud;
    private RawImage _vignette;
    private Texture2D _edgeMask;
    private float _hitTime = float.NegativeInfinity;
    private float _lastHeartTime;
    private AudioSource _heartbeat;
    private int _lastBeat = -1;

    private void OnEnable()
    {
        if (_playerHealth != null)
        {
            _playerHealth.OnHealthChanged += Refresh;
            if (_hearts.Count > 0)
                Refresh(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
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

        CreateVignette();
        Refresh(
            _playerHealth.CurrentHealth,
            _playerHealth.MaxHealth
        );
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        _hitTime = float.NegativeInfinity;
        if (_heartbeat) _heartbeat.Stop();
        if (_vignette) _vignette.enabled = false;
        if (_shown >= 0)
            UpdateHeartSprites(_shown);
        _shown = -1;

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

        // 치명타와 사망 처리가 같은 값을 연이어 통지해도 한 번만 재생한다.
        if (_shown == currentHealth && _hearts.Count == maxHealth)
            return;

        StopAllCoroutines();
        // Changing the number of slots or reopening the HUD is not a hit.
        _hitTime = currentHealth > 0 && currentHealth < _shown && maxHealth == _hearts.Count
            ? Time.time : float.NegativeInfinity;
        if (currentHealth != 1 || maxHealth == 1)
        {
            if (_heartbeat) _heartbeat.Stop();
        }
        else if (_shown != 1 || _hearts.Count == 1)
        {
            _lastHeartTime = Time.time;
            _lastBeat = -1;
        }
        if (_hearts.Count != maxHealth)
        {
            UpdateHeartCount(maxHealth);
            UpdateBarSize(maxHealth);
        }

        UpdateHeartSprites(currentHealth);
        int previous = _shown;
        _shown = currentHealth;
        if (previous < 0 || previous == currentHealth)
            return;

        int start = Mathf.Min(previous, currentHealth);
        int end = Mathf.Min(maxHealth, Mathf.Max(previous, currentHealth));
        Sprite[] frames = currentHealth > previous ? _healFrames : _hitFrames;
        if (start < end && frames != null && frames.Length > 0)
            StartCoroutine(PlayChange(start, end, frames));
    }

    private void LateUpdate()
    {
        const float flashDuration = .36f;
        float elapsed = Time.time - _hitTime;
        bool lastHeart = _shown == 1 && _hearts.Count > 1;
        if (!_vignette || (!lastHeart && elapsed >= flashDuration && !_vignette.enabled))
            return;

        bool playing = Time.timeScale > 0f && _hud.isActiveAndEnabled && _shown > 0;
        float fade = Mathf.Clamp01(1f - elapsed / flashDuration);
        float opacity = playing ? _hitStrength * fade * fade : 0f;
        if (lastHeart)
        {
            float phase = (Time.time - _lastHeartTime) / _pulsePeriod;
            // Each whole cycle is a visual peak. Never restart a beat midway through it.
            int cycle = Mathf.FloorToInt(phase);
            if (_heartbeat && playing && cycle != _lastBeat)
            {
                _lastBeat = cycle;
                _heartbeat.volume = _heartbeatVolume;
                _heartbeat.Play();
            }
            else if (_heartbeat && !playing && _heartbeat.isPlaying)
                _heartbeat.Stop();

            float beat = .5f + .5f * Mathf.Cos(phase * 2f * Mathf.PI);
            beat *= beat;
            // Keep the last heart and the corners in sync, including after pause.
            _hearts[0].rectTransform.localScale = Vector3.one * (playing ? 1f + .14f * beat : 1f);
            if (playing)
                opacity = Mathf.Max(opacity, _lastHeartStrength * Mathf.Lerp(.19f, 1f, beat));
        }

        _vignette.enabled = opacity > .001f;
        if (_vignette.enabled)
            _vignette.canvasRenderer.SetAlpha(opacity);
    }

    private void CreateVignette()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (!canvas)
        {
            Debug.LogWarning("HealthHeartsUI: 화면 효과를 표시할 Canvas가 없습니다.", this);
            return;
        }
        _hud = canvas.rootCanvas;
        var layer = new GameObject("Damage Vignette", typeof(RectTransform), typeof(RawImage));
        layer.layer = _hud.gameObject.layer;
        if (_heartbeatClip)
        {
            _heartbeat = layer.AddComponent<AudioSource>();
            _heartbeat.playOnAwake = false;
            _heartbeat.spatialBlend = 0f;
            _heartbeat.clip = _heartbeatClip;
        }
        _vignette = layer.GetComponent<RawImage>();
        _vignette.enabled = false;
        _vignette.raycastTarget = false;
        _vignette.color = new Color32(235, 9, 38, 255);
        RectTransform rect = _vignette.rectTransform;
        rect.SetParent(_hud.transform, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        // Build the paper wash once. Only the renderer opacity changes during play.
        const int width = 320, height = 180;
        _edgeMask = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = "Damage Edge", wrapMode = TextureWrapMode.Clamp
        };
        var pixels = new Color32[width * height];
        var grain = new System.Random(17);
        for (int y = 0; y < height; y++)
        {
            float v = 2f * y / (height - 1) - 1f;
            float vv = v * v;
            for (int x = 0; x < width; x++)
            {
                float u = 2f * x / (width - 1) - 1f;
                float uu = u * u;
                float edge = 1f - (1f - uu * uu) * (1f - vv * vv);
                float weight = .79f * edge + .21f * uu * vv;
                byte alpha = (byte)(weight * (239 + grain.Next(17)));
                pixels[y * width + x] = new Color32(255, 255, 255, alpha);
            }
        }
        _edgeMask.SetPixels32(pixels);
        _edgeMask.Apply(false, true);
        _vignette.texture = _edgeMask;
    }

    private void OnDestroy()
    {
        if (_edgeMask) Destroy(_edgeMask);
        if (_vignette) Destroy(_vignette.gameObject);
    }

    private IEnumerator PlayChange(int start, int end, Sprite[] frames)
    {
        // 프레임은 하트 주위의 종잇조각까지 포함하므로 배치 크기는 그대로 두고 두 배로 그린다.
        for (int i = start; i < end; i++)
            _hearts[i].rectTransform.localScale = Vector3.one * 2f;

        // 게임 오버로 시간이 멈춰도 빈칸 표시가 완료되어야 한다.
        for (float frame = 0; frame < frames.Length; frame += Time.unscaledDeltaTime * 32f)
        {
            for (int i = start; i < end; i++)
                _hearts[i].sprite = frames[(int)frame];
            yield return null;
        }
        UpdateHeartSprites(_shown);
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

            _hearts[i].rectTransform.localScale = Vector3.one;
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

        // 짧은 리본은 수집 칸 가운데에 두고, 긴 리본은 왼쪽 여백과 제목 영역을 지킨다.
        if (_healthBar.parent is RectTransform area)
            _healthBar.anchoredPosition = Vector2.right * Mathf.Max(0f, (area.rect.width - barWidth) * .5f);
        _healthBar.localScale = Vector3.one * Mathf.Min(1f, _maxBarWidth / barWidth);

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
