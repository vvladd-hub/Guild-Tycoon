using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SpecialContractCardUI : MonoBehaviour
{
    [Header("Тип контракта")]
    [SerializeField] private SpecialContractType contractType;

    [Header("Фон карточки")]
    [SerializeField] private Image cardImage;
    [SerializeField] private Sprite normalCardSprite;
    [SerializeField] private Sprite lockedCardSprite;

    [Header("Состояния карточки")]
    [SerializeField] private GameObject availableState;
    [SerializeField] private GameObject activeState;
    [SerializeField] private GameObject lockedState;

    [Header("Доступный контракт")]
    [SerializeField] private TMP_Text availableDurationText;
    [SerializeField] private TMP_Text availableCostText;

    [Header("Активный контракт")]
    [SerializeField] private TMP_Text remainingTimeText;
    [SerializeField] private Image progressFill;

    [Header("Заблокированный контракт")]
    [SerializeField] private TMP_Text lockedDurationText;
    [SerializeField] private TMP_Text lockedCostText;

    private SpecialContractsUIManager uiManager;


    // ОБНОВЛЕНИЕ КАРТОЧКИ

    public void Refresh(
        SpecialContractManager manager,
        SpecialContractsUIManager owner)
    {
        if (manager == null)
            return;

        uiManager = owner;

        bool isActive =
            manager.ActiveContract == contractType;

        bool isLocked =
            manager.HasActiveContract && !isActive;

        bool isAvailable =
            !manager.HasActiveContract;

        availableState.SetActive(isAvailable);
        activeState.SetActive(isActive);
        lockedState.SetActive(isLocked);


        // Изменение фона карточки.

        cardImage.sprite = isLocked
            ? lockedCardSprite
            : normalCardSprite;


        // Стоимость и продолжительность.

        int cost = manager.GetContractCost(contractType);

        string duration =
            "Время: " + FormatTime(manager.ContractDuration);

        string price = "Цена: " + cost;

        availableDurationText.text = duration;
        availableCostText.text = price;

        lockedDurationText.text = duration;
        lockedCostText.text = price;

        RefreshTimer(manager);
    }


    // ОБНОВЛЕНИЕ ТАЙМЕРА

    public void RefreshTimer(SpecialContractManager manager)
    {
        if (manager == null)
            return;

        if (manager.ActiveContract != contractType)
            return;

        remainingTimeText.text =
            "Осталось: " + FormatTime(manager.RemainingTime);

        progressFill.fillAmount =
            manager.ProgressNormalized;
    }


    // ПОКУПКА КОНТРАКТА

    public void BuyContract()
    {
        if (uiManager == null)
            return;

        uiManager.TryBuyContract(contractType);
    }


    // ФОРМАТИРОВАНИЕ ВРЕМЕНИ

    private string FormatTime(float seconds)
    {
        int totalSeconds =
            Mathf.CeilToInt(Mathf.Max(0f, seconds));

        int minutes = totalSeconds / 60;
        int remainingSeconds = totalSeconds % 60;

        return $"{minutes:00}:{remainingSeconds:00}";
    }
}