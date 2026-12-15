using UnityEngine;
using UnityEngine.UI;

// The image pivots at the nib. The same flight path drives the gold ink stroke.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class MapQuillUI : MaskableGraphic
{
    [SerializeField] private Image _pen;
    private int _index;
    private int _count;
    private float _age;
    private float Duration => _index == 2 ? .79f : _index == 1 ? .57f : .62f;
    private int Side => _index == 0 ? -1 : 1;

    private float RestAngle(int count) => count == 1 ? 7 : _index == 2 ? -4 : Side * (count == 2 ? 17 : 26);

    public void Pose(int index, int count, float age, float recoil, int existing, float spread)
    {
        _index = index;
        _count = count;
        _age = age;
        bool visible = index < count && age >= -Duration;
        if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        if (!visible) return;

        bool drawing = age < .17f;
        if (enabled != drawing) enabled = drawing;
        if (drawing) SetVerticesDirty();

        Vector2 tip = Flight(age, out float angle, out float length);
        float depth = 0;
        if (age >= 0)
        {
            float rest = RestAngle(count);
            if (index < existing && spread < 1f)
            {
                // The seated nib stays in the bottle while the old fan opens up.
                rest = Mathf.Lerp(RestAngle(existing), rest, spread);
                if (existing == 1)
                {
                    tip.x *= spread;
                    length = Mathf.Lerp(108, length, spread);
                }
            }
            float kick = index == 2 ? -18 : -Side * 29;
            angle = rest + ((angle - rest) * Mathf.Cos(age * 26) + kick * Mathf.Sin(age * 26))
                * Mathf.Exp(-7.35f * age) + recoil;
            depth = 17 * Mathf.SmoothStep(0, 1, age / .053f)
                + 10 * StageNodeUI.Spring(age, 38, 11) - 3 * StageNodeUI.Spring(age - .09f, 33, 12);
        }

        Quaternion turn = Quaternion.Euler(0, 0, -angle);
        var pen = _pen.rectTransform;
        pen.anchoredPosition = tip + (Vector2)(turn * Vector3.down) * depth;
        pen.localRotation = turn;
        float scale = length / 186.75f;
        bool mirror = count > 1 && index == 0 && (existing != 1 || spread >= .5f);
        pen.localScale = new Vector3((mirror ? -1 : 1) * 1.35f * scale, scale, 1);
        // Hide the submerged part while keeping the shaft's width constant.
        _pen.fillAmount = 1 - Mathf.Max(0, depth - 1) / length;
    }

    private Vector2 Flight(float time, out float angle, out float length)
    {
        float u = Mathf.Clamp01(1 + time / Duration);
        length = (_count == 1 || _index == 2 ? 108 : 99) * (1 + .235f * Mathf.SmoothStep(1, 0, (u - .56f) / .44f));
        if (_index == 2)
        {
            // Orbit the centre of mass, then accelerate straight down into the bottle.
            angle = -357 + 360 * Mathf.SmoothStep(0, 1, (u - .13f) / .55f)
                + 11 * Mathf.Sin(u * Mathf.PI) * Mathf.SmoothStep(1, 0, u / .6f);
            float half = .48f * length;
            float end = 3 * Mathf.Deg2Rad;
            float height = u < .68f ? Cubic(252, 47, 148, 129, u / .68f)
                : Cubic(129, 132, 127, half * Mathf.Cos(end), (u - .68f) / .32f);
            float x = Cubic(77, 46, -32, 0, Mathf.SmoothStep(0, 1, u / .82f));
            float rad = angle * Mathf.Deg2Rad;
            return new Vector2(x - (Mathf.Sin(rad) - Mathf.Sin(end)) * half, height - Mathf.Cos(rad) * half);
        }

        float a = u / .62f, b = (u - .62f) / .38f;
        float arc = u < .62f ? Cubic(.62f, 1.23f, 1.02f, .714f, a) : Cubic(.714f, .53f, .405f, 0, b);
        float h = 57 + 9 * _index;
        float y = u < .62f ? Cubic(380, 62, 58, h, a) : Cubic(h, h - 1, h - 8, 0, b);
        angle = Side * (12 + 45 * Mathf.SmoothStep(0, 1, u / .57f) - 19 * Mathf.SmoothStep(0, 1, (u - .58f) / .42f));
        return new Vector2(Side * (_count == 1 ? 93 * arc : 5.9f + (128 + _index * 4) * arc), y);
    }

    private static float Cubic(float a, float b, float c, float d, float t)
    {
        float v = 1 - t;
        return a*v*v*v + 3*b*t*v*v + 3*c*t*t*v + d*t*t*t;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float fade = Mathf.SmoothStep(1, 0, _age / .17f);
        for (int layer = 0; layer < 2; layer++)
        {
            int start = vh.currentVertCount;
            Vector2 last = default;
            for (int j = 0; j <= 20; j++)
            {
                float u = j / 20f;
                float t = _age - (1 - u) * (_index == 2 ? .175f : .148f);
                if (t > 0 || t < -Duration) continue;
                var p = Flight(t, out _, out _);
                float width = (layer == 0 ? 3.1f : 1.7f) * u * (.36f + .64f * Mathf.Sin(u * 2.8f));
                Vector2 wing = Vector2.Perpendicular((p - last).normalized) * width;
                Color tint = layer == 0 ? new Color(1,.65f,.19f,.72f) : new Color(1,.98f,.77f,.94f);
                tint.a *= fade;
                int k = vh.currentVertCount;
                vh.AddVert(p - wing, tint, Vector2.zero);
                vh.AddVert(p + wing, tint, Vector2.zero);
                if (k > start)
                {
                    vh.AddTriangle(k - 2, k - 1, k);
                    vh.AddTriangle(k, k - 1, k + 1);
                }
                last = p;
            }
        }
    }
}
