using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>One reusable page. All coordinates below are in the page's local space.</summary>
[DisallowMultipleComponent]
public sealed class StorybookPortal : MonoBehaviour
{
    [Header("Story")]
    [SerializeField] private Sprite _illustration;
    [SerializeField] private Vector2 _finalGlint = new(.055f, .45f);
    [SerializeField, Min(.1f)] private float _pictureSize = 2.92f;
    [SerializeField, Range(.7f, 1.6f)] private float _drawingTime = 1.04f;
    [SerializeField, Range(.2f, 1f)] private float _holdTime = .48f;
    [SerializeField] private AudioClip _score;
    [SerializeField] private Shader _pageTurn;

    [Header("Paper layers")]
    [SerializeField] private Transform _leaf;
    [SerializeField] private Transform _curl;
    [SerializeField] private SpriteRenderer _paint;
    [SerializeField] private SpriteRenderer _wash;
    [SerializeField] private SpriteRenderer _shade;
    [SerializeField] private SpriteRenderer _glint;
    [SerializeField] private SpriteRenderer _quill;
    [SerializeField] private SpriteRenderer[] _sparks;
    [SerializeField] private Sprite[] _leap;

    private static readonly int Progress = Shader.PropertyToID("_Progress");
    private MaterialPropertyBlock _ink;
    private bool _playing;

    public bool Ready => _illustration && _leaf && _curl && _paint && _paint.sharedMaterial &&
                         _quill && _wash && _pageTurn && _pageTurn.isSupported;

    private void Awake()
    {
        if (!Ready) return;
        _ink = new MaterialPropertyBlock();
        _paint.sprite = _illustration;
        Vector2 size = _illustration.bounds.size;
        _paint.transform.localScale = Vector3.one * (_pictureSize / Mathf.Max(size.x, size.y));
        _paint.enabled = _quill.enabled = false;
        SetAlpha(_wash, 0);
    }

    private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);

    private static void SetAlpha(SpriteRenderer renderer, float alpha)
    {
        var c = renderer.color;
        c.a = Mathf.Clamp01(alpha);
        renderer.color = c;
    }

    private void Update()
    {
        if (_playing || !Ready) return;
        float t = Time.time;
        _curl.localRotation = Quaternion.Euler(0, 0, .68f * Mathf.Sin(2.2f * t));
        for (int i = 0; i < _sparks.Length; i++)
        {
            float phase = Mathf.Repeat(t * .42f + i * .36f, 1);
            SetAlpha(_sparks[i], .88f * Mathf.Max(0, 1 - 4 * Mathf.Abs(phase - .5f)));
        }
    }

    public IEnumerator Finish(PlayerHealth2D player, PetTransform2D pet, string destination)
    {
        if (_playing) yield break;
        _playing = true;
        var cam = Camera.main;
        if (cam.TryGetComponent(out CinemachineBrain brain)) brain.enabled = false;
        Vector3 from = cam.transform.position;
        Vector3 to = _leaf.position;
        to.z = from.z;
        float wide = cam.orthographicSize;
        float close = Mathf.Max(2.77f, 2.34f / cam.aspect) * Mathf.Abs(transform.lossyScale.y);

        var luna = player.GetComponent<SpriteRenderer>();
        var rb = player.GetComponent<Rigidbody2D>();
        rb.simulated = false;
        player.GetComponent<Collider2D>().enabled = false;
        player.GetComponent<Animator>().enabled = false;
        var inky = pet.PrepareForPage();
        Vector3 startLuna = luna.transform.position;
        Vector3 startPet = inky.transform.position;
        Vector3 focus = _paint.transform.position;
        // A launched block may be far outside the camera. Bring it in from the nearest margin.
        Vector3 viewport = cam.WorldToViewportPoint(startPet);
        viewport.x = Mathf.Clamp(viewport.x, -.03f, 1.03f);
        viewport.y = Mathf.Clamp(viewport.y, .12f, .92f);
        startPet = cam.ViewportToWorldPoint(viewport);
        Vector3 lunaScale = luna.transform.localScale;
        Vector3 petScale = inky.transform.localScale;
        luna.sortingOrder = 42;
        inky.sortingOrder = 43;
        luna.color = inky.color = Color.white;
        luna.enabled = inky.enabled = true;
        luna.flipX = startLuna.x > focus.x;
        inky.flipX = startPet.x > focus.x;
        var turn = StoryPageTurn.Prepare(_score);
        if (TryGetComponent(out UnityEngine.Rendering.SortingGroup group)) group.sortingOrder = 28;

        const float beginInk = .66f;
        float finishInk = beginInk + _drawingTime;
        float duration = finishInk + _holdTime;
        float elapsed = 0;
        while (elapsed < duration)
        {
            float zoom = Ease(elapsed / .86f);
            cam.orthographicSize = Mathf.Lerp(wide, close, zoom);
            cam.transform.position = Vector3.Lerp(from, to, zoom);
            if (_shade)
            {
                _shade.enabled = true;
                _shade.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, transform.position.z);
                float height = 2.02f * cam.orthographicSize / _shade.sprite.bounds.size.y;
                _shade.transform.localScale = new Vector3(height * cam.aspect, height, 1) / Mathf.Abs(transform.lossyScale.y);
                SetAlpha(_shade, .38f * zoom);
            }

            float open = Mathf.Clamp01(elapsed / .74f);
            float spring = Mathf.Sin(open * Mathf.PI) * (1 - open);
            _leaf.localRotation = Quaternion.Euler(0, 0, -3.4f * spring);
            _leaf.localScale = Vector3.one * (1 + .073f * spring);
            _curl.localRotation = Quaternion.Euler(0, 0, 5.4f * spring);
            SetAlpha(_wash, .68f * Mathf.Sin(open * Mathf.PI));

            float hop = Mathf.Clamp01((elapsed - .035f) / .535f);
            float fly = Mathf.Clamp01((elapsed - .055f) / .635f);
            if (hop < 1 && _leap.Length > 0)
                luna.sprite = _leap[Mathf.FloorToInt(_leap.Length * hop)];
            DrawActor(luna, startLuna, focus + Vector3.left * .41f, lunaScale, hop, .6f, -8);
            DrawActor(inky, startPet, focus + new Vector3(.6f, .26f), petScale, fly, 1.02f, 13);

            float draw = Mathf.Clamp01((elapsed - beginInk) / _drawingTime);
            DrawPicture(draw, elapsed, finishInk);
            for (int i = 0; i < _sparks.Length; i++)
            {
                float phase = Mathf.Max(1 - Mathf.Abs(elapsed - .34f - i * .09f) * 4.2f,
                                        1 - Mathf.Abs(elapsed - finishInk - i * .072f) * 4.7f);
                SetAlpha(_sparks[i], phase);
            }
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        // Capture the completed illustration before the old scene goes away.
        yield return new WaitForEndOfFrame();
        turn.OpenResult(_pageTurn, destination);
    }

    private static void DrawActor(SpriteRenderer actor, Vector3 origin, Vector3 target,
                                  Vector3 scale, float t, float height, float tilt)
    {
        float arc = Mathf.Sin(Mathf.PI * t);
        actor.transform.position = Vector3.Lerp(origin, target, Ease(t)) + Vector3.up * (height * arc);
        actor.transform.rotation = Quaternion.Euler(0, 0, tilt * arc);
        actor.transform.localScale = scale * (1 - .83f * Ease((t - .42f) / .58f));
        SetAlpha(actor, 1 - Ease((t - .66f) / .34f));
        actor.enabled = t < 1;
    }

    private void DrawPicture(float draw, float elapsed, float finish)
    {
        _paint.enabled = draw > 0;
        _ink.SetFloat(Progress, draw);
        _paint.SetPropertyBlock(_ink);
        float opacity = Ease((elapsed - .51f) / .2f) * (1 - Ease((elapsed - finish + .07f) / .21f));
        if (_glint)
        {
            float flare = Mathf.Max(0, 1 - Mathf.Abs(elapsed - finish - .15f) * 5);
            _glint.enabled = opacity > 0 || flare > 0;
            _glint.transform.localPosition = _paint.transform.localPosition + (Vector3)_finalGlint;
            SetAlpha(_glint, Mathf.Max(.92f * opacity, flare));
        }
        _quill.enabled = opacity > 0;
        if (!_quill.enabled) return;
        SetAlpha(_quill, opacity);
        float angle = draw * 4 * Mathf.PI;
        Vector2 size = _illustration.bounds.size * _paint.transform.localScale.x;
        Vector3 nib = _paint.transform.localPosition + new Vector3(
            -.456f * Mathf.Cos(angle) * size.x,
            (.421f - .842f * draw + .028f * Mathf.Sin(angle * 2)) * size.y);
        if (_glint) _glint.transform.localPosition = nib;
        var rotation = Quaternion.Euler(0, 0, 9 - 10 * Mathf.Sin(angle));
        _quill.transform.localRotation = rotation;
        float radius = _quill.sprite.bounds.size.y * _quill.transform.localScale.y * .403f;
        _quill.transform.localPosition = nib + rotation * new Vector3(radius, radius) +
                                         Vector3.up * (.23f * (1 - opacity));
    }
}
