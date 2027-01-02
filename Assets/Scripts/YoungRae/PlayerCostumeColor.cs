using Unity.Netcode;
using UnityEngine;

/// <summary>
/// 서버가 배정한 색 번호를 동기화해 자식 Renderer 전체의 0번 머티리얼에 팔레트 색 적용
/// Material Property Block을 활용해 복사본을 생성하지 않고 값을 수정 
/// </summary>
public class PlayerCostumeColor : NetworkBehaviour
{
    private static readonly int _baseColorId = Shader.PropertyToID("_BaseColor");

    [SerializeField] private PlayerColorPalette _palette;

    private NetworkVariable<byte> _colorIndex = new NetworkVariable<byte>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private MaterialPropertyBlock _propertyBlock;
    private Renderer[] _renderers;

    // --- 이벤트 함수 ---
    private void Awake()
    {
        _propertyBlock = new MaterialPropertyBlock();
        _renderers = GetComponentsInChildren<Renderer>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            _colorIndex.Value = FindUnusedColorIndex();
        }
        _colorIndex.OnValueChanged += HandleColorIndexChanged;
        ApplyColor(_colorIndex.Value);
    }

    public override void OnNetworkDespawn()
    {
        _colorIndex.OnValueChanged -= HandleColorIndexChanged;
    }
    // ---------------------

    private void HandleColorIndexChanged(byte previousIndex, byte currentIndex)
    {
        ApplyColor(currentIndex);
    }

    private void ApplyColor(byte index)
    {
        _propertyBlock.SetColor(_baseColorId, _palette.GetColor(index));
        // 0번 = Color 머티리얼만 변경
        foreach (Renderer partRenderer in _renderers)
        {
            partRenderer.SetPropertyBlock(_propertyBlock, 0);
        }
    }

    private byte FindUnusedColorIndex()
    {
        for (int i = 0; i < _palette.Count; i++)
        {
            bool isUsed = false;
            // 서버만 호출하므로 서버 전용 접속자 목록 사용
            foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
            {
                // 아직 PlayerObject가 없거나 이 컴포넌트가 없는 접속자는 제외
                if (client.PlayerObject == null || !client.PlayerObject.TryGetComponent(out PlayerCostumeColor player)) continue;
                // 색 배정 전이라 기본값 0인 자신/스폰 전 인스턴스는 0번 사용자로 보지 않음
                if (player == this || !player.IsSpawned) continue;

                if (player._colorIndex.Value == i)
                {
                    isUsed = true;
                    break;
                }
            }
            // i번째 안 썼으면
            if (!isUsed)
            {
                return (byte)i; // 안 쓰인 첫 번호 반환 
            }
        }
        return 0;   // 빈 번호 없으면 그냥 0번(빨간색)으로
    }
}
