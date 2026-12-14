using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WingIt.Transition
{
    internal sealed class PaperTearOverlay : MonoBehaviour
    {
        internal const int Frames = 36;
        internal const int Fps = 24;
        internal static bool IsRunning => instance != null;

        private static readonly int FrameProperty = Shader.PropertyToID("_Frame");
        private static PaperTearOverlay instance;

        [Serializable]
        internal sealed class Particle
        {
            public int tile;
            public float birth, death, x, y, vx, vy, seed, spin, size;
        }

        [Serializable]
        internal sealed class Motion
        {
            public Particle[] particles;
        }

        private Canvas overlay;
        private Material paperMaterial;
        private Texture2D titleCapture;
        private RawImage[] shards;
        private EventSystem[] titleSystems;
        private readonly List<PaperTearInputGate> gates = new();
        private readonly List<EventSystem> gameSystems = new();
        private string destination;

        internal static void Play(string destination, Shader shader, Texture2D profile,
            Texture2D atlas, Motion motion, Vector4 button, EventSystem[] systems, bool trail)
        {
            if (IsRunning) return;
            var owner = new GameObject("Wing it! Paper Tear");
            DontDestroyOnLoad(owner);
            instance = owner.AddComponent<PaperTearOverlay>();
            instance.StartCoroutine(instance.Run(destination, shader, profile, atlas, motion,
                button, systems, trail));
        }

        private IEnumerator Run(string scene, Shader shader, Texture2D profile, Texture2D atlas,
            Motion motion, Vector4 button, EventSystem[] systems, bool trail)
        {
            destination = scene;
            titleSystems = systems;
            foreach (var system in titleSystems) system.enabled = false;

            yield return new WaitForEndOfFrame();
            titleCapture = ScreenCapture.CaptureScreenshotAsTexture();
            if (!titleCapture)
            {
                Debug.LogError("Paper Tear: title capture failed.");
                Destroy(gameObject);
                yield break;
            }
            titleCapture.wrapMode = TextureWrapMode.Clamp;
            titleCapture.filterMode = FilterMode.Bilinear;
            BuildOverlay(shader, profile, atlas, motion, button, trail);

            // Present the opaque capture before the original canvas is unloaded.
            yield return null;
            SceneManager.sceneLoaded += HoldGameInput;
            AsyncOperation load = null;
            try
            {
                load = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Single);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            if (load == null)
            {
                Debug.LogError($"Paper Tear: failed to load {destination}.");
                Destroy(gameObject);
                yield break;
            }
            yield return load;
            yield return new WaitForEndOfFrame();

            double started = Time.unscaledTimeAsDouble;
            int shown = 0;
            while (true)
            {
                double elapsed = Time.unscaledTimeAsDouble - started;
                if (elapsed >= (double)Frames / Fps) break;
                int frame = Mathf.Clamp((int)(elapsed * Fps), 0, Frames - 1);
                if (frame != shown)
                {
                    ShowFrame(frame, motion);
                    shown = frame;
                }
                yield return null;
            }
            ShowFrame(Frames - 1, motion);
            yield return new WaitForEndOfFrame();
            overlay.enabled = false;
            RestoreInput();
            Destroy(gameObject);
        }

        private void BuildOverlay(Shader shader, Texture2D profile, Texture2D atlas,
            Motion motion, Vector4 button, bool trail)
        {
            overlay = gameObject.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = short.MaxValue;

            var sheet = MakeImage("TitleCapture · PaperCurl");
            sheet.rectTransform.anchorMin = Vector2.zero;
            sheet.rectTransform.anchorMax = Vector2.one;
            sheet.rectTransform.offsetMin = Vector2.zero;
            sheet.rectTransform.offsetMax = Vector2.zero;
            paperMaterial = new Material(shader);
            paperMaterial.SetFloat("_TitleCaptureSrgbSampling", titleCapture.isDataSRGB ? 1 : 0);
            paperMaterial.SetTexture("_TearProfile", profile);
            paperMaterial.SetVector("_StartButton", button);
            paperMaterial.SetFloat("_OptionalTrail", trail ? 1 : 0);
            sheet.material = paperMaterial;
            sheet.texture = titleCapture;

            shards = new RawImage[motion.particles.Length];
            for (int i = 0; i < shards.Length; i++)
            {
                Particle p = motion.particles[i];
                RawImage shard = MakeImage($"PaperDebris {i + 1}");
                shard.texture = atlas;
                shard.uvRect = new Rect(p.tile * .25f, 0, .25f, 1);
                shard.enabled = false;
                shards[i] = shard;
            }
        }

        private RawImage MakeImage(string imageName)
        {
            var image = new GameObject(imageName, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(transform, false);
            image.raycastTarget = false;
            return image;
        }

        private void ShowFrame(int frame, Motion motion)
        {
            paperMaterial.SetFloat(FrameProperty, frame);
            for (int i = 0; i < shards.Length; i++)
            {
                Particle p = motion.particles[i];
                RawImage shard = shards[i];
                shard.enabled = frame > p.birth && frame < p.death;
                if (!shard.enabled) continue;
                float t = (frame - p.birth) / (p.death - p.birth);
                float x = p.x + p.vx * t + .038f * Mathf.Sin(8 * t + p.seed) * t;
                float y = p.y + p.vy * Mathf.Pow(t, 1.15f);
                float flutter = Mathf.Sin(11 * t + p.seed);
                float alpha = Mathf.SmoothStep(0, 1, t / .15f) * (1 - Mathf.SmoothStep(0, 1, (t - .89f) / .11f));
                var rect = shard.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(x, 1 - y);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(p.size * (.55f + .45f * flutter * flutter),
                    p.size * .74f) * (overlay.pixelRect.height / 1080f);
                rect.localRotation = Quaternion.Euler(0, 0, -p.spin * t);
                shard.color = new Color(1, 1, 1, alpha);
            }
        }

        private void HoldGameInput(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != destination && scene.path != destination) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (var gate in root.GetComponentsInChildren<PaperTearInputGate>())
                {
                    gate.Hold();
                    gates.Add(gate);
                }
                foreach (var system in root.GetComponentsInChildren<EventSystem>())
                {
                    if (!system.enabled) continue;
                    system.enabled = false;
                    gameSystems.Add(system);
                }
            }
            if (gates.Count == 0)
                Debug.LogWarning($"Paper Tear: {scene.name} has no PaperTearInputGate.");
        }

        private void RestoreInput()
        {
            foreach (var gate in gates) if (gate) gate.Release();
            foreach (var system in gameSystems) if (system) system.enabled = true;
            if (titleSystems != null)
                foreach (var system in titleSystems) if (system) system.enabled = true;
            gates.Clear();
            gameSystems.Clear();
            titleSystems = null;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HoldGameInput;
            RestoreInput();
            if (paperMaterial) Destroy(paperMaterial);
            if (titleCapture) Destroy(titleCapture);
            if (instance == this) instance = null;
        }
    }
}
