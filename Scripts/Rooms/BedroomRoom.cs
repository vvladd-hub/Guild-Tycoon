using UnityEngine;

public class BedroomRoom : MonoBehaviour
{
    [Header("Покупка спальни")]
    [SerializeField] private bool startsPurchased = true;
    [SerializeField, Min(0)] private int purchaseCost = 500;
    [SerializeField] private GameObject lockedIndicator;

    private bool purchased;
    private bool purchaseInProgress;

    public bool StartsPurchased => startsPurchased;
    public bool IsPurchased => startsPurchased || purchased;
    public int PurchaseCost => Mathf.Max(0, purchaseCost);
    public event System.Action PurchaseChanged;

    public bool TryPurchase(EconomyManager economy, out string error)
    {
        error = "";
        if (IsPurchased || purchaseInProgress)
        {
            error = "Комната уже приобретена.";
            return false;
        }

        if (economy == null || !TryGetComponent<RoomUpgradeData>(out var room) || room.Level != 1)
        {
            error = "Покупка недоступна.";
            return false;
        }

        if (economy.Gold < PurchaseCost)
        {
            error = "Недостаточно золота!";
            return false;
        }

        // Все проверки выполняются до списания. Вся операция синхронна.
        purchaseInProgress = true;
        try
        {
            economy.SpendGold(PurchaseCost);
            purchased = true;
            AudioManager.Play(GuildCue.Purchase);
        }
        finally
        {
            purchaseInProgress = false;
        }

        RefreshPurchaseVisual();
        PurchaseChanged?.Invoke();
        return true;
    }

    public void RestorePurchaseState(bool savedPurchased)
    {
        purchased = savedPurchased && !startsPurchased;
        if (!IsPurchased)
            isDirty = false;

        RefreshPurchaseVisual();
        UpdateDirtyIndicator();
        PurchaseChanged?.Invoke();
    }

    private void RefreshPurchaseVisual()
    {
        if (lockedIndicator != null)
            lockedIndicator.SetActive(!IsPurchased);
    }

    [Header("Состояние")]
    [SerializeField] private bool isDirty = false;


    [Header("Заселение")]
    [SerializeField] private bool isOccupied = false;

    [Header("Бонус улучшения спальни")]


    private RoomUpgradeData upgradeData;


    // Проживает ли кто-нибудь в комнате.
    public bool IsOccupied
    {
        get { return isOccupied; }
    }

    // Можно ли заселить нового авантюриста.
    public bool IsAvailable
    {
        get { return IsPurchased && !isOccupied && !isDirty; }
    }


    [Header("Визуальная проверка")]
    [SerializeField] private GameObject dirtyIndicator;

    public bool IsDirty
    {
        get { return isDirty; }
    }

    [Header("Точка заселения")]
    [SerializeField] private Transform arrivalPoint;

    public Transform ArrivalPoint
    {
        get { return arrivalPoint; }
    }

    private void Start()
    {
        upgradeData = GetComponent<RoomUpgradeData>();
        RefreshPurchaseVisual();
        UpdateDirtyIndicator();
    }

    public void SetDirty()
    {
        if (!IsPurchased)
            return;

        isDirty = true;

        UpdateDirtyIndicator();

        Debug.Log("Жилая комната стала грязной.");
    }

    public void SetClean()
    {
        isDirty = false;

        UpdateDirtyIndicator();

        Debug.Log("Жилая комната снова чистая.");
    }


    public bool TryOccupy()
    {
        // Заселиться можно только в чистую
        // и свободную комнату.
        if (!IsAvailable)
            return false;

        isOccupied = true;

        Debug.Log("Авантюрист заселился в жилую комнату.");

        return true;
    }

    public void Release()
    {
        // Освобождаем комнату.
        if (!isOccupied)
            return;

        isOccupied = false;

        // После ухода жильца требуется уборка.
        SetDirty();

        Debug.Log("Авантюрист освободил жилую комнату.");
    }

    public float GetRestTime(float baseTime)
    {
        if (upgradeData == null)
            upgradeData = GetComponent<RoomUpgradeData>();

        if (upgradeData == null)
            return baseTime;

        return upgradeData.GetTimeSeconds(upgradeData.Level);
    }

    [ContextMenu("TEST - Сделать комнату грязной")]
    private void TestSetDirty()
    {
        if (!Application.isPlaying)
            return;

        if (IsOccupied)
        {
            Debug.LogWarning(
                "Нельзя загрязнить занятую комнату."
            );

            return;
        }

        SetDirty();
    }

    [ContextMenu("TEST - Сделать комнату чистой")]
    private void TestSetClean()
    {
        if (!Application.isPlaying)
            return;

        SetClean();
    }

    private void UpdateDirtyIndicator()
    {
        if (dirtyIndicator == null)
            return;

        dirtyIndicator.SetActive(isDirty);
    }
}
