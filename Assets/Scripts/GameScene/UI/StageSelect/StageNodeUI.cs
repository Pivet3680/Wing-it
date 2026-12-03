using System;
using UnityEngine;

public class StageNodeUI : MonoBehaviour
{
    [Header("Stage Information")]
    [SerializeField] private string _stageName;
    [SerializeField] private string _sceneName;

    [Header("Node Images")]
    [SerializeField] private GameObject _normal;
    [SerializeField] private GameObject _emphasis;

    public string StageName => _stageName;
    public string SceneName => _sceneName;

    public void SetSelected(bool isSelected)
    {
        _normal.SetActive(!isSelected);
        _emphasis.SetActive(isSelected);
    }
}
