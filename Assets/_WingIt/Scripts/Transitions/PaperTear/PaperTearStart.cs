using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WingIt.Transition
{
    [DisallowMultipleComponent]
    public sealed class PaperTearStart : MonoBehaviour
    {
        [SerializeField] private string gameScene = "Stage 1";
        [SerializeField] private Shader paperShader;
        [SerializeField] private Texture2D tearProfile;
        [SerializeField] private Texture2D debrisAtlas;
        [SerializeField] private TextAsset debrisMotion;
        [SerializeField] private Button startButton;
        [SerializeField] private bool showOptionalTrail;

        public void Begin()
        {
            if (PaperTearOverlay.IsRunning) return;
            if (!paperShader || !paperShader.isSupported || !tearProfile || !debrisAtlas ||
                !debrisMotion || !startButton || !Application.CanStreamedLevelBeLoaded(gameScene))
            {
                Debug.LogError("Paper Tear: verify the shader, textures, motion, start button and Build Profile.", this);
                return;
            }

            PaperTearOverlay.Motion motion;
            try
            {
                motion = JsonUtility.FromJson<PaperTearOverlay.Motion>(debrisMotion.text);
                if (motion?.particles == null ||
                    Array.Exists(motion.particles, p => p == null || p.tile < 0 || p.tile > 3 ||
                        p.birth >= p.death || p.size <= 0))
                    throw new FormatException("Invalid debris motion data.");
            }
            catch (Exception error)
            {
                Debug.LogException(error, this);
                return;
            }

            var systems = Array.FindAll(FindObjectsByType<EventSystem>(),
                system => system.gameObject.scene == gameObject.scene && system.enabled);
            var rect = (RectTransform)startButton.transform;
            var rootCanvas = startButton.GetComponentInParent<Canvas>().rootCanvas;
            var camera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            Vector2 center = (a + b) * .5f;
            var button = new Vector4(center.x / Screen.width, 1 - center.y / Screen.height,
                Mathf.Max(.02f, Mathf.Abs(b.x - a.x) * .30f / Screen.width),
                Mathf.Max(.02f, Mathf.Abs(b.y - a.y) * .55f / Screen.height));

            PaperTearOverlay.Play(gameScene, paperShader, tearProfile, debrisAtlas,
                motion, button, systems, showOptionalTrail);
        }
    }
}
