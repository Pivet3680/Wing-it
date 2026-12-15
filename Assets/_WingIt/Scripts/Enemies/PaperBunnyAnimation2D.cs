using UnityEngine;

public sealed class PaperBunnyAnimation2D : PaperEnemyAnimation2D
{
    // Keep the original hop timing as the bunny accelerates into a chase.
    protected override float WalkPace(float speed) =>
        Mathf.Clamp(1f + (speed - 1.1f) * .3f, .85f, 1.8f);
}
