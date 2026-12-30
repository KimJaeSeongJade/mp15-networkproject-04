using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

public class NetworkStartUI : MonoBehaviour
{
    private const int MAX_CONNECTION = 7;
    private const string CONNECTION_TYPE = "dtls";
    
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _clientButton;
    [SerializeField] private Button _shutdownButton;
    [SerializeField] private TMP_InputField _roomCodeInput;
    [SerializeField] private TextMeshProUGUI _roomCodeText;
    
    private UnityTransport _transport;

    private void OnEnable()
    {
        BindButtonEvents();
    }

    private void Start()
    {
        CacheComponents();
        BindNetworkEvents();
    }

    private void OnDisable()
    {
        UnbindButtonEvents();
    }

    private void OnDestroy()
    {
        UnbindNetworkEvents();
    }

    private void CacheComponents()
    {
        _transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
    }
    
    private void BindButtonEvents()
    {
        _hostButton.onClick.AddListener(OnHostButtonClicked);
        _clientButton.onClick.AddListener(OnClientButtonClicked);
        _shutdownButton.onClick.AddListener(OnShutdownButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _hostButton.onClick.RemoveListener(OnHostButtonClicked);
        _clientButton.onClick.RemoveListener(OnClientButtonClicked);
        _shutdownButton.onClick.RemoveListener(OnShutdownButtonClicked);
    }

    private void BindNetworkEvents()
    {
        NetworkManager.Singleton.OnConnectionEvent += HandleConnectionEvent;
    }

    private void UnbindNetworkEvents()
    {
        if (NetworkManager.Singleton == null) return;
        NetworkManager.Singleton.OnConnectionEvent -= HandleConnectionEvent;
    }

    private async void OnHostButtonClicked()
    {
        try
        {
            await SignInAsync();
            string joinCode = await StartHostWithRelayAsync();
            _roomCodeText.text = joinCode;
            Debug.Log($"NetworkStartUI : 호스트 시작, 참가 코드 {joinCode}");
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"NetworkStartUI : 서비스 초기화 실패 - {e.Message}");
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"NetworkStartUI : 호스트 시작 실패- {e.Message}");
        }
    }

    private async void OnClientButtonClicked()
    {
        string joinCode = _roomCodeInput.text;
        if (string.IsNullOrEmpty(joinCode))
        {
            Debug.LogWarning("NetworkStartUI : 참가 코드를 입력하세요");
            return;
        }

        try
        {
            await SignInAsync();
            await StartClientWithRelayAsync(joinCode);
            Debug.Log($"NetworkStartUI: 클라이언트 시작, 참가 코드 {joinCode}");
        }
        catch (ServicesInitializationException e)
        {
            Debug.LogError($"NetworkStartUI: 서비스 초기화 실패 - {e.Message}");
        }
        catch (RelayServiceException e)
        {
            Debug.LogError($"NetworkStartUI: 방 참가 실패 {e.Reason} - {e.Message}");
        }
        catch (RequestFailedException e)
        {
            Debug.LogError($"NetworkStartUI: 클라이언트 시작 실패 - {e.Message}");
        }
    }

    private void OnShutdownButtonClicked()
    {
        NetworkManager.Singleton.Shutdown();
        _roomCodeText.text = "";
        Debug.Log("NetworkStartUI : 종료");
    }

    private async Task SignInAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"NetworkStartUI: 로그인 완료, PlayerID {AuthenticationService.Instance.PlayerId}");
        }
    }

    private async Task<string> StartHostWithRelayAsync()
    {
        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MAX_CONNECTION);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        
        _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, CONNECTION_TYPE));
        NetworkManager.Singleton.StartHost();
        return joinCode;
    }

    private async Task StartClientWithRelayAsync(string joinCode)
    {
        JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
        
        _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, CONNECTION_TYPE));
        NetworkManager.Singleton.StartClient();
    }

    private void HandleConnectionEvent(NetworkManager networkManager, ConnectionEventData eventData)
    {
        Debug.Log($"NetworkStartUI: {eventData.EventType}, 클라이언트 {eventData.ClientId}");
    }
    
}
