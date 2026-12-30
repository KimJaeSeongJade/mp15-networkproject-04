using System;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;

public class NetworkLogin : MonoBehaviour
{
    private async void Start()
    {
        try
        {
            await UnityServices.InitializeAsync();
            Debug.Log($"NetworkLogin : 초기화 상태 {UnityServices.State}");
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"NetworkLogin : 로그인 완료, PlayerID : {AuthenticationService.Instance.PlayerId}");
        }
        catch (Exception e)
        {
            Debug.Log($"NetworkLogin : 로그인 실패 {e.GetType().Name}: {e.Message}");
        }
    }
}
