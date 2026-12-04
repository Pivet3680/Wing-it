using UnityEngine;

[DisallowMultipleComponent]
public sealed class MeadowDecorRotor : MonoBehaviour
{
    public float degreesPerSecond;

    private void Update()
    {
        transform.Rotate(0f, 0f, -degreesPerSecond * Time.deltaTime, Space.Self);
    }
}

