using UnityEngine;

[DefaultExecutionOrder(1000)]
public sealed class MeadowBackgroundParallax : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField] private SpriteRenderer backdropPaper;
    [SerializeField, Min(0f)] private float cloudSpeed = 0.3f;
    [SerializeField] private SpriteRenderer[] clouds;

    private Vector3 authoredScale;
    private float authoredPaperWidth;
    private float cloudPadding;

    private void Awake()
    {
        authoredScale = transform.localScale;
        if (backdropPaper)
            authoredPaperWidth = backdropPaper.bounds.size.x;

        if (clouds == null)
            return;

        foreach (var cloud in clouds)
        {
            if (!cloud)
                continue;

            var bounds = cloud.bounds;
            var pivotOffset = Mathf.Abs(bounds.center.x - cloud.transform.position.x);
            cloudPadding = Mathf.Max(cloudPadding, bounds.extents.x + pivotOffset);
        }
    }

    private void LateUpdate()
    {
        if (!viewCamera)
            return;

        var halfView = viewCamera.orthographicSize * viewCamera.aspect;
        var widthScale = authoredPaperWidth > 0f ? Mathf.Max(1f, 2f * halfView / authoredPaperWidth) : 1f;
        var scale = authoredScale;
        scale.x *= widthScale;
        if (transform.localScale != scale)
            transform.localScale = scale;

        if (clouds == null)
            return;

        var distance = cloudSpeed * Time.deltaTime;
        var halfSpan = halfView + cloudPadding * widthScale;
        var left = viewCamera.transform.position.x - halfSpan;

        foreach (var cloud in clouds)
        {
            if (!cloud)
                continue;

            var position = cloud.transform.position;
            position.x = left + Mathf.Repeat(position.x - left + distance, 2f * halfSpan);
            cloud.transform.position = position;
        }
    }
}
