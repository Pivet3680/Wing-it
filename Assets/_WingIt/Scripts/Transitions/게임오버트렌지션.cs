using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WingIt.Transition;

[DisallowMultipleComponent]
public sealed class 게임오버트렌지션 : MonoBehaviour
{
    [Header("게임 오버 이미지")]
    [SerializeField] private Texture2D cryingCharacters;
    [SerializeField] private Font menuFont;
    [Header("전환 시간 (초)")]
    [SerializeField, Min(1f)] private float paperDuration = 2.6f;
    [SerializeField, Min(.1f)] private float fadeDuration = .4f;
    [SerializeField, Min(0f)] private float menuDelay = .1f;
    [SerializeField] private string titleScene = "TitleScene";

    private readonly List<PaperTearInputGate> gates = new();
    private readonly List<Behaviour> suspended = new();
    private readonly List<EventSystem> eventSystems = new();
    private Canvas canvas;
    private CanvasGroup content;
    private CanvasGroup menu;
    private EventSystem menuSystem;
    private Button retryButton;
    private Button titleButton;
    private bool running;
    private bool loading;
    private Texture2D paperGrain;
    private float previousTimeScale;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private PlayerRespawn checkpointPlayer;
    public bool IsRunning => running;
    public bool MenuReady => running && menu && menu.interactable;

    // 체력 스크립트가 사망을 확정한 순간 호출한다.
    public static void Play(PlayerHealth2D player)
    {
        var transition = FindAnyObjectByType<게임오버트렌지션>();
        if (!transition)
        {
            if (player.gameObject.scene.name == "GameScene" &&
                Application.CanStreamedLevelBeLoaded(player.gameObject.scene.path))
            {
                SceneManager.LoadScene(player.gameObject.scene.path);
                return;
            }

            Debug.LogError("Game Over: add 게임오버트렌지션 to the gameplay scene.", player);
            return;
        }
        transition.checkpointPlayer = player.GetComponent<PlayerRespawn>();
        transition.Begin();
    }

    [ContextMenu("게임 오버 미리 보기 (Play Mode)")]
    public void Begin()
    {
        if (!Application.isPlaying || running) return;
        if (!cryingCharacters || !menuFont)
        {
            Debug.LogError("Game Over: assign crying characters and menu font.", this);
            return;
        }
        running = true;
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        foreach (var gate in FindObjectsByType<PaperTearInputGate>())
        {
            gate.Hold();
            gates.Add(gate);
        }
        // 일시정지처럼 unscaled 입력을 사용하는 동작도 중지한다.
        foreach (var behaviour in FindObjectsByType<MonoBehaviour>())
        {
            if (behaviour is PlayerMovement2D || behaviour is PlayerAttack2D ||
                behaviour is PetTransform2D || behaviour is PetLauncher2D ||
                behaviour is PlayerRespawn || behaviour is PauseManager)
            {
                if (!behaviour.enabled) continue;
                suspended.Add(behaviour);
                behaviour.enabled = false;
            }
        }
        foreach (var system in FindObjectsByType<EventSystem>())
        {
            if (!system.enabled) continue;
            eventSystems.Add(system);
            system.enabled = false;
        }
        BuildUI();
        StartCoroutine(Reveal());
    }

    private void BuildUI()
    {
        var root = new GameObject("Game Over Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        var blocker = new GameObject("Input Blocker", typeof(RectTransform), typeof(Image));
        blocker.transform.SetParent(root.transform, false);
        Stretch((RectTransform)blocker.transform);
        blocker.GetComponent<Image>().color = Color.clear;

        content = Group("Game Over Content", root.transform);
        var art = Picture("Crying Luna and Inky", content.transform, cryingCharacters);
        art.rectTransform.anchoredPosition = new Vector2(0, 150);
        art.rectTransform.sizeDelta = new Vector2(1080, 570);
        // 그림 비율은 전용 박스 안에서 유지한다.
        float ratio = (float)cryingCharacters.width / cryingCharacters.height;
        art.rectTransform.sizeDelta = new Vector2(Mathf.Min(1080, 570 * ratio), Mathf.Min(570, 1080 / ratio));

        menu = Group("Game Over Menu", root.transform);
        retryButton = MenuButton("다시 도전하기", menu.transform, -215, new Color(1f, .86f, .52f), Retry);
        titleButton = MenuButton("타이틀로 돌아가기", menu.transform, -350, new Color(1f, .69f, .69f), ReturnToTitle);
        var retryNavigation = retryButton.navigation;
        retryNavigation.mode = Navigation.Mode.Explicit;
        retryNavigation.selectOnDown = titleButton;
        retryNavigation.selectOnUp = titleButton;
        retryButton.navigation = retryNavigation;
        var titleNavigation = titleButton.navigation;
        titleNavigation.mode = Navigation.Mode.Explicit;
        titleNavigation.selectOnDown = retryButton;
        titleNavigation.selectOnUp = retryButton;
        titleButton.navigation = titleNavigation;

        var input = new GameObject("Game Over EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        input.transform.SetParent(root.transform, false);
        menuSystem = input.GetComponent<EventSystem>();
        input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private sealed class PaperPiece
    {
        public RectTransform rect;
        public Vector2 start;
        public Vector2 landing;
        public float angle;
        public float spin;
        public float delay;
        public float fallTime;
        public float flutter;
    }

    private IEnumerator Reveal()
    {
        Canvas.ForceUpdateCanvases();
        Vector2 size = ((RectTransform)canvas.transform).rect.size;
        var random = new System.Random(721);
        paperGrain = new Texture2D(512, 512, TextureFormat.RGB24, false);
        paperGrain.name = "Gray Paper Grain";
        paperGrain.wrapMode = TextureWrapMode.Repeat;
        var pixels = new Color32[512 * 512];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte value = (byte)random.Next(238, 256);
            pixels[i] = new Color32(value, value, value, 255);
        }
        paperGrain.SetPixels32(pixels);
        paperGrain.Apply(false, true);

        // 아래쪽 줄부터 착지한다. 각 조각은 화면 위에서 태어나 그대로 더미에 남는다.
        int columns = Mathf.CeilToInt(size.x / 95f) + 2;
        int rows = Mathf.CeilToInt(size.y / 90f) + 2;
        float cellWidth = size.x / (columns - 2);
        float cellHeight = size.y / (rows - 2);
        float duration = Mathf.Max(1f, paperDuration);
        var pieces = new List<PaperPiece>(columns * rows);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                var host = new GameObject("Falling Gray Paper", typeof(RectTransform), typeof(게임오버종이조각), typeof(Shadow));
                host.transform.SetParent(canvas.transform, false);
                var graphic = host.GetComponent<게임오버종이조각>();
                graphic.texture = paperGrain;
                graphic.uvOffset = new Vector2((float)random.NextDouble(), (float)random.NextDouble());
                graphic.tipOffset = Mathf.Lerp(-.22f, .22f, (float)random.NextDouble());
                float shade = Mathf.Lerp(.43f, .88f, (float)random.NextDouble());
                graphic.color = new Color(shade, shade, shade, 1);
                graphic.raycastTarget = false;
                var shadow = host.GetComponent<Shadow>();
                shadow.effectDistance = new Vector2(4, -7);
                shadow.effectColor = new Color(.08f, .08f, .08f, .32f);
                var rect = (RectTransform)host.transform;
                rect.sizeDelta = new Vector2(
                    cellWidth * Mathf.Lerp(4f, 5.5f, (float)random.NextDouble()),
                    cellHeight * Mathf.Lerp(4f, 5.5f, (float)random.NextDouble()));
                Vector2 landing = new Vector2(
                    (column - .5f) * cellWidth - size.x * .5f + cellWidth * .25f * ((float)random.NextDouble() - .5f),
                    (row - .5f) * cellHeight - size.y * .5f);
                Vector2 start = new Vector2(landing.x + Mathf.Lerp(-55, 55, (float)random.NextDouble()),
                    size.y * .5f + rect.sizeDelta.magnitude * .55f + (float)random.NextDouble() * 100);
                var piece = new PaperPiece
                {
                    rect = rect,
                    start = start,
                    landing = landing,
                    angle = (float)random.NextDouble() * 360,
                    spin = Mathf.Lerp(-170, 170, (float)random.NextDouble()),
                    delay = duration * (.64f * row / (rows - 1) + .07f * (float)random.NextDouble()),
                    fallTime = duration * Mathf.Lerp(.23f, .26f, (float)random.NextDouble()),
                    flutter = (float)random.NextDouble() * Mathf.PI * 2
                };
                rect.anchoredPosition = start;
                rect.localRotation = Quaternion.Euler(0, 0, piece.angle + piece.spin);
                pieces.Add(piece);
            }
        }
        content.transform.SetAsLastSibling();
        menu.transform.SetAsLastSibling();
        double phaseStart = Time.realtimeSinceStartupAsDouble;
        float elapsed = 0;
        while (elapsed < duration)
        {
            foreach (var piece in pieces)
            {
                float fall = Mathf.Clamp01((elapsed - piece.delay) / piece.fallTime);
                Vector2 position = Vector2.Lerp(piece.start, piece.landing, fall * fall);
                position.x += Mathf.Sin(fall * Mathf.PI * 4 + piece.flutter) * Mathf.Sin(fall * Mathf.PI) * 24;
                float landingTime = Mathf.Max(0, elapsed - piece.delay - piece.fallTime);
                float settle = Mathf.Clamp01(landingTime / (duration * .03f));
                position.y += Mathf.Sin(settle * Mathf.PI) * 7;
                piece.rect.anchoredPosition = position;
                piece.rect.localRotation = Quaternion.Euler(0, 0, piece.angle + (1 - fall) * piece.spin);
            }
            yield return null;
            elapsed = (float)(Time.realtimeSinceStartupAsDouble - phaseStart);
        }
        foreach (var piece in pieces)
        {
            piece.rect.anchoredPosition = piece.landing;
            piece.rect.localRotation = Quaternion.Euler(0, 0, piece.angle);
        }
        // 실제로 쌓인 종이 더미 위에서 결과 화면을 페이드인한다.
        elapsed = 0;
        phaseStart = Time.realtimeSinceStartupAsDouble;
        while (elapsed < fadeDuration + menuDelay)
        {
            content.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            menu.alpha = Mathf.Clamp01((elapsed - menuDelay) / fadeDuration);
            yield return null;
            elapsed = (float)(Time.realtimeSinceStartupAsDouble - phaseStart);
        }
        content.alpha = menu.alpha = 1;
        menu.interactable = menu.blocksRaycasts = true;
        menuSystem.SetSelectedGameObject(retryButton.gameObject);
    }

    public void Retry() => LoadScene(gameObject.scene.path, retry: true);
    public void ReturnToTitle() => LoadScene(titleScene);

    private void LoadScene(string destination, bool retry = false)
    {
        if (!MenuReady || loading) return;
        if (!Application.CanStreamedLevelBeLoaded(destination))
        {
            Debug.LogError($"Game Over: scene is unavailable: {destination}", this);
            return;
        }
        loading = true;
        menu.interactable = false;
        StartCoroutine(Load(destination, retry));
    }

    private IEnumerator Load(string destination, bool retry)
    {
        var operation = SceneManager.LoadSceneAsync(destination);
        if (operation == null)
        {
            loading = false;
            menu.interactable = true;
            yield break;
        }
        if (retry && checkpointPlayer != null)
            checkpointPlayer.QueueCheckpointRetry();

        yield return operation;
    }

    private static CanvasGroup Group(string name, Transform parent)
    {
        var host = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
        host.transform.SetParent(parent, false);
        Stretch((RectTransform)host.transform);
        var group = host.GetComponent<CanvasGroup>();
        group.alpha = 0;
        group.interactable = group.blocksRaycasts = false;
        return group;
    }

    private static RawImage Picture(string name, Transform parent, Texture texture)
    {
        var host = new GameObject(name, typeof(RectTransform), typeof(RawImage));
        host.transform.SetParent(parent, false);
        var picture = host.GetComponent<RawImage>();
        picture.texture = texture;
        picture.raycastTarget = false;
        return picture;
    }

    private Button MenuButton(string label, Transform parent, float y, Color color, UnityEngine.Events.UnityAction action)
    {
        var host = new GameObject(label, typeof(RectTransform), typeof(게임오버메뉴종이), typeof(Button), typeof(Shadow), typeof(Outline));
        host.transform.SetParent(parent, false);
        var rect = (RectTransform)host.transform;
        rect.anchoredPosition = new Vector2(0, y);
        rect.sizeDelta = new Vector2(720, 110);
        host.GetComponent<게임오버메뉴종이>().color = color;
        host.GetComponent<Outline>().effectDistance = new Vector2(3, -3);
        host.GetComponent<Outline>().effectColor = new Color(.16f, .09f, .15f, 1);
        host.GetComponent<Shadow>().effectDistance = new Vector2(5, -7);
        var button = host.GetComponent<Button>();
        button.targetGraphic = host.GetComponent<게임오버메뉴종이>();
        button.onClick.AddListener(action);
        var colors = button.colors;
        colors.selectedColor = colors.highlightedColor = new Color(1.15f, 1.15f, 1.15f);
        button.colors = colors;
        var textHost = new GameObject("Label", typeof(RectTransform), typeof(Text));
        textHost.transform.SetParent(host.transform, false);
        Stretch((RectTransform)textHost.transform);
        var text = textHost.GetComponent<Text>();
        text.font = menuFont;
        text.text = label;
        text.fontSize = 42;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(.16f, .09f, .15f);
        text.raycastTarget = false;
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void OnDestroy()
    {
        if (paperGrain) Destroy(paperGrain);
        if (!running) return;
        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        foreach (var gate in gates) if (gate) gate.Release();
        foreach (var behaviour in suspended) if (behaviour) behaviour.enabled = true;
        foreach (var system in eventSystems) if (system) system.enabled = true;
    }
}

// 같은 종이 질감을 삼각형 메시에 사용해 낙하 조각을 만든다.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class 게임오버종이조각 : MaskableGraphic
{
    public Texture texture;
    public Vector2 uvOffset;
    public float tipOffset;
    public override Texture mainTexture => texture ? texture : Texture2D.whiteTexture;

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        Rect rect = rectTransform.rect;
        helper.AddVert(new Vector3(rect.xMin, rect.yMax), color, uvOffset);
        helper.AddVert(new Vector3(rect.xMax, rect.yMax), color, uvOffset + new Vector2(.3f, 0));
        helper.AddVert(new Vector3(rect.width * tipOffset, rect.yMin), color, uvOffset + new Vector2(.15f, .3f));
        helper.AddTriangle(0, 1, 2);
    }
}

[RequireComponent(typeof(CanvasRenderer))]
internal sealed class 게임오버메뉴종이 : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();
        Rect rect = rectTransform.rect;
        float bevel = 28;
        helper.AddVert(new Vector3(rect.xMin + bevel, rect.yMin), color, Vector2.zero);
        helper.AddVert(new Vector3(rect.xMin, 0), color, Vector2.zero);
        helper.AddVert(new Vector3(rect.xMin + bevel, rect.yMax), color, Vector2.zero);
        helper.AddVert(new Vector3(rect.xMax - bevel, rect.yMax), color, Vector2.zero);
        helper.AddVert(new Vector3(rect.xMax, 0), color, Vector2.zero);
        helper.AddVert(new Vector3(rect.xMax - bevel, rect.yMin), color, Vector2.zero);
        helper.AddTriangle(0, 1, 2);
        helper.AddTriangle(0, 2, 3);
        helper.AddTriangle(0, 3, 5);
        helper.AddTriangle(3, 4, 5);
    }
}
