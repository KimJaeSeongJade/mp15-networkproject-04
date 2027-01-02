using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "MissionStageData", menuName = "Mission/MissionStageData")]
public class MissionStageData : ScriptableObject
{
    [Header("Stage Info")]
    [SerializeField] private MissionStage _missionStage;
    [SerializeField] private string _stageName;

    [Header("Stage Settings")]
    [SerializeField, Min(0.01f)] private float _weight = 1f;
    [SerializeField] private List<MissionData> _missionLists;

    public MissionStage MStage => _missionStage;
    public string StageName => _stageName;
    public float Weight => _weight;
    public List<MissionData> MissionLists => _missionLists;
}
