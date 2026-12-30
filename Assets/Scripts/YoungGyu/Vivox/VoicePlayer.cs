using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 플레이어 프리팹에 붙인다. 내 플레이어의 위치를 거리 음성의 기준으로 등록한다.
/// </summary>
public class VoicePlayer : NetworkBehaviour
{
    [Tooltip("입과 귀의 위치. Player 프리팹의 CameraOffset을 넣는다. 비우면 자기 자신을 쓴다.")]
    [SerializeField] private Transform _head;

    private Transform Head => _head != null ? _head : transform;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;

        if (VoiceChatManager.Instance == null)
        {
            Debug.LogWarning("VoicePlayer : 씬에 VoiceChatManager가 없어 음성 채팅을 쓸 수 없습니다");
            return;
        }
        VoiceChatManager.Instance.SetListener(Head);
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner || VoiceChatManager.Instance == null) return;
        if (VoiceChatManager.Instance.Listener == Head) VoiceChatManager.Instance.SetListener(null);
    }
}
