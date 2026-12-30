using System;
using UnityEngine;

public class GameTimer : MonoBehaviour
{
    private bool _isActive;
    private float _estimatedTime;
    private float _timer;
    private int _timerInt;
    
    // ==================================================
    
    public bool IsActive => _isActive;
    public float EstimatedTime => _estimatedTime;
    public int Timer => _timerInt;
    
    // ==================================================

    public event Action<int> OnTimerChanged;
    
    // ==================================================
    
    private void Update()
    {
        if (!_isActive) return;
        TimeCalculation();
    }
    
    // ==================================================

    /// <summary>
    /// 게임 타이머를 시작한다
    /// </summary>
    /// <param name="seconds">게임 시간</param>
    public void StartTimer(int seconds)
    {
        _timerInt = seconds;
        _timer = 0f;
        _estimatedTime = 0f;
        SetTimerActivate(true);
    }
    
    // ==================================================
    
    private void SetTimerActivate(bool state)
    {
        _isActive = state;
    }

    private void TimeCalculation()
    {
        _estimatedTime += Time.deltaTime;
        _timer += Time.deltaTime;
        if (_timer >= 1) SecondsChanged();
    }

    private void SecondsChanged()
    {
        _timer--;
        _timerInt--;
        OnTimerChanged?.Invoke(_timerInt);
        if (_timerInt <= 0) SetTimerActivate(false);
    }
}
