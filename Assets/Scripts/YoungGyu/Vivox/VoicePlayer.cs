using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 플레이어 프리팹에 붙인다. 네트워크 방에 들어오면 음성 방에도 자동으로 들어가고, 나가면 함께 나간다.
/// 음성 방 이름은 서버가 정해서 모두에게 알려 주므로 로비 코드에서 따로 넘겨줄 것이 없다.
/// </summary>
public class VoicePlayer : NetworkBehaviour
{
    // 서버에서만 쓴다. 서버가 켜져 있는 동안 같은 이름을 유지한다.
    private static string s_serverRoomId;

    [Tooltip("입과 귀의 위치. Player 프리팹의 CameraOffset을 넣는다. 비우면 자기 자신을 쓴다.")]
    [SerializeField] private Transform _head;

    private readonly NetworkVariable<FixedString64Bytes> _voiceRoom = new NetworkVariable<FixedString64Bytes>();

    private Transform Head => _head != null ? _head : transform;

    // 도메인 리로드를 꺼도 지난 실행의 방 이름이 남지 않게 한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => s_serverRoomId = null;

    // --- 이벤트 함수 ---
    public override void OnNetworkSpawn()
    {
        if (IsServer) _voiceRoom.Value = GetServerRoomId(NetworkManager);
        if (!IsOwner) return;

        if (VoiceChatManager.Instance == null)
        {
            Debug.LogWarning("VoicePlayer : 씬에 VoiceChatManager가 없어 음성 채팅을 쓸 수 없습니다");
            return;
        }

        VoiceChatManager.Instance.SetListener(Head);
        _voiceRoom.OnValueChanged += HandleVoiceRoomChanged;
        if (!_voiceRoom.Value.IsEmpty) JoinVoice(_voiceRoom.Value.ToString());
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;
        _voiceRoom.OnValueChanged -= HandleVoiceRoomChanged;

        VoiceChatManager voice = VoiceChatManager.Instance;
        if (voice == null) return;
        if (voice.Listener == Head) voice.SetListener(null);
        LeaveVoice(voice);
    }
    // ---------------------

    /// <summary>
    /// 죽으면 true, 되살아나면 false로 부른다. 내 플레이어가 아니면 무시하므로,
    /// 모든 컴퓨터에서 불리는 사망 처리(NetworkVariable의 OnValueChanged 등)에서 그대로 불러도 된다.
    /// </summary>
    public async void SetGhost(bool isGhost)
    {
        if (!IsOwner || VoiceChatManager.Instance == null) return;
        try
        {
            await VoiceChatManager.Instance.SetGhostAsync(isGhost);
        }
        catch (Exception e)
        {
            Debug.LogError($"VoicePlayer : 유령 음성 전환 실패 - {e.GetType().Name}: {e.Message}");
        }
    }

    private void HandleVoiceRoomChanged(FixedString64Bytes previous, FixedString64Bytes current)
    {
        if (!current.IsEmpty) JoinVoice(current.ToString());
    }

    private async void JoinVoice(string roomId)
    {
        try
        {
            VoiceChatManager voice = VoiceChatManager.Instance;
            await voice.ConnectAsync($"Player {OwnerClientId}");

            // 접속하는 사이에 게임에서 나갔다면 음성 방에 들어가지 않는다.
            if (this == null || !IsSpawned) return;
            await voice.JoinRoomAsync(roomId);
            Debug.Log("VoicePlayer : 음성 방 입장 완료");
        }
        catch (Exception e)
        {
            Debug.LogError($"VoicePlayer : 음성 방 입장 실패 - {e.GetType().Name}: {e.Message}");
        }
    }

    private static async void LeaveVoice(VoiceChatManager voice)
    {
        try
        {
            await voice.LeaveAsync();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"VoicePlayer : 음성 방 퇴장 실패 - {e.GetType().Name}: {e.Message}");
        }
    }

    private static string GetServerRoomId(NetworkManager manager)
    {
        if (s_serverRoomId == null)
        {
            s_serverRoomId = Guid.NewGuid().ToString("N");
            manager.OnServerStopped += ClearRoomId;
        }
        return s_serverRoomId;

        void ClearRoomId(bool isHost)
        {
            manager.OnServerStopped -= ClearRoomId;
            s_serverRoomId = null;
        }
    }
}
