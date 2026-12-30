using System;
using UnityEngine;

[CreateAssetMenu(fileName = "MissionData", menuName = "Scriptable Objects/MissionData")]
public class MissionData : ScriptableObject
{
    [SerializeField] private MissionStage _missionStage;
    [SerializeField] private MissionCategory _missionCategory;
    [SerializeField] private string _missionName;
    [SerializeField] private MissionType _missionType;
    [SerializeField] private int _missionCount;
    [SerializeField] private MissionState _missionState;

    public MissionStage MStage => _missionStage;
    public MissionCategory MCategory => _missionCategory;
    public string MName => _missionName;
    public MissionType MType => _missionType;
    public int MCount => _missionCount;
    public MissionState MState => _missionState;
}
