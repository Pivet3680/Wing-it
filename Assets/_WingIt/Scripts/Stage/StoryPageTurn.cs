using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Keep a single still frame over the live result scene, then peel that frame away.
public sealed class StoryPageTurn : MonoBehaviour
{
    private static StoryPageTurn _active;
    public static bool IsTurning => _active != null;
    private RenderTexture _frame;
    private Material _paper;

    public static StoryPageTurn Prepare(AudioClip score)
    {
        var root = new GameObject("Storybook • page turn", typeof(RectTransform));
        DontDestroyOnLoad(root);
        _active = root.AddComponent<StoryPageTurn>();
        if (score)
        {
            var sound = root.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.PlayOneShot(score, .72f);
        }
        return _active;
    }

    public void OpenResult(Shader shader, string destination)
    {
        _frame = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(_frame);
        _paper = new Material(shader);
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        var sheet = new GameObject("Completed leaf", typeof(RectTransform)).AddComponent<RawImage>();
        sheet.transform.SetParent(canvas.transform, false);
        sheet.rectTransform.anchorMin = Vector2.zero;
        sheet.rectTransform.anchorMax = Vector2.one;
        sheet.rectTransform.offsetMin = sheet.rectTransform.offsetMax = Vector2.zero;
        sheet.raycastTarget = false;
        sheet.texture = _frame;
        sheet.material = _paper;
        StartCoroutine(Peel(destination));
    }

    private IEnumerator Peel(string destination)
    {
        yield return SceneManager.LoadSceneAsync(destination);
        yield return null;
        const float duration = .56f;
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            _paper.SetFloat("_Turn", t / duration);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (_active == this) _active = null;
        if (_paper) Destroy(_paper);
        if (_frame) RenderTexture.ReleaseTemporary(_frame);
    }
}
