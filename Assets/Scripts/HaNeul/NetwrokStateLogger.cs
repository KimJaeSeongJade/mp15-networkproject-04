using UnityEngine;
using Unity.Netcode;

public class NetwrokStateLogger : MonoBehaviour
{
    private void Start()
    {
        LogNetworkState();
    }

    private void LogNetworkState()
    {
        NetworkManager manager = NetworkManager.Singleton;
        Debug.Log($"네트워크 상태 : 호스트 : {manager.IsHost}, 서버 : {manager.IsServer}, 클라이언트 : {manager.IsClient}");
    }
}
