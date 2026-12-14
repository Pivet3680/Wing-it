using UnityEngine;

public class ScoreObject : MonoBehaviour
{
    [SerializeField] private int _collectionId;
    [SerializeField]
    private StageCollectionManager _collectionManager;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // 플레이어인지 확인
        if (!other.CompareTag("Player"))
            return;

        if (_collectionManager == null)
            return;

        // 수집 성공 여부 확인
        if (!_collectionManager.TryCollect(_collectionId))
            return;

        var pickup = GetComponentInChildren<WingStarPickup>();
        if (pickup != null)
            pickup.Play(_collectionManager.CollectedCount);

        // 획득한 오브젝트 비활성화
        gameObject.SetActive(false);
    }
}
