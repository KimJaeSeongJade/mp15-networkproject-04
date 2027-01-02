// 임시 테스트 코드 : Multiplayer Play Mode 검증용, 로비 및 코어 구현이 안되어 있어서 검증을 위해 임시로 구현한 테스트 코드, 로비 기능 구현 후 병합 후 삭제
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Host/Client 시작 버튼 처리, 접속한 클라이언트마다 Player 스폰
/// </summary>
public class NetworkTestLauncher : MonoBehaviour
{
    [SerializeField] private NetworkObject _playerPrefab;
    [SerializeField] private float _spawnSpacing = 2f; // 클라이언트별 X 간격
    [SerializeField] private Button _hostButton;
    [SerializeField] private Button _clientButton;
    [SerializeField] private GameObject _launcherCanvas;

    // --- 이벤트 함수 ---
    private void OnEnable()
    {
        _hostButton.onClick.AddListener(HandleHostClicked);
        _clientButton.onClick.AddListener(HandleClientClicked);
    }

    private void OnDisable()
    {
        _hostButton.onClick.RemoveListener(HandleHostClicked);
        _clientButton.onClick.RemoveListener(HandleClientClicked);
    }

    private void OnDestroy()
    {
        // 종료 시 NetworkManager가 먼저 파괴될 수 있음
        if (NetworkManager.Singleton == null) return;

        NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
    }
    // ---------------------

    private void HandleHostClicked()
    {
        NetworkManager networkManager = NetworkManager.Singleton;

        // Host 자신의 접속 콜백도 받도록 시작 전에 구독
        networkManager.OnClientConnectedCallback += HandleClientConnected;
        networkManager.StartHost();
        _launcherCanvas.SetActive(false);
    }

    private void HandleClientClicked()
    {
        NetworkManager.Singleton.StartClient();
        _launcherCanvas.SetActive(false);
    }

    private void HandleClientConnected(ulong clientId)
    {
        Vector3 spawnPosition = transform.position + Vector3.right * (_spawnSpacing * clientId);
        NetworkObject player = Instantiate(_playerPrefab, spawnPosition, Quaternion.identity);
        player.SpawnAsPlayerObject(clientId);
    }
}
