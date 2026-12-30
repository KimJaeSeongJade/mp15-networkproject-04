using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Netcode;

public class NetworkStartGameUI : MonoBehaviour
{
    private const string GAME_SCENE = "1230_TestGame";

    [SerializeField] private Button _startButton;

    private void OnEnable()
    {
        BindButtonEvents();
    }

    private void OnDisable()
    {
        UnbindButtonEvents();
    }

    private void BindButtonEvents()
    {
        _startButton.onClick.AddListener(OnStartButtonClicked);
    }

    private void UnbindButtonEvents()
    {
        _startButton.onClick.RemoveListener(OnStartButtonClicked);
    }

    private void OnStartButtonClicked()
    {
        if (!NetworkManager.Singleton.IsServer)
        {
            Debug.Log("방장만 게임을 시작할 수 있습니다");
            return;
        }

        SceneEventProgressStatus status =
            NetworkManager.Singleton.SceneManager.LoadScene(GAME_SCENE, LoadSceneMode.Single);
        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogWarning($"StartBattleUI : {GAME_SCENE} 로드 실패 {status}");
            return;
        }
        Debug.Log($"{GAME_SCENE} 로드 시작");
    }
}
