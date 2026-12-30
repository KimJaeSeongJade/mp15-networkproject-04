using System;
using UnityEngine;

[CreateAssetMenu(fileName = "MissionData", menuName = "Mission/MissionData")]
public class MissionData : ScriptableObject
{
    [Header("Mission Info")]
   
    [SerializeField] private MissionCategory _missionCategory;
    [SerializeField] private string _missionName;
    [SerializeField] private MissionType _missionType;

    [Header("Mission Settings")]
    [SerializeField, Min(1)] private int _defaultRequiredCount = 1;
    [SerializeField, Min(0.01f)] private float _weight = 1f;
    [SerializeField] private GameObject _missionPrefab; 

    public MissionCategory MCategory => _missionCategory;
    public string MName => _missionName;
    public MissionType MType => _missionType;
    public int DefaultRequiredCount => _defaultRequiredCount;
    public float Weight => _weight;
    public GameObject MissionPrefab => _missionPrefab; 
}
