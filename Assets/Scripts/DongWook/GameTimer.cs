using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameTimer : NetworkBehaviour
{
    [SerializeField] private string _gameSceneName;
    [SerializeField] private string _resultSceneName;
    [SerializeField] private TextMeshProUGUI _timer;
    [SerializeField] private int _time;

    private NetworkVariable<int> _remainingTime = new(0);
    private Coroutine _CountDown;

    private void Start()
    {
        StartCountdown();
    }

    public override void OnNetworkSpawn()
    {
        BindValueEvents();
        InitServer();
        ShowTimer(_remainingTime.Value);
    }

    public override void OnNetworkDespawn()
    {
        StopCountdown();
        UnbindValueEvents();
        UnbindSceneEvents();
    }

    private void BindValueEvents()
    {
        _remainingTime.OnValueChanged += OnTimeChanged;
    }

    private void UnbindValueEvents()
    {
        _remainingTime.OnValueChanged -= OnTimeChanged;
    }

    private void InitServer()
    {
        if (!IsServer)
        {
            return;
        }

        _remainingTime.Value = _time;
        BindSceneEvents();
    }

    private void BindSceneEvents()
    {
        NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
    }

    private void UnbindSceneEvents()
    {
        if (!IsServer)
        {
            return;
        }
        if (NetworkManager.SceneManager == null)
        {
            return;
        }

        NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
    }

    private void HandleLoadEventCompleted(string sceneName, LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if (sceneName != _gameSceneName)
        {
            return;
        }

        StartCountdown();
    }

    private void StartCountdown()
    {
        if(_CountDown != null)
        {
            return;
        }

        _CountDown = StartCoroutine(TimerCountDown());
    }

    private void StopCountdown()
    {
        if(_CountDown == null)
        {
            return;
        }
        StopCoroutine(_CountDown);
        _CountDown = null;
    }

    private IEnumerator TimerCountDown()
    {
        WaitForSeconds wait = new(1f);
        while (_remainingTime.Value > 0)
        {
            yield return wait;
            _remainingTime.Value--;
        }

        _CountDown = null;
        LoadResultScene();
    }

    private void OnTimeChanged(int previous, int current)
    {
        ShowTimer(current);
    }

    private void ShowTimer(float time)
    {
        _timer.text = $"{time / 60} : {time % 60}";
    }

    private void LoadResultScene()
    {
        SceneEventProgressStatus status = NetworkManager.SceneManager.LoadScene(_resultSceneName, LoadSceneMode.Single);
        if(status == SceneEventProgressStatus.Started)
        {
            return;
        }

        Debug.LogWarning($"GameTimer : 결과 씬 로드 실패 - {status}");
    }
}
