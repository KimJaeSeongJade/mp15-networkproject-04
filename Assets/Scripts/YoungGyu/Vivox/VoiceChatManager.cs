using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Vivox;

/// <summary>
/// 음성 채팅 전체를 담당한다. 씬이 바뀌어도 유지되며 VoiceChatManager.Instance로 접근한다.
///
/// 방 하나에 채널을 네 종류 사용한다.
///  - 근처 채널 : 거리에 따라 들리는 기본 대화
///  - 전체 채널 : 확성기. 모두 듣기만 하다가 확성기를 쓰는 사람만 말한다
///  - 전화 채널 : 같은 번호의 전화기를 든 사람끼리만 들린다
///  - 유령 채널 : 죽은 사람끼리만 들린다. 유령은 산 사람의 말도 듣지만, 산 사람은 유령의 말을 듣지 못한다
/// 듣기는 들어간 채널 모두에서 되고, 말하기는 한 번에 한 채널로만 나간다.
/// </summary>
public class VoiceChatManager : MonoBehaviour
{
    private const float POSITION_INTERVAL = 0.1f;
    private const int JOIN_TIMEOUT_MS = 10000;

    public static VoiceChatManager Instance { get; private set; }

    [Header("거리 음성 - 모든 팀원이 같은 값을 써야 서로 들린다")]
    [SerializeField, Min(1)] private int _audibleDistance = 12;
    [SerializeField, Min(0)] private int _fullVolumeDistance = 2;

    [Header("조작")]
    [SerializeField] private Key _muteKey = Key.V;

    // 입장/퇴장/전환이 겹치지 않도록 한 번에 하나씩 처리한다.
    private readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);

    private Task _connectTask;
    private IVivoxService _service;
    private Transform _listener;
    private float _nextPositionTime;
    private string _roomCode;
    private string _nearChannel;
    private string _broadcastChannel;
    private string _phoneChannel;
    private string _ghostChannel;

    public bool IsConnected => _service != null && _service.IsLoggedIn;
    public bool IsMuted => IsConnected && _service.IsInputDeviceMuted;
    public bool IsInRoom => _nearChannel != null;
    public bool IsOnPhone => _phoneChannel != null;
    public bool IsBroadcasting { get; private set; }
    public bool IsGhost { get; private set; }
    public Transform Listener => _listener;

    /// <summary>마이크 상태가 바뀔 때 호출된다. true면 꺼진 상태. (UI 연결용)</summary>
    public event Action<bool> OnMuteChanged;

    // --- 이벤트 함수 ---
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // 게임 창이 뒤로 가도 음성이 끊기지 않게 한다.
        Application.runInBackground = true;
    }

    private void Update()
    {
        if (!IsInRoom || !IsConnected) return;

        if (Keyboard.current != null && Keyboard.current[_muteKey].wasPressedThisFrame) ToggleMute();
        UpdatePosition();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
    // ---------------------

    /// <summary>Unity 서비스 초기화 → 로그인 → Vivox 접속. 이미 로그인했다면 그대로 사용한다.</summary>
    public Task ConnectAsync(string displayName)
    {
        if (IsConnected) return Task.CompletedTask;

        if (_connectTask == null || _connectTask.IsCompleted)
        {
            _connectTask = ConnectInternalAsync(displayName);
        }
        return _connectTask;
    }

    /// <summary>같은 roomCode로 들어온 사람끼리 대화한다. 로비의 참가 코드를 넘기면 된다.</summary>
    public Task JoinRoomAsync(string roomCode)
    {
        return RunLockedAsync(async () =>
        {
            RequireConnected();
            await LeaveInternalAsync();

            // 참가 코드를 소문자로 입력한 사람도 같은 채널에 들어가도록 맞춘다.
            _roomCode = roomCode.Trim().ToUpperInvariant();
            string near = $"{_roomCode}-near";
            string broadcast = $"{_roomCode}-all";
            try
            {
                var distance = new Channel3DProperties(
                    _audibleDistance,
                    Mathf.Min(_fullVolumeDistance, _audibleDistance),
                    1f,
                    AudioFadeModel.InverseByDistance);

                await _service.JoinPositionalChannelAsync(near, ChatCapability.AudioOnly, distance);
                await WaitForChannelAsync(near);
                _nearChannel = near;

                // 전체 채널에 들어가기 전에 말하기를 근처 채널로 고정해야 목소리가 새지 않는다.
                await ApplyTransmissionAsync();
                await _service.JoinGroupChannelAsync(broadcast, ChatCapability.AudioOnly);
                await WaitForChannelAsync(broadcast);
                _broadcastChannel = broadcast;
                await ApplyTransmissionAsync();
            }
            catch
            {
                await LeaveInternalAsync();
                throw;
            }
        });
    }

    /// <summary>혼자 확인할 때 쓰는 에코 채널. 내 목소리가 되돌아온다.</summary>
    public Task JoinEchoAsync()
    {
        return RunLockedAsync(async () =>
        {
            RequireConnected();
            await LeaveInternalAsync();

            string channel = $"echo-{_service.SignedInPlayerId}";
            await _service.JoinEchoChannelAsync(channel, ChatCapability.AudioOnly);
            await WaitForChannelAsync(channel);
            await _service.SetChannelTransmissionModeAsync(TransmissionMode.Single, channel);
        });
    }

    public Task LeaveAsync() => RunLockedAsync(LeaveInternalAsync);

    /// <summary>전화기를 든다. 같은 lineId의 전화기를 든 사람과 통화한다.</summary>
    public Task StartPhoneAsync(string lineId)
    {
        return RunLockedAsync(async () =>
        {
            RequireRoom();
            RequireAlive();
            string channel = $"{_roomCode}-phone-{lineId}";
            if (_phoneChannel == channel) return;
            await StopPhoneInternalAsync();

            await _service.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
            await WaitForChannelAsync(channel);
            _phoneChannel = channel;
            await ApplyTransmissionAsync();
        });
    }

    public Task StopPhoneAsync() => RunLockedAsync(StopPhoneInternalAsync);

    /// <summary>확성기를 켜거나 끈다. 켜져 있는 동안 방 전체에 들린다.</summary>
    public Task SetBroadcastAsync(bool isOn)
    {
        return RunLockedAsync(async () =>
        {
            if (!IsInRoom && !isOn) return;
            RequireRoom();
            if (isOn) RequireAlive();
            IsBroadcasting = isOn;
            await ApplyTransmissionAsync();
        });
    }

    /// <summary>죽으면 true, 되살아나면 false. 유령은 유령끼리만 말하고 산 사람의 말은 듣기만 한다.</summary>
    public Task SetGhostAsync(bool isGhost)
    {
        return RunLockedAsync(async () =>
        {
            if (!IsInRoom && !isGhost) return;
            RequireRoom();
            if (isGhost) await BecomeGhostInternalAsync();
            else await ReviveInternalAsync();
        });
    }

    /// <summary>내 플레이어의 머리(카메라) 위치. 거리 음성의 기준이 된다.</summary>
    public void SetListener(Transform listener) => _listener = listener;

    public void ToggleMute()
    {
        if (!IsConnected) return;

        bool mute = !_service.IsInputDeviceMuted;
        if (mute) _service.MuteInputDevice();
        else _service.UnmuteInputDevice();
        OnMuteChanged?.Invoke(mute);
    }

    private async Task ConnectInternalAsync(string displayName)
    {
        if (UnityServices.State != ServicesInitializationState.Initialized) //UnityServices의 상태가 준비 상태가 아니면 싱행 된다
        {
            await UnityServices.InitializeAsync(); // UnityServices를 준비를 시작한다 await는 준비가 끝날때까지 기다린다
        }

        if (!AuthenticationService.Instance.IsSignedIn) // 로그인기능 에서 로그인이 안돼있으면
        {
            SeparateVirtualPlayerAccount();
            await AuthenticationService.Instance.SignInAnonymouslyAsync(); // 익명으로 로그인
        }

        _service = VivoxService.Instance;
        await _service.InitializeAsync(); // 음성채팅 기능 준비
        await _service.LoginAsync(new LoginOptions { DisplayName = displayName });
        // 로그인 해라 괄호안에 로그인에 필요한 정보 

        // 토큰이 없으면 Vivox는 예외 없이 끝나므로 직접 확인한다.
        if (!IsConnected) // _service가 비어있지 않고 음성채팅에 로그인이 되어 있지 않으면 실행ㄷ
        {
            throw new InvalidOperationException("Vivox 로그인에 실패했습니다. Unity Cloud 프로젝트 연결을 확인하세요.");
        }
    }

    // Multiplayer Play Mode의 가상 플레이어는 Library/VP/<이름> 폴더에서 실행된다.
    // 같은 PC라도 서로 다른 계정으로 로그인하도록 폴더 이름을 프로필로 쓴다. 빌드에서는 아무 일도 하지 않는다.
    private static void SeparateVirtualPlayerAccount()
    {
#if UNITY_EDITOR
        const string marker = "/Library/VP/";
        int start = Application.dataPath.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0) return;

        string profile = Application.dataPath.Substring(start + marker.Length).Split('/')[0];
        if (profile.Length > 30) profile = profile.Substring(0, 30);
        AuthenticationService.Instance.SwitchProfile(profile);
#endif
    }

    private async Task BecomeGhostInternalAsync()
    {
        if (_ghostChannel != null) return;

        // 채널에 들어가는 동안에도 산 사람에게 목소리가 새지 않도록 말하기부터 끈다.
        IsGhost = true;
        IsBroadcasting = false;
        await ApplyTransmissionAsync();
        await StopPhoneInternalAsync();

        string channel = $"{_roomCode}-ghost";
        await _service.JoinGroupChannelAsync(channel, ChatCapability.AudioOnly);
        await WaitForChannelAsync(channel);
        _ghostChannel = channel;
        await ApplyTransmissionAsync();
    }

    private async Task ReviveInternalAsync()
    {
        if (!IsGhost) return;

        string channel = _ghostChannel;
        IsGhost = false;
        _ghostChannel = null;
        await ApplyTransmissionAsync();
        if (channel != null) await _service.LeaveChannelAsync(channel);
    }

    // 말하기 우선순위 : 유령 > 확성기 > 전화 > 근처
    private Task ApplyTransmissionAsync()
    {
        // 유령 채널에 아직 못 들어갔다면 아무 데도 말하지 않는다.
        if (IsGhost && _ghostChannel == null) return _service.SetChannelTransmissionModeAsync(TransmissionMode.None);

        string target = _nearChannel;
        if (_phoneChannel != null) target = _phoneChannel;
        if (IsBroadcasting && _broadcastChannel != null) target = _broadcastChannel;
        if (IsGhost) target = _ghostChannel;

        return _service.SetChannelTransmissionModeAsync(TransmissionMode.Single, target);
    }

    private async Task StopPhoneInternalAsync()
    {
        if (_phoneChannel == null) return;

        // 말하던 채널에서 먼저 나가면 말하기가 꺼지므로, 근처 채널로 돌린 뒤에 나간다.
        string channel = _phoneChannel;
        _phoneChannel = null;
        await ApplyTransmissionAsync();
        await _service.LeaveChannelAsync(channel);
    }

    private async Task LeaveInternalAsync()
    {
        _nearChannel = null;
        _broadcastChannel = null;
        _phoneChannel = null;
        _ghostChannel = null;
        IsBroadcasting = false;
        IsGhost = false;

        if (IsConnected && _service.ActiveChannels.Count > 0)
        {
            await _service.LeaveAllChannelsAsync();
        }
    }

    private async Task WaitForChannelAsync(string channel)
    {
        int waited = 0;
        while (!_service.ActiveChannels.ContainsKey(channel))
        {
            if (waited >= JOIN_TIMEOUT_MS) throw new TimeoutException($"채널에 들어가지 못했습니다: {channel}");
            await Task.Delay(50);
            waited += 50;
        }
    }

    private void UpdatePosition()
    {
        if (_listener == null || Time.unscaledTime < _nextPositionTime) return;
        _nextPositionTime = Time.unscaledTime + POSITION_INTERVAL;

        if (!_service.ActiveChannels.ContainsKey(_nearChannel)) return;
        _service.Set3DPosition(_listener.position, _listener.position, _listener.forward, _listener.up, _nearChannel);
    }

    private void RequireConnected()
    {
        if (!IsConnected) throw new InvalidOperationException("먼저 ConnectAsync로 Vivox에 접속하세요.");
    }

    private void RequireRoom()
    {
        RequireConnected();
        if (!IsInRoom) throw new InvalidOperationException("먼저 JoinRoomAsync로 방에 들어가세요.");
    }

    private void RequireAlive()
    {
        if (IsGhost) throw new InvalidOperationException("유령은 전화기와 확성기를 쓸 수 없습니다.");
    }

    private async Task RunLockedAsync(Func<Task> action)
    {
        await _lock.WaitAsync();
        try
        {
            await action();
        }
        finally
        {
            _lock.Release();
        }
    }
}
