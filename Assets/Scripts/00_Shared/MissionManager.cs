using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;


public class MissionManager : NetworkBehaviour
{
    public static MissionManager Instance { get; private set; }

    public List<IMissionBase> _missionList = new();
    private NetworkVariable<MissionStage> _currenStage = new(MissionStage.ItemFarming);

    public MissionStage CurrentStage => _currenStage.Value;

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            return;
        }

        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if(!IsServer)
        {
            return;
        }
    }

    public override void OnDestroy()
    {
        if(Instance == this)
        {
            Instance = null;
        }

        base.OnDestroy();
    }

    public void Subcribe(IMissionBase mission)
    {
        _missionList.Add(mission);
    }
}
