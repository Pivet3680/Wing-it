using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class StageHeaderHud : MonoBehaviour
{
    [SerializeField] private StageTimer _stageTimer;
    [SerializeField] private TMP_Text _elapsedLabel;

    private int _lastDisplayedCentiseconds = -1;

    private void LateUpdate()
    {
        if (_stageTimer == null || _elapsedLabel == null)
            return;

        int centiseconds = Mathf.FloorToInt(_stageTimer.ElapsedTime * 100f);
        if (centiseconds == _lastDisplayedCentiseconds)
            return;

        _lastDisplayedCentiseconds = centiseconds;
        int minutes = centiseconds / 6000;
        int seconds = centiseconds / 100 % 60;
        _elapsedLabel.SetText("{0:00}:{1:00}.{2:00}", minutes, seconds, centiseconds % 100);
    }
}
