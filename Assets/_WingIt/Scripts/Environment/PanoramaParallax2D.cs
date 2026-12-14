using System;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public sealed class PanoramaParallax2D : MonoBehaviour
{
    private enum VerticalPlacement
    {
        Parallax,
        ViewportBottom,
        ViewportTop
    }

    [Serializable]
    private sealed class Layer
    {
        public Transform root;
        [Range(-1f, 1f)] public float horizontalFollow;
        [Range(-1f, 1f)] public float verticalFollow;
        [FormerlySerializedAs("anchorToViewportBottom")]
        [Tooltip("Anchor to an orthographic viewport edge instead of using Vertical Follow.")]
        public VerticalPlacement verticalPlacement;
        [FormerlySerializedAs("viewportBottomOffset")]
        [Tooltip("Vertical offset in world units from the selected viewport edge.")]
        public float viewportEdgeOffset;

        [NonSerialized] public Vector3 authoredPosition;
    }

    [SerializeField] private Camera viewCamera;
    [SerializeField, Tooltip("World-space camera center for the authored panorama layout.")]
    private Vector2 cameraReferencePosition;
    [SerializeField, Tooltip("Use distinct layer roots. 0 holds a layer in world space, 1 follows the camera, and negative values move against the camera.")]
    private Layer[] layers = Array.Empty<Layer>();

    private void Awake()
    {
        foreach (var layer in layers)
        {
            if (layer.root)
                layer.authoredPosition = layer.root.position;
        }
    }

    private void LateUpdate()
    {
        if (!viewCamera)
            return;

        Vector2 cameraOffset = (Vector2)viewCamera.transform.position - cameraReferencePosition;
        foreach (var layer in layers)
        {
            if (!layer.root)
                continue;

            var offset = new Vector3(cameraOffset.x * layer.horizontalFollow, cameraOffset.y * layer.verticalFollow, 0f);
            var position = layer.authoredPosition + offset;
            if (viewCamera.orthographic && layer.verticalPlacement != VerticalPlacement.Parallax)
            {
                float edge = layer.verticalPlacement == VerticalPlacement.ViewportTop ? 1f : -1f;
                position.y = viewCamera.transform.position.y + edge * viewCamera.orthographicSize + layer.viewportEdgeOffset;
            }

            layer.root.position = position;
        }
    }
}
