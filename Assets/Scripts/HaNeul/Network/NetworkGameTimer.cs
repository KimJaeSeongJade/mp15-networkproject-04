using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Unity.Netcode;

public class NetworkGameTimer : NetworkBehaviour
{
    private const string GAME_SCENE = "1230_TestGame";
    private const string ROOM_SCENE = "1230_Network";

    [SerializeField] private int _gameTime = 10;
    [SerializeField] private TextMeshProUGUI _timerText;
    [SerializeField] private GameTimer _gameTimer;
    
    private NetworkVariable<int> _remainingTime = new NetworkVariable<int>();

    public override void OnNetworkSpawn()
    {
        BindValueEvents();
        ShowRemainingTime(_remainingTime.Value);
        InitServerTimer();
    }

    public override void OnNetworkDespawn()
    {
        UnbindValueEvents();
        UnbindSceneEvents();
    }

    private void InitServerTimer()
    {
        if (!IsServer) return;
        BindTimer();
        BindSceneEvents();
    }

    private void BindTimer()
    {
        _remainingTime.Value = _gameTime;
        _gameTimer.OnTimerChanged += SetRemainingTime;
    }

    private void UnbindTimer()
    {
        _gameTimer.OnTimerChanged -= SetRemainingTime;
    }

    private void SetRemainingTime(int seconds)
    {
        _remainingTime.Value = seconds;
        if (seconds <= 0)
        {
            UnbindTimer();
            LoadRoom();
        }
    }

    private void BindValueEvents()
    {
        _remainingTime.OnValueChanged += OnRemainingSecondsChanged;
    }

    private void UnbindValueEvents()
    {
        _remainingTime.OnValueChanged -= OnRemainingSecondsChanged;
    }

    private void BindSceneEvents()
    {
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
    }

    private void UnbindSceneEvents()
    {
        if (!IsServer) return;
        if (NetworkManager.SceneManager == null) return;
        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
    }

    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted, List<ulong> clientsTimesOut)
    {
        if (sceneName != GAME_SCENE) return;
        StartTimer();
    }
    
    private void StartTimer()
    {
        _gameTimer.StartTimer(_gameTime);
    }

    private void LoadRoom()
    {
        SceneEventProgressStatus status =
            NetworkManager.SceneManager.LoadScene(ROOM_SCENE, LoadSceneMode.Single);
        Debug.Log($"게임 종료, {ROOM_SCENE} 로드, {status}");
    }

    private void OnRemainingSecondsChanged(int previous, int current)
    {
        ShowRemainingTime(current);
    }

    private void ShowRemainingTime(int seconds)
    {
        _timerText.text = $"{seconds}";
    }
}
