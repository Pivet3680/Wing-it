using UnityEngine;
using UnityEngine.UI;

// Vector UI: keeps the outline steady while only the indicated input lights up.
[RequireComponent(typeof(CanvasRenderer))]
[AddComponentMenu("")]
public sealed class TutorialInputGlyph2D : MaskableGraphic
{
    internal enum Prompt { Move, Jump, Dash, Fire, Stomp, Panel, Block, Launch, Arrow }

    private static readonly Color32 Ink = new(61, 43, 68, 255);
    private static readonly Color32 Paper = new(255, 244, 213, 255);
    private static readonly Color32 Gold = new(255, 197, 77, 255);
    private static readonly Color32 Edge = new(164, 114, 81, 255);

    private Prompt _prompt;
    private float _started;
    private int _frame = -1;
    private bool _pulsing = true;

    internal void SetPulsing(bool pulsing)
    {
        if (_pulsing == pulsing) return;
        _pulsing = pulsing;
        _started = Time.time;
        _frame = 0;
        SetVerticesDirty();
    }

    internal void Configure(Prompt prompt)
    {
        _prompt = prompt;
        raycastTarget = false;
        SetVerticesDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        _started = Time.time;
        _frame = -1;
    }

    private void Update()
    {
        if (_prompt is Prompt.Panel or Prompt.Arrow || !_pulsing)
            return;

        // Two deliberate presses per 1.5 s, with a quiet interval between them.
        int frame = Mathf.FloorToInt(Mathf.Repeat(Time.time - _started, 1.5f) * 12f);
        if (_frame == frame)
            return;

        _frame = frame;
        SetVerticesDirty();
    }

    private float Pulse(int start, int end)
    {
        if (!_pulsing || _frame < start || _frame >= end)
            return 0f;

        return Mathf.Sin(Mathf.PI * (_frame - start + 1) / (end - start + 1));
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();

        switch (_prompt)
        {
            case Prompt.Move:
                Key(mesh, -28f, 46f, Pulse(0, 6));
                Key(mesh, 28f, 46f, Pulse(8, 14));
                break;
            case Prompt.Jump:
                Key(mesh, 0f, 48f, Pulse(0, 8));
                break;
            case Prompt.Launch:
                Key(mesh, 0f, 106f, Pulse(0, 8));
                break;
            case Prompt.Arrow:
                Stroke(mesh, new(-15f, 0f), new(15f, 0f), 4f, Ink);
                Stroke(mesh, new(5f, 10f), new(15f, 0f), 4f, Ink);
                Stroke(mesh, new(5f, -10f), new(15f, 0f), 4f, Ink);
                break;
            case Prompt.Dash:
                Key(mesh, -66f, 45f, Pulse(0, 5));
                Key(mesh, 40f, 99f, Pulse(6, 14));
                Stroke(mesh, new(-33f, 0f), new(-19f, 0f), 3f, Ink);
                Stroke(mesh, new(-25f, 6f), new(-19f, 0f), 3f, Ink);
                Stroke(mesh, new(-25f, -6f), new(-19f, 0f), 3f, Ink);
                break;
            case Prompt.Fire:
                Mouse(mesh, Pulse(0, 8));
                break;
            case Prompt.Block:
                Mouse(mesh, 0f);
                float press = Pulse(0, 8);
                Rounded(mesh, new(-7f, 6f, 14f, 19f), 5f, Ink);
                Rounded(mesh, new(-4.5f, 9f - press * 2, 9f, 13f), 3f, Color32.Lerp(Paper, Gold, press));
                break;
            case Prompt.Stomp:
                Stomp(mesh);
                break;
            case Prompt.Panel:
                Rect box = rectTransform.rect;
                Rounded(mesh, box, 13f, new Color32(65, 47, 74, 44));
                box = new Rect(box.x + 1.5f, box.y + 1.5f, box.width - 3f, box.height - 3f);
                Rounded(mesh, box, 11.5f, new Color32(255, 255, 255, 184));
                break;
        }
    }

    private static void Key(VertexHelper mesh, float x, float width, float pulse)
    {
        float lift = Mathf.Lerp(2.5f, -1.5f, pulse);
        Rounded(mesh, new(x - width / 2f, -23f, width, 45f), 8f, Ink);
        Rounded(mesh, new(x - width / 2f + 2.5f, -20.5f, width - 5f, 38f), 6f, Edge);
        Rounded(mesh, new(x - width / 2f, -19f + lift, width, 41f), 8f, Ink);
        Rounded(mesh, new(x - width / 2f + 2.5f, -16.5f + lift, width - 5f, 36f),
            6f, Color32.Lerp(Paper, Gold, pulse));
    }

    private static void Mouse(VertexHelper mesh, float pulse)
    {
        Rounded(mesh, new(-21f, -30f, 42f, 60f), 17f, Ink);
        Rounded(mesh, new(-18.3f, -27.3f, 36.6f, 54.6f), 14f, Paper);
        Rounded(mesh, new(-17f, 5f, 16f, 20f), 6f, Color32.Lerp(Paper, Gold, pulse));
        Stroke(mesh, new(-18.3f, 3.5f), new(18.3f, 3.5f), 2.6f, Ink);
        Stroke(mesh, new(0f, 4f), new(0f, 25f), 2.6f, Ink);
        Rounded(mesh, new(-3.8f, 10f, 7.6f, 12f), 3f, Ink);
        Rounded(mesh, new(-1.7f, 12f, 3.4f, 8f), 1.5f, Paper);
    }

    private void Stomp(VertexHelper mesh)
    {
        // Hooded silhouette drops onto the bunny, then bounces after contact.
        float t = Mathf.Max(0, _frame) / 12f;
        float height = t < 0.4f
            ? Mathf.Lerp(19f, -5f, Mathf.Pow(t / 0.4f, 1.55f))
            : Mathf.Lerp(-5f, 19f, Mathf.SmoothStep(0f, 1f, (t - 0.4f) / 0.5f));
        bool contact = _frame >= 5 && _frame <= 7;
        float squash = contact ? 3f : 0f;

        // Keep the ears outside Luna's silhouette at contact.
        var peach = new Color32(248, 164, 116, 255);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 start = new(9f * side, -14f - squash);
            Vector2 tip = new((17f + squash * 2f) * side, -1f - squash * 3f);
            Stroke(mesh, start, tip, 10f, Ink);
            Stroke(mesh, start, tip, 6f, Paper);
            Stroke(mesh, start, tip, 3f, peach);
        }
        Rounded(mesh, new(-21f, -29f, 42f, 21f - squash), 9f, Ink);
        Rounded(mesh, new(-18.5f, -26.5f, 37f, 16f - squash), 7f, Paper);
        for (int side = -1; side <= 1; side += 2)
        {
            Rounded(mesh, new(side * 13f - 2.5f, -23f, 5f, 4f), 2f, peach);
            Rounded(mesh, new(side * 8f - 2f, -19f - squash, 4f, 5f), 2f, Ink);
        }
        Triangle(mesh, new(-3f, -20f), new(3f, -20f), new(0f, -23f), Edge);

        // Luna: pointed paper hood, face and boots. No arrow resembling a key input.
        Triangle(mesh, new(-15f, height + 7f), new(-4f, height + 21f), new(13f, height + 9f), Ink);
        Triangle(mesh, new(-11f, height + 8f), new(-4f, height + 17f), new(9f, height + 9f), Paper);
        Rounded(mesh, new(-12f, height, 24f, 13f), 5f, Ink);
        Rounded(mesh, new(-8f, height + 3f, 17f, 8f), 3f, Paper);
        Rounded(mesh, new(-10f, height - 3f, 7f, 5f), 2f, Ink);
        Rounded(mesh, new(3f, height - 3f, 7f, 5f), 2f, Ink);

        if (contact)
        {
            float reach = 5f + (_frame - 5) * 2f;
            Stroke(mesh, new(-25f, -10f), new(-25f - reach, -5f), 3f, Gold);
            Stroke(mesh, new(25f, -9f), new(25f + reach, -4f), 3f, Gold);
            Triangle(mesh, new(-25f, 1f), new(-20f, 8f), new(-17f, 0f), Gold);
        }
    }

    private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color tint)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(a, tint, Vector2.zero);
        mesh.AddVert(b, tint, Vector2.zero);
        mesh.AddVert(c, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
    }


    private static void Rounded(VertexHelper mesh, Rect box, float radius, Color tint)
    {
        const int steps = 4;
        int center = mesh.currentVertCount;
        mesh.AddVert(box.center, tint, Vector2.zero);
        for (int corner = 0; corner < 4; corner++)
        {
            float x = corner == 0 || corner == 3 ? box.xMax - radius : box.xMin + radius;
            float y = corner < 2 ? box.yMax - radius : box.yMin + radius;
            for (int step = 0; step <= steps; step++)
            {
                float angle = (corner + (float)step / steps) * Mathf.PI * 0.5f;
                mesh.AddVert(new Vector3(x + Mathf.Cos(angle) * radius,
                    y + Mathf.Sin(angle) * radius), tint, Vector2.zero);
            }
        }

        int count = 4 * (steps + 1);
        for (int i = 0; i < count; i++)
            mesh.AddTriangle(center, center + 1 + i, center + 1 + (i + 1) % count);
    }

    private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, float width, Color tint)
    {
        Vector2 axis = (b - a).normalized;
        Vector2 side = new Vector2(-axis.y, axis.x) * (width * 0.5f);
        int index = mesh.currentVertCount;
        mesh.AddVert(a - side, tint, Vector2.zero);
        mesh.AddVert(b - side, tint, Vector2.zero);
        mesh.AddVert(b + side, tint, Vector2.zero);
        mesh.AddVert(a + side, tint, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
