using UnityEngine;
using Unity.Netcode;

public class MissionChecker : NetworkBehaviour
{
    [SerializeField] private MissionCategory _category;

    private NetworkVariable<bool> _isCompleted = new(false);
    public MissionCategory Category => _category;
    public bool IsCompleted => _isCompleted.Value;

    public bool CanInteract()
    {
        if (!IsSpawned || IsCompleted)
        {
            return false;
        }

        return MissionManager.Instance != null && MissionManager.Instance.IsMissionAvailable(_category);
    }

    public void CompletedMission() // 미션 성공시 호출
    {
        if(!IsSpawned || !IsServer)
        {
            return;
        }
        if(IsCompleted)
        {
            return;
        }

        if(MissionManager.Instance.CompleteMission(_category))
        {
            _isCompleted.Value = true;
        }
    } 
}