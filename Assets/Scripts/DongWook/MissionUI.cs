using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionUI : MonoBehaviour
{
    [SerializeField] private MissionManager _missionManager;

    [SerializeField] private TextMeshProUGUI _stageNameText;
    [SerializeField] private TextMeshProUGUI _progressText;
    [SerializeField] private Image _progressImage;

    [SerializeField] private Transform _missionList;
    [SerializeField] private MissionSlotUI _slotPrefab;

    private List<MissionSlotUI> _slots = new();

    private MissionStage _mStage;
    private bool _isInitialized;

    private void OnEnable()
    {
        BindEvents();
        RefreshUI();
    }

    private void OnDisable()
    {
        UnbindEvents();
    }

    private void BindEvents()
    {
        _missionManager.OnMissionChanged += RefreshUI;
    }

    private void UnbindEvents()
    {
        _missionManager.OnMissionChanged -= RefreshUI;
    }

    private void RefreshUI()
    { 
        if(!_missionManager.IsSpawned)
        {
            return;
        }

        MissionStage currentStage = _missionManager.CurrentStage;

        if (!_isInitialized || _mStage != currentStage)
        {
            CreateMissionSlots();

            _mStage = currentStage;
            _isInitialized = true;
        }

        foreach (MissionSlotUI slot in _slots)
        {
            slot.Refresh();
        }

        RefreshProgress();
    }

    private void CreateMissionSlots()
    {
        ClearMissionSlots();

        MissionStageData stageData = _missionManager.GetCurrentStageData();

        if(stageData == null)
        {
            _stageNameText.text = "탈출 대기 지역 이동";
            return;
        }

        _stageNameText.text = stageData.StageName;

        foreach(MissionData missionData in stageData.MissionLists)
        {
            MissionSlotUI slot = Instantiate(_slotPrefab, _missionList);
            slot.Init(missionData);

            _slots.Add(slot);
        }
    }

    private void ClearMissionSlots()
    {
        foreach(MissionSlotUI slot in _slots)
        {
            slot.gameObject.SetActive(false);
            Destroy(slot.gameObject);
        }

        _slots.Clear();
    }

    private void RefreshProgress()
    {
        float progress = _missionManager.CalculateTotalProgress();

        _progressImage.fillAmount = progress;
        _progressText.text = $"{progress * 100:F0}%";
    }
}
