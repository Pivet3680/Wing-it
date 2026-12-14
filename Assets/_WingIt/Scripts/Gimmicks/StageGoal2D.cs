using UnityEngine;

public class StageGoal2D : MonoBehaviour
{
    [SerializeField]
    private StageClearController _stageClearController;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (!_stageClearController)
            _stageClearController = FindAnyObjectByType<StageClearController>();
        if (!_stageClearController)
        {
            Debug.LogError("Stage goal needs a StageClearController in the scene.", this);
            return;
        }

        _stageClearController.ClearStage(GetComponent<StorybookPortal>());
    }
}
