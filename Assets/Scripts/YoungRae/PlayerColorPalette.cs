using UnityEngine;

/// <summary>
/// 플레이어 개별 색 목록 SO 색은 빨/주/노/초/파/보/흰/검
/// </summary>
[CreateAssetMenu(fileName = "PlayerColors", menuName = "Player/Set Color")]
public class PlayerColorPalette : ScriptableObject
{
    private const int DEFAULT_COLOR_COUNT = 8;

    [SerializeField] private Color[] _colors = new Color[DEFAULT_COLOR_COUNT];

    public int Count => _colors.Length;

    /// <summary>번호에 해당하는 색 반환</summary>
    public Color GetColor(int index) => _colors[index];
}
