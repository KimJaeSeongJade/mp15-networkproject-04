using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;


public class MissionManager : NetworkBehaviour
{
    public static MissionManager Instance { get; private set; }

    [SerializeField] private List<MissionStageData> _stageDataList;
    private NetworkList<int> _missionCount;

    private NetworkVariable<MissionStage> _currenStage = new(MissionStage.Transportation);

    public MissionStage CurrentStage => _currenStage.Value;

    private void Awake()
    {
        SetSingleton();
        Init();
    }       

    private void Init()
    {
        _missionCount = new NetworkList<int>();
    }

    public override void OnNetworkSpawn()
    {
        if(!IsServer)
        {
            return;
        }

        InitMissions();
    }

    public override void OnDestroy()
    {
        if(Instance == this)
        {
            Instance = null;
        }

        base.OnDestroy();
    }
    
    private void InitMissions() // 미션 개수 초기화
    {
        _missionCount.Clear();
               
        for(int i = 0; i < (int)MissionCategory.Count; i++)
        {
            _missionCount.Add(0);
        }
    }

    public int GetCurrentCount(MissionCategory category) // 현재 미션 개수 반환
    {
        int index = (int)category;
        if (index < 0 || index >= _missionCount.Count)
        {
            return 0;
        }

        return _missionCount[index];
    }

    private MissionStageData GetCurrentStageData() // 현재 스테이지 데이터 반환
    {
        foreach(MissionStageData stageData in _stageDataList)
        {
            if(stageData.MStage == _currenStage.Value)
            {
                return stageData;
            }
        }

        return null;
    }

    public void CompleteMission(MissionCategory category) // 미션 성공시 부를 매서드
    {
        if(!IsSpawned || !IsServer)
        {
            return;
        }

        MissionStageData stageData = GetCurrentStageData();

        if(stageData == null)
        {
            return;
        }

        foreach(MissionData missionData in stageData.MissionLists)
        {
            if(missionData.MCategory != category)
            {
                continue;
            }

            int index = (int)category;

            if (_missionCount[index] >= missionData.DefaultRequiredCount)
            {
                return;
            }

            _missionCount[index]++;

            if(CheckStageCompletion())
            {
                AdvanceStage();
            }

            return;
        }
    }

    private bool CheckStageCompletion()
    {
        MissionStageData stagedata = GetCurrentStageData();

        if(stagedata == null)
        {
            return false;
        }

        if(stagedata.MissionLists.Count == 0)
        {
            return false;
        }

        foreach(MissionData missionData in stagedata.MissionLists)
        {
            int currenCount = GetCurrentCount(missionData.MCategory);
            if(currenCount < missionData.DefaultRequiredCount)
            {
                return false;
            }
        }
        
        return true;
    }

    private void AdvanceStage()
    {
        if(CurrentStage == MissionStage.WaitingRescue)
        {
            return;
        }
        
        _currenStage.Value++;
    }

    private float CalculateStageProgress(MissionStageData stageData) // 미션 가중치 계산
    {
        float totalWeight = 0f;
        float completedWeight = 0f;

        foreach (MissionData missionData in stageData.MissionLists)
        {
            int currentCount = GetCurrentCount(missionData.MCategory);

            totalWeight += missionData.DefaultRequiredCount * missionData.Weight;

            completedWeight += currentCount * missionData.Weight;
        }

        if (totalWeight <= 0f) return 0f;

        return completedWeight / totalWeight;
    }

    public float CalculateTotalProgress() // 미션 진행률 Image fillAmount
    {
        float totalWeight = 0f;
        float completedWeight = 0f;

        foreach (MissionStageData stageData in _stageDataList)
        {
            totalWeight += stageData.Weight;

            completedWeight += CalculateStageProgress(stageData) * stageData.Weight;
        }

        if (totalWeight <= 0f) return 0f;

        return Mathf.Clamp01(completedWeight / totalWeight);
    }

    private void SetSingleton()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
    }
}
