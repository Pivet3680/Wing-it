using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WingIt.Transition
{
    [DisallowMultipleComponent]
    public sealed class PageFlightTransition : MonoBehaviour
    {
        [Serializable]
        internal struct TitleLayer
        {
            public RectTransform rect;
            [Tooltip("Canvas width/height fractions. Positive Y moves upwards.")]
            public Vector2 departure;
        }

        [SerializeField] private string destination = "StageSelectScene";
        [SerializeField] private Canvas titleCanvas;
        [SerializeField] private Button startButton;
        [SerializeField] private TitleLayer[] titleLayers;

        [SerializeField, Range(0, 1)] private float introDuration = .30f;
        [SerializeField, Range(0, .25f)] private float pressDuration = .08f;
        [SerializeField, Range(1, 60)] private int frameRate = 24;
        [SerializeField, Min(2)] private int firstRevealFrame = 29;
        [SerializeField] private Texture2D[] frames;

        public static bool IsTransitionRunning => PageFlightPlayback.IsRunning;
        public int FrameCount => frames?.Length ?? 0;
        public int FrameRate => Mathf.Max(1, frameRate);
        public int RevealIndex => FrameCount < 2 ? 0 : Mathf.Clamp(firstRevealFrame - 1, 1, FrameCount - 1);
        internal float IntroDuration => introDuration;
        internal float PressDuration => Mathf.Min(introDuration, pressDuration);
        public Texture2D FrameAt(int index) => frames[index];

        public void Begin()
        {
            if (!Application.isPlaying || PageFlightPlayback.IsRunning || PaperTearOverlay.IsRunning)
                return;
            if (!titleCanvas || !startButton || FrameCount < 2 || titleLayers == null ||
                Array.Exists(titleLayers, layer => !layer.rect) || Array.Exists(frames, frame => !frame) ||
                !Application.CanStreamedLevelBeLoaded(destination))
            {
                Debug.LogError("Page Flight: connect the title canvas, button, layers, frames and build scene.", this);
                return;
            }
            PageFlightPlayback.StartTransition(this, destination, titleCanvas, startButton, titleLayers);
        }
    }
}

