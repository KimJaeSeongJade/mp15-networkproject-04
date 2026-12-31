using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>
/// 전화기와 확성기 오브젝트에 붙인다. 상호작용 코드에서 Use()와 StopUse()를 부르면 된다.
/// 사용 중에 멀어지면 자동으로 끊긴다.
/// </summary>
public class VoiceDevice : MonoBehaviour
{
    private enum DeviceType { Phone, Loudspeaker }

    [SerializeField] private DeviceType _type = DeviceType.Phone;
    [Tooltip("전화기 전용. 번호가 같은 전화기끼리 연결된다. 영문과 숫자만 사용한다.")]
    [SerializeField] private string _lineId = "1";
    [SerializeField] private float _maxDistance = 3f;

    public bool IsUsing { get; private set; }

    private void Update()
    {
        if (!IsUsing || VoiceChatManager.Instance == null) return;

        Transform user = VoiceChatManager.Instance.Listener;
        if (user != null && Vector3.Distance(user.position, transform.position) > _maxDistance) StopUse();
    }

    private void OnDisable() => StopUse();

    public void Use()
    {
        VoiceChatManager voice = VoiceChatManager.Instance;
        if (IsUsing || voice == null || !voice.IsInRoom || voice.IsGhost) return;

        IsUsing = true;
        Run(_type == DeviceType.Phone ? voice.StartPhoneAsync(_lineId) : voice.SetBroadcastAsync(true));
    }

    public void StopUse()
    {
        if (!IsUsing) return;
        IsUsing = false;

        VoiceChatManager voice = VoiceChatManager.Instance;
        if (voice == null) return;
        Run(_type == DeviceType.Phone ? voice.StopPhoneAsync() : voice.SetBroadcastAsync(false));
    }

    private async void Run(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception e)
        {
            IsUsing = false;
            Debug.LogError($"VoiceDevice : {_type} 처리 실패 - {e.GetType().Name}: {e.Message}");
        }
    }
}
