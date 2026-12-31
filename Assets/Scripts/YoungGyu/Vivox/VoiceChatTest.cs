using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Vivox;

/// <summary>
/// 음성 채팅 확인용 임시 화면. 테스트가 끝나면 씬에서 제거한다.
/// 소리를 듣지 못해도 "말하는 중" 표시로 마이크 입력을 확인할 수 있다.
/// </summary>
[RequireComponent(typeof(VoiceChatManager))]
public class VoiceChatTest : MonoBehaviour
{
    // 거리 음성이 닿지 않을 만큼 먼 거리
    private const float FAR_DISTANCE = 100f;

    [SerializeField] private string _displayName = "YoungGyu";
    [SerializeField] private string _roomCode = "TEST";
    [SerializeField] private string _phoneLine = "1";

    private VoiceChatManager _voice;
    private string _status = "대기 중";
    private string _channelInfo = "";
    private bool _isBusy;
    private bool _isFar;

    private void Awake()
    {
        _voice = GetComponent<VoiceChatManager>();
    }

    private void Update()
    {
        // 플레이어가 없는 테스트 씬에서는 카메라 위치를 기준으로 쓴다.
        if (_voice.Listener == null && Camera.main != null) _voice.SetListener(Camera.main.transform);
        _channelInfo = BuildChannelInfo();
    }

    private void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(Vector3.one * Mathf.Max(1f, Screen.height / 540f));
        GUILayout.BeginArea(new Rect(20, 20, 320, 480), GUI.skin.box);

        GUILayout.Label($"상태: {_status}");

        GUI.enabled = !_isBusy && !_voice.IsConnected;
        if (GUILayout.Button("1. Vivox 접속")) Run("접속", () => _voice.ConnectAsync(_displayName));

        GUI.enabled = !_isBusy && _voice.IsConnected;
        if (GUILayout.Button("2. 내 목소리 테스트 (에코)")) Run("에코 입장", _voice.JoinEchoAsync);
        if (GUILayout.Button($"3. 방 입장 ({_roomCode})")) Run("방 입장", () => _voice.JoinRoomAsync(_roomCode));

        GUI.enabled = !_isBusy && _voice.IsInRoom && !_voice.IsGhost;
        if (GUILayout.Button(_voice.IsOnPhone ? "전화 끊기" : $"전화 들기 ({_phoneLine}번)"))
        {
            if (_voice.IsOnPhone) Run("전화 끊기", _voice.StopPhoneAsync);
            else Run("전화 들기", () => _voice.StartPhoneAsync(_phoneLine));
        }
        if (GUILayout.Button(_voice.IsBroadcasting ? "확성기 끄기" : "확성기 켜기"))
        {
            bool isOn = !_voice.IsBroadcasting;
            Run(isOn ? "확성기 켜기" : "확성기 끄기", () => _voice.SetBroadcastAsync(isOn));
        }

        GUI.enabled = !_isBusy && _voice.IsInRoom;
        if (GUILayout.Button(_voice.IsGhost ? "되살아나기" : "유령 되기"))
        {
            bool isGhost = !_voice.IsGhost;
            Run(isGhost ? "유령 되기" : "되살아나기", () => _voice.SetGhostAsync(isGhost));
        }

        GUI.enabled = _voice.IsInRoom && _voice.Listener != null;
        if (GUILayout.Button(_isFar ? "가까이 오기" : "멀리 가기 (" + FAR_DISTANCE + "m)")) ToggleFar();

        GUI.enabled = !_isBusy && _voice.IsConnected;
        if (GUILayout.Button(_voice.IsMuted ? "마이크 켜기" : "마이크 끄기")) _voice.ToggleMute();
        if (GUILayout.Button("나가기")) Run("나가기", _voice.LeaveAsync);

        GUI.enabled = true;
        GUILayout.Label(_channelInfo);
        GUILayout.EndArea();
    }

    private void ToggleFar()
    {
        _isFar = !_isFar;
        _voice.Listener.position += Vector3.right * (_isFar ? FAR_DISTANCE : -FAR_DISTANCE);
    }

    private string BuildChannelInfo()
    {
        if (!_voice.IsConnected) return "";

        IVivoxService service = VivoxService.Instance;
        string info = "";
        foreach (var channel in service.ActiveChannels)
        {
            string speaking = service.TransmittingChannels.Contains(channel.Key) ? " ← 내 목소리가 나가는 곳" : "";
            info += $"[{channel.Key}]{speaking}\n";
            foreach (VivoxParticipant participant in channel.Value)
            {
                info += $"   {participant.DisplayName}{(participant.IsSelf ? " (나)" : "")}{(participant.SpeechDetected ? " (말하는 중)" : "")}\n";
            }
        }
        return info;
    }

    private async void Run(string label, Func<Task> action)
    {
        _isBusy = true;
        _status = $"{label} 중...";
        try
        {
            await action();
            _status = $"{label} 완료";
            Debug.Log($"VoiceChatTest : {label} 완료");
        }
        catch (Exception e)
        {
            _status = $"{label} 실패 (Console 확인)";
            Debug.LogError($"VoiceChatTest : {label} 실패 - {e.GetType().Name}: {e.Message}");
        }
        finally
        {
            _isBusy = false;
        }
    }
}
