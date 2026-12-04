using UnityEngine;

public class StageTimer : MonoBehaviour
{
    public float ElapsedTime { get; private set; }

    private bool _isStopped;

    private void Update()
    {
        if (_isStopped)
            return;

        ElapsedTime += Time.deltaTime;
    }

    public void StopTimer()
    {
        _isStopped = true;
    }
}
