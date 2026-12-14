using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WingIt.Transition
{
    internal sealed class PageFlightPlayback : MonoBehaviour
    {
        private sealed class Layer
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Vector2 originalPosition;
            public Vector2 movement;
            public float originalAlpha;
            public bool addedGroup;
        }

        private static PageFlightPlayback active;
        internal static bool IsRunning => active != null;

        private readonly List<Layer> layers = new();
        private readonly List<EventSystem> heldSystems = new();
        private readonly List<PaperTearInputGate> heldGates = new();
        private Canvas overlay;
        private RawImage sheet;
        private RectTransform button;
        private Vector3 buttonScale;
        private AsyncOperation load;
        private string destination;

        internal static void StartTransition(PageFlightTransition settings, string destination,
            Canvas titleCanvas, Button startButton, PageFlightTransition.TitleLayer[] titleLayers)
        {
            var host = new GameObject("Wing it! V04 Page Flight", typeof(RectTransform));
            DontDestroyOnLoad(host);
            active = host.AddComponent<PageFlightPlayback>();
            active.StartCoroutine(active.Run(settings, destination, titleCanvas, startButton, titleLayers));
        }

        private IEnumerator Run(PageFlightTransition settings, string scene, Canvas titleCanvas,
            Button startButton, PageFlightTransition.TitleLayer[] titleLayers)
        {
            // Copy the timings and textures before the title scene (the settings owner) unloads.
            int frameRate = settings.FrameRate;
            int revealIndex = settings.RevealIndex;
            float introDuration = settings.IntroDuration;
            float pressDuration = settings.PressDuration;
            var frames = new Texture2D[settings.FrameCount];
            for (int i = 0; i < frames.Length; i++) frames[i] = settings.FrameAt(i);

            destination = scene;
            button = (RectTransform)startButton.transform;
            buttonScale = button.localScale;
            Vector2 titleSize = new Vector2(Screen.width, Screen.height) / Mathf.Max(0.01f, titleCanvas.scaleFactor);
            foreach (var title in titleLayers)
            {
                var group = title.rect.GetComponent<CanvasGroup>();
                bool add = !group;
                if (add) group = title.rect.gameObject.AddComponent<CanvasGroup>();
                layers.Add(new Layer
                {
                    rect = title.rect,
                    group = group,
                    originalPosition = title.rect.anchoredPosition,
                    movement = Vector2.Scale(title.departure, titleSize),
                    originalAlpha = group.alpha,
                    addedGroup = add
                });
            }

            HoldEventSystems(settings.gameObject.scene);
            BuildOverlay(titleCanvas, frames[0]);
            SceneManager.sceneLoaded += OnSceneLoaded;
            try
            {
                load = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
                if (load != null) load.allowSceneActivation = false;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            if (load == null)
            {
                Debug.LogError($"Page Flight: failed to load {scene}.");
                Destroy(gameObject);
                yield break;
            }

            double start = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - start < introDuration)
            {
                MoveTitle((float)(Time.realtimeSinceStartupAsDouble - start), introDuration, pressDuration);
                yield return null;
            }
            MoveTitle(introDuration, introDuration, pressDuration);
            overlay.sortingOrder = short.MaxValue;

            yield return PlayFrames(frames, 0, revealIndex, frameRate);
            // The last opaque frame holds if the disk or scene activation is slow.
            sheet.texture = frames[revealIndex - 1];
            load.allowSceneActivation = true;
            yield return load;
            yield return new WaitForEndOfFrame();

            yield return PlayFrames(frames, revealIndex, frames.Length, frameRate);
            overlay.enabled = false;
            RestoreInput();
            Destroy(gameObject);
        }

        private IEnumerator PlayFrames(Texture2D[] frames, int from, int to, int fps)
        {
            double started = Time.realtimeSinceStartupAsDouble;
            sheet.texture = frames[from];
            while (true)
            {
                int offset = (int)((Time.realtimeSinceStartupAsDouble - started) * fps);
                if (from + offset >= to) break;
                Texture2D frame = frames[from + offset];
                if (sheet.texture != frame) sheet.texture = frame;
                yield return null;
            }
        }

        private void MoveTitle(float time, float duration, float press)
        {
            if (button)
            {
                float bump = time < press ? Mathf.Sin(Mathf.PI * time / press) : 0;
                button.localScale = buttonScale * (1 - .06f * bump);
            }
            float departure = duration > press ? Mathf.SmoothStep(0, 1, (time - press) / (duration - press)) : 1;
            foreach (Layer layer in layers)
            {
                if (!layer.rect) continue;
                layer.rect.anchoredPosition = layer.originalPosition + layer.movement * departure;
                layer.group.alpha = layer.originalAlpha * (1 - departure);
            }
        }

        private void BuildOverlay(Canvas titleCanvas, Texture2D first)
        {
            overlay = gameObject.AddComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.targetDisplay = titleCanvas.targetDisplay;
            overlay.sortingOrder = Mathf.Max(short.MinValue, titleCanvas.sortingOrder - 1);

            sheet = new GameObject("V04 RGBA frame", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            sheet.transform.SetParent(transform, false);
            sheet.raycastTarget = false;
            sheet.rectTransform.anchorMin = Vector2.zero;
            sheet.rectTransform.anchorMax = Vector2.one;
            sheet.rectTransform.offsetMin = Vector2.zero;
            sheet.rectTransform.offsetMax = Vector2.zero;
            sheet.texture = first;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != destination && scene.path != destination) return;
            HoldEventSystems(scene);
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (var gate in root.GetComponentsInChildren<PaperTearInputGate>())
            {
                gate.Hold();
                heldGates.Add(gate);
            }
        }

        private void HoldEventSystems(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (var system in root.GetComponentsInChildren<EventSystem>())
            {
                if (!system.enabled) continue;
                system.enabled = false;
                heldSystems.Add(system);
            }
        }

        private void RestoreInput()
        {
            foreach (var gate in heldGates) if (gate) gate.Release();
            foreach (var system in heldSystems) if (system) system.enabled = true;
            heldGates.Clear();
            heldSystems.Clear();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (load != null && !load.isDone) load.allowSceneActivation = true;
            RestoreInput();

            if (button) button.localScale = buttonScale;
            foreach (Layer layer in layers)
            {
                if (!layer.rect) continue;
                layer.rect.anchoredPosition = layer.originalPosition;
                layer.group.alpha = layer.originalAlpha;
                if (layer.addedGroup) Destroy(layer.group);
            }
            if (active == this) active = null;
        }
    }
}
