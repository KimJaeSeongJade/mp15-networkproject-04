using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Unity.Services.Matchmaker.Models;

public class PlayerInfoUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _palyerName;
    [SerializeField] private TextMeshProUGUI _teamText;

    [SerializeField] private Image _healthImage;
    [SerializeField] private Image _OxygenImage;
    [SerializeField] private TextMeshProUGUI _handsText;
    [SerializeField] private TextMeshProUGUI _bagText;
    [SerializeField] private RectTransform _handRT;
    [SerializeField] private RectTransform _bagRT;
    [SerializeField] private Image _handsImage;
    [SerializeField] private Image _bagImage;
    [SerializeField] private Color _handsColor;
    [SerializeField] private Color _bagColor;
    [SerializeField] private float _slotChangeSpeed;

    private bool _ishands = true;

    private void Awake()
    {
        _handsImage.color = _handsColor;
        _bagImage.color = _bagColor;
    }

    private void InitServer()
    {
        //_palyerName.text = ;
        //_teamText.text = ;
    }

    private void BindStatsChanged()
    {
        //플레이어체력.OnValueChanged += HandleHealthChanged;
        //플레이어산소.OnValueChanged += HandleOxygenChanged;
        //플레이어체력.OnValueChanged += HandleHandsChanged;
        //플레이어체력.OnValueChanged += HandleBagChanged;
    }
    
    private void HandleHealthChanged(int previous, int current)
    {
        HealthGage(current);
    }

    private void HandleOxygenChanged(int previous, int current)
    {
        OxygenGage(current);
    }

    private void HandleHandsChanged(ObjectType previous, ObjectType current)
    {
        HandsText(current);
    }
    private void HandleBagChanged(ObjectType previous, ObjectType current)
    {
        BagText(current);
    }

    private void HealthGage(int currentHealth)
    {
        //_healthImage.fillAmount = currentHP / 최대체력;
    }

    private void OxygenGage(int currentOxy)
    {
        //_healthImage.fillAmount = currentOxy / 최대 산소;
    }

    private void HandsText(ObjectType type)
    {
        _handsText.text = type.ToString();
    }

    private void BagText(ObjectType type)
    {
        _bagText.text = type.ToString();
    }
     
    //private void Update() // 테스트용
    //{
    //    if(Input.GetKeyDown(KeyCode.A))
    //    {
    //        HandsSwap();
    //    }
    //}

    public void HandsSwap()
    { 
        if (_ishands)
        {
            HandsSwapDO(_ishands, _handsImage, _bagImage);            
        }

        else
        {
            HandsSwapDO(_ishands, _bagImage, _handsImage);
        }
    }

    private void HandsSwapDO(bool ishands, Image hands, Image bag)
    {
        Vector2 hanspos = _handRT.anchoredPosition;
        Vector2 bagpos = _bagRT.anchoredPosition;

        _ishands = !ishands;

       bag.rectTransform.SetAsLastSibling();
       
       Sequence sequence = DOTween.Sequence();

       sequence.Append(hands.rectTransform.DOAnchorPos(bagpos, _slotChangeSpeed).SetEase(Ease.OutSine))
               .Join(hands.DOColor(_bagColor, _slotChangeSpeed).SetEase(Ease.OutSine))
               .Join(bag.rectTransform.DOAnchorPos(hanspos, _slotChangeSpeed).SetEase(Ease.OutSine))
               .Join(bag.DOColor(_handsColor, _slotChangeSpeed).SetEase(Ease.OutSine));
    }

}
