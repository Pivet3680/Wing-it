using UnityEngine;

// World-space prints outlive the target and stay at the original contact point.
internal sealed class EnemyImpact2D : MonoBehaviour
{
    private const int FrameCount = 12;
    private enum Print { Shot, Stomp, Inky }

    private static Sprite[] _frames;
    private static readonly EnemyImpact2D[] Pool = new EnemyImpact2D[12];
    private SpriteRenderer _art;
    private int _first;
    private float _age, _duration;

    internal static void Shot(Vector2 point, Vector2 velocity)
    {
        Play(Print.Shot, point, .55f, .19f,
            Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
    }

    internal static void Stomp(Vector2 point)
    {
        Play(Print.Stomp, point, 1f, .36f);
    }

    internal static void Inky(Vector3 point, int direction, float scale, SpriteRenderer source)
    {
        Play(Print.Inky, point, scale * .78f, .32f, flip: direction < 0, source: source);
    }

    private static void Play(Print print, Vector3 point, float scale, float duration,
        float angle = 0f, bool flip = false, SpriteRenderer source = null)
    {
        if (scale <= 0f) return;
        if (_frames == null || (_frames.Length > 0 && !_frames[0]))
        {
            // The shared sheet uses a zero-padded frame number before each label.
            _frames = Resources.LoadAll<Sprite>("EnemyPaperImpacts");
            System.Array.Sort(_frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (_frames.Length != FrameCount * 3)
                Debug.LogError("EnemyPaperImpacts requires 12 frames per impact.");
        }
        if (_frames.Length != FrameCount * 3) return;

        for (int i = 0; i < Pool.Length; i++)
        {
            var effect = Pool[i];
            if (!effect)
            {
                var obj = new GameObject("Enemy impact");
                Pool[i] = effect = obj.AddComponent<EnemyImpact2D>();
                effect._art = obj.AddComponent<SpriteRenderer>();
            }
            else if (effect.enabled) continue;

            effect._first = (int)print * FrameCount;
            effect._age = 0f;
            effect._duration = duration;
            effect.transform.SetPositionAndRotation(point, Quaternion.Euler(0, 0, angle));
            effect.transform.localScale = Vector3.one * scale;
            var art = effect._art;
            art.sortingLayerID = source ? source.sortingLayerID : 0;
            art.sortingOrder = source ? source.sortingOrder + 5 : 9;
            art.sprite = _frames[effect._first];
            art.flipX = flip;
            art.enabled = effect.enabled = true;
            return;
        }
    }

    private void LateUpdate()
    {
        if (_age >= _duration)
        {
            _art.enabled = enabled = false;
            return;
        }
        _art.sprite = _frames[_first + (int)(_age / _duration * FrameCount)];
        _age += Time.deltaTime;
    }
}
