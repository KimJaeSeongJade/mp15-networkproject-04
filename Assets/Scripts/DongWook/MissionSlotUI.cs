using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionSlotUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _missionNameText;
    [SerializeField] private TextMeshProUGUI _countText;
    [SerializeField] private Image _checkImage;

    private MissionData _missionData;

    public void Init(MissionData missionData)
    {
        _missionData = missionData;

        _missionNameText.text = _missionData.MName;
        _countText.gameObject.SetActive(missionData.MType == MissionType.Count || missionData.DefaultRequiredCount > 1);
    }

    public void Refresh()
    {
        int currentCount = MissionManager.Instance.GetCurrentCount(_missionData.MCategory);
        int requiredCount = _missionData.DefaultRequiredCount;

        _countText.text = $"{currentCount}/{requiredCount}";
        _checkImage.gameObject.SetActive(currentCount >= requiredCount);
    }
}
