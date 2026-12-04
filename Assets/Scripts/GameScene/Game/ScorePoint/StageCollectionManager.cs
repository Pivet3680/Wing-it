using System;
using UnityEngine;

public class StageCollectionManager : MonoBehaviour
{
    [SerializeField, Min(1)]
    private int _totalCount = 3;
    private bool[] _colleted;

    public int TotalCount => _totalCount;
    public int CollectedCount { get; private set; }

    public bool IsAllCollented =>
        CollectedCount == _totalCount;

    public event Action<int> OnCollected;

    private void Awake()
    {
        _colleted = new bool[_totalCount];
    }

    public bool TryCollect(int id)
    {
        // 유효하지 않은 ID 검사
        if (id < 0 || id >= _totalCount)
            return false;

        // 이미 획득했다면, 무시
        if (_colleted[id])
            return false;

        _colleted[id] = true;
        CollectedCount++;

        OnCollected?.Invoke(id);

        return true;
    }

    public bool IsCollected(int id)
    {
        if (id < 0 || id >= _totalCount)
            return false;

        return _colleted[id];
    }
}
