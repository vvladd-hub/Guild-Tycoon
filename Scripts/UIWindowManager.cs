using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIWindowManager : MonoBehaviour
{
    [Header("Игровые окна")]
    [SerializeField] private GameObject settingsWindow;

    [SerializeField] private GameObject reportWindow;

    [Header("Окна комнат")]
    [SerializeField] private GameObject roomUpgradeWindow;
    [SerializeField] private GameObject roomPersonnelWindow;

    [Header("Интерфейс персонала")]
    [SerializeField] private GameObject personnelTab;
    [SerializeField] private TMP_Text staffNameText;
    [SerializeField] private Image staffAvatarImage;
    [SerializeField] private Image staffProfessionIconImage;

    [Header("Информация выбранной комнаты")]
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private Image roomAvatarImage;

    [Header("Показатели улучшения комнаты")]
    [SerializeField] private TMP_Text roomLevelText;
    [SerializeField] private TMP_Text roomProgressText;
    [SerializeField] private TMP_Text roomUpgradeCostText;
    [SerializeField] private Image roomProgressFill;

    [Header("Покупка улучшений")]
    [SerializeField] private EconomyManager economyManager;
    [SerializeField] private Button upgradeButton;

    [Header("Покупка жилой комнаты")]
    [SerializeField] private Button bedroomPurchaseButton;
    [SerializeField] private TMP_Text bedroomPurchaseCostText;
    [SerializeField] private TMP_Text bedroomPurchaseFeedbackText;
    [SerializeField] private GameObject roomProgressBackground;

    [Header("Характеристики комнаты")]
    [SerializeField] private TMP_Text roomMainStatText;
    [SerializeField] private TMP_Text roomTimeBonusText;

    [Header("Иконки характеристик")]
    [SerializeField] private Image incomeIcon;
    [SerializeField] private Image timeIcon;

    private bool statPositionsSaved;
    private Vector2 originalTimeTextPosition;
    private Vector2 originalTimeIconPosition;

    [Header("Характеристики персонала")]

    [SerializeField] private TMP_Text staffCountText;
    [SerializeField] private TMP_Text staffSalaryText;
    [SerializeField] private TMP_Text staffTotalSalaryText;
    [SerializeField] private TMP_Text staffHireCostText;
    [SerializeField] private Image[] staffSlots;
    [SerializeField] private Sprite staffOccupiedSprite;
    [SerializeField] private Sprite staffEmptySprite;
    [SerializeField] private Button hireStaffButton;
    [SerializeField] private TMP_Text hireStaffErrorText;

    private RoomUpgradeData selectedRoom;
    private RoomPersonnel observedPersonnel;
    private BedroomRoom observedBedroom;

    private RoomPersonnel SelectedPersonnel =>
        selectedRoom != null && selectedRoom.HasPersonnel
            ? observedPersonnel
            : null;

    private void Start()
    {
        // При запуске оба окна закрыты.
        if (settingsWindow != null)
            settingsWindow.SetActive(false);

        if (reportWindow != null)
            reportWindow.SetActive(false);

        if (roomUpgradeWindow != null)
            roomUpgradeWindow.SetActive(false);

        if (roomPersonnelWindow != null)
            roomPersonnelWindow.SetActive(false);

    }


    [Header("Обратная связь")]
    [SerializeField] private CanvasGroup worldShade;
    [SerializeField] private RoomSelectionHighlight highlight;
    [SerializeField] private GameObject resetConfirmation;
    [SerializeField] private TMP_Text resourceNotice;
    private GameObject currentWindow;
    private CanvasGroup dialogParent;
    private GameObject dialog;
    private bool shadeWorld;
    private float noticeUntil;

    private void Awake()
    {
        if (!worldShade)
            return;

        foreach (var button in GetComponentsInChildren<Button>(true))
        {
            if (button.transition == Selectable.Transition.ColorTint)
            {
                var colors = button.colors;
                colors.pressedColor = colors.normalColor;
                button.colors = colors;
            }
            button.gameObject.AddComponent<GuildButtonPress>();
            button.onClick.AddListener(() => AudioManager.Play(GuildCue.Button));
        }
    }

    private void Update()
    {
        if (currentWindow != null && !currentWindow.activeSelf)
            CloseWindow(currentWindow);
        if (dialog && !dialog.activeSelf)
            CloseDialog();
        if (worldShade)
            worldShade.alpha = Mathf.MoveTowards(worldShade.alpha, shadeWorld ? 0.4f : 0f,
                Time.unscaledDeltaTime * 2f);
        if (resourceNotice && Time.unscaledTime >= noticeUntil && resourceNotice.transform.parent.gameObject.activeSelf)
            resourceNotice.transform.parent.gameObject.SetActive(false);
    }

    public bool ShowResourceNotice(string message)
    {
        if (!resourceNotice || (!message.StartsWith("Недостаточно золота") &&
                                !message.StartsWith("Недостаточно кристаллов")))
            return false;

        AudioManager.Play(GuildCue.Notice);
        resourceNotice.text = message;
        resourceNotice.transform.parent.gameObject.SetActive(true);
        noticeUntil = Time.unscaledTime + 2.5f;
        return true;
    }

    private bool IsRoom(GameObject window) =>
        window == roomUpgradeWindow || window == roomPersonnelWindow;

    public void OpenWindow(GameObject window, bool dim = false)
    {
        if (!window)
            return;
        CloseDialog();
        if (currentWindow && currentWindow != window)
        {
            if (IsRoom(currentWindow) && IsRoom(window))
                currentWindow.SetActive(false);
            else
                CloseWindow(currentWindow);
        }
        if (window != currentWindow || !window.activeSelf)
            AudioManager.Play(GuildCue.Open);
        currentWindow = window;
        shadeWorld = dim;
        window.SetActive(true);
    }

    public void CloseWindow(GameObject window)
    {
        if (!window)
            return;
        if (window == currentWindow || window.activeSelf)
            AudioManager.Play(GuildCue.Close);
        if (window == settingsWindow && resetConfirmation)
            resetConfirmation.SetActive(false);
        if (window == currentWindow)
        {
            CloseDialog();
            currentWindow = null;
            shadeWorld = false;
            if (resourceNotice)
                resourceNotice.transform.parent.gameObject.SetActive(false);
            if (IsRoom(window))
            {
                UnsubscribeRoom();
                selectedRoom = null;
                if (highlight) highlight.Hide();
            }
        }
        window.SetActive(false);
    }

    public void OpenDialog(GameObject parent, GameObject confirmation)
    {
        OpenWindow(parent, true);
        dialogParent = parent.GetComponent<CanvasGroup>();
        if (!dialogParent)
            dialogParent = parent.AddComponent<CanvasGroup>();
        // Сохраняем вид одного свитка и связь с родительским списком.
        dialogParent.alpha = 0f;
        dialogParent.blocksRaycasts = false;
        dialogParent.interactable = false;
        dialog = confirmation;
        dialog.SetActive(true);
        AudioManager.Play(GuildCue.Open);
    }

    private void CloseDialog()
    {
        if (dialog)
        {
            dialog.SetActive(false);
            AudioManager.Play(GuildCue.Close);
        }
        dialog = null;
        if (!dialogParent) return;
        dialogParent.alpha = 1f;
        dialogParent.blocksRaycasts = true;
        dialogParent.interactable = true;
        dialogParent = null;
    }

    public void OpenSettings() => OpenWindow(settingsWindow);
    public void CloseSettings() => CloseWindow(settingsWindow);
    public void OpenReport() => OpenWindow(reportWindow);
    public void CloseReport() => OpenSettings();


    public void OpenSelectedRoom(string roomName, Sprite avatar)
    {
        if (roomNameText != null)
            roomNameText.text = roomName;

        if (roomAvatarImage != null && avatar != null)
            roomAvatarImage.sprite = avatar;

        OpenRoomUpgrade();
    }

    // Открываем обзор комнаты.
    public void OpenRoomUpgrade() => OpenWindow(roomUpgradeWindow);
    public void OpenPersonnel()
    {
        if (selectedRoom == null ||
            !selectedRoom.HasPersonnel)
        {
            return;
        }

        if (staffNameText != null)
        {
            staffNameText.text = selectedRoom.StaffName;
        }

        if (staffAvatarImage != null)
        {
            Sprite avatar = selectedRoom.StaffAvatar;

            if (avatar == null && roomAvatarImage != null)
                avatar = roomAvatarImage.sprite;

            staffAvatarImage.sprite = avatar;
            staffAvatarImage.enabled = avatar != null;
        }

        if (staffProfessionIconImage != null)
        {
            staffProfessionIconImage.sprite =
                selectedRoom.StaffProfessionIcon;

            staffProfessionIconImage.enabled =
                selectedRoom.StaffProfessionIcon != null;
        }

        OpenWindow(roomPersonnelWindow);
        if (hireStaffErrorText != null)
            hireStaffErrorText.text = "";

        RefreshPersonnelUI();
    }

    // Закрываем интерфейсы комнат.
    public void CloseRoomWindows()
    {
        CloseWindow(roomUpgradeWindow);
        CloseWindow(roomPersonnelWindow);
    }

    public void ShowRoomData(RoomUpgradeData room)
    {
        UnsubscribeRoom();
        if (highlight && IsRoom(currentWindow))
            highlight.Show(room);
        selectedRoom = room;
        observedBedroom = room != null ? room.GetComponent<BedroomRoom>() : null;
        if (observedBedroom != null)
            observedBedroom.PurchaseChanged += RefreshBedroomPurchase;
        observedPersonnel = room != null ? room.GetComponent<RoomPersonnel>() : null;
        if (observedPersonnel != null)
            observedPersonnel.PersonnelChanged += RefreshPersonnelAvailability;

        bool locked = observedBedroom != null && !observedBedroom.IsPurchased;
        UpdateStatVisibility(locked ? null : room);
        RefreshPersonnelAvailability();

        if (upgradeButton != null)
            upgradeButton.gameObject.SetActive(!locked);
        if (roomProgressBackground != null)
            roomProgressBackground.SetActive(!locked);
        if (bedroomPurchaseButton != null)
            bedroomPurchaseButton.gameObject.SetActive(locked);
        if (bedroomPurchaseFeedbackText != null)
            bedroomPurchaseFeedbackText.gameObject.SetActive(locked);

        if (locked)
        {
            if (roomLevelText != null)
                roomLevelText.text = "Закрыта";
            if (bedroomPurchaseCostText != null)
                bedroomPurchaseCostText.text = observedBedroom.PurchaseCost.ToString();
            if (bedroomPurchaseFeedbackText != null)
                bedroomPurchaseFeedbackText.text = "Откройте спальню\nдля нового жильца";
            return;
        }

        if (room == null)
        {
            if (roomLevelText != null)
                roomLevelText.text = "ур. —";

            if (roomProgressText != null)
                roomProgressText.text = "—/—";

            if (roomProgressFill != null)
                roomProgressFill.fillAmount = 0f;

            if (roomUpgradeCostText != null)
                roomUpgradeCostText.text = "—";

            if (upgradeButton != null)
                upgradeButton.interactable = false;

            return;
        }


        if (roomLevelText != null)
            roomLevelText.text = "ур. " + room.Level;

        room.GetVisualProgress(
            out float visualFill,
            out string visualText
        );

        if (roomProgressText != null)
            roomProgressText.text = visualText;

        if (roomProgressFill != null)
            roomProgressFill.fillAmount = visualFill;


        if (roomUpgradeCostText != null)
        {
            roomUpgradeCostText.text = room.IsMaxLevel
                ? "MAX"
                : room.NextUpgradeCost.ToString();
        }

        if (upgradeButton != null)
            upgradeButton.interactable = !room.IsMaxLevel;

        int currentLevel = room.Level;
        int nextLevel = Mathf.Min(currentLevel + 1, room.MaxLevel);

        // Доход комнаты
        if (roomMainStatText != null)
        {
            int currentIncome = room.GetIncomePerDay(currentLevel);
            int nextIncome = room.GetIncomePerDay(nextLevel);

            roomMainStatText.text = room.IsMaxLevel
                ? $"{currentIncome}/день (MAX)"
                : $"{currentIncome}/день → <color=#329A45>{nextIncome}/день</color>";
        }

        // Время комнаты

        if (roomTimeBonusText != null)
        {
            TrainingRoom training =
                room.GetComponent<TrainingRoom>();

            if (training != null)
            {
                // Пример: задание "Логово монстров", 50 секунд.
                const float missionDuration = 50f;

                float currentTime = missionDuration *
                    (1f - training.GetMissionTimeReduction(currentLevel));

                float nextTime = missionDuration *
                    (1f - training.GetMissionTimeReduction(nextLevel));

                roomTimeBonusText.text = room.IsMaxLevel
                    ? $"{currentTime:0.#} сек (MAX)"
                    : $"{currentTime:0.#} сек → <color=#329A45>{nextTime:0.#} сек</color>";
            }
            else
            {
                float currentTime = room.GetTimeSeconds(currentLevel);
                float nextTime = room.GetTimeSeconds(nextLevel);

                roomTimeBonusText.text = room.IsMaxLevel
                    ? $"{currentTime:0.##} сек (MAX)"
                    : $"{currentTime:0.##} сек → <color=#329A45>{nextTime:0.##} сек</color>";
            }
        }
    }

    private void RefreshPersonnelAvailability()
    {
        bool available = selectedRoom != null && selectedRoom.HasPersonnel;

        if (personnelTab != null)
            personnelTab.SetActive(available);

        if (roomPersonnelWindow != null && roomPersonnelWindow.activeSelf)
        {
            RefreshPersonnelUI();

            if (!available)
                OpenRoomUpgrade();
        }
    }

    private void OnDestroy() => UnsubscribeRoom();

    private void UnsubscribeRoom()
    {
        if (observedPersonnel != null)
            observedPersonnel.PersonnelChanged -= RefreshPersonnelAvailability;
        if (observedBedroom != null)
            observedBedroom.PurchaseChanged -= RefreshBedroomPurchase;
        observedBedroom = null;
        observedPersonnel = null;
    }

    private void RefreshBedroomPurchase()
    {
        ShowRoomData(selectedRoom);
    }

    public void TryPurchaseSelectedBedroom()
    {
        if (observedBedroom == null || observedBedroom.IsPurchased)
            return;

        if (!observedBedroom.TryPurchase(economyManager, out string error))
        {
            if (ShowResourceNotice(error))
                return;
            if (bedroomPurchaseFeedbackText)
                bedroomPurchaseFeedbackText.text = error;
        }
    }

    public void TryUpgradeSelectedRoom()
    {
        if (selectedRoom == null)
        {
            Debug.LogWarning("Комната не выбрана.");
            return;
        }

        if (economyManager == null)
        {
            Debug.LogWarning("EconomyManager не назначен.");
            return;
        }

        if (selectedRoom.IsMaxLevel)
            return;

        int cost = selectedRoom.NextUpgradeCost;

        if (economyManager.Gold < cost)
        {
            ShowResourceNotice("Недостаточно золота!");
            return;
        }

        if (!selectedRoom.IncreaseLevel())
            return;

        economyManager.SpendGold(cost);
        AudioManager.Play(GuildCue.Upgrade);

        if (PlayerTaskManager.Instance != null)
        {
            PlayerTaskManager.Instance.ReportProgress(
                PlayerTaskType.UpgradeRooms,
                1
            );
        }

        ShowRoomData(selectedRoom);

        Debug.Log(
            "Комната улучшена до уровня " +
            selectedRoom.Level
        );
    }

    private void UpdateStatVisibility(RoomUpgradeData room)
    {
        bool showIncome = room != null && room.ShowIncome;
        bool showTime = room != null && room.ShowTime;

        // Запоминаем исходные позиции элементов.
        if (!statPositionsSaved)
        {
            if (roomTimeBonusText != null)
                originalTimeTextPosition =
                    roomTimeBonusText.rectTransform.anchoredPosition;

            if (timeIcon != null)
                originalTimeIconPosition =
                    timeIcon.rectTransform.anchoredPosition;

            statPositionsSaved = true;
        }

        // Строка дохода.
        if (roomMainStatText != null)
            roomMainStatText.gameObject.SetActive(showIncome);

        if (incomeIcon != null)
            incomeIcon.gameObject.SetActive(showIncome);

        // Строка времени.
        if (roomTimeBonusText != null)
        {
            RectTransform rect =
                roomTimeBonusText.rectTransform;

            rect.anchoredPosition = originalTimeTextPosition;

            // Когда есть только время, центрируем строку.
            if (showTime && !showIncome &&
                roomMainStatText != null)
            {
                float centerY =
                    (originalTimeTextPosition.y +
                    roomMainStatText.rectTransform.anchoredPosition.y) / 2f;

                rect.anchoredPosition = new Vector2(
                    originalTimeTextPosition.x,
                    centerY
                );
            }

            roomTimeBonusText.gameObject.SetActive(showTime);
        }

        if (timeIcon != null)
        {
            RectTransform rect = timeIcon.rectTransform;
            rect.anchoredPosition = originalTimeIconPosition;

            if (showTime && !showIncome && incomeIcon != null)
            {
                float centerY =
                    (originalTimeIconPosition.y +
                    incomeIcon.rectTransform.anchoredPosition.y) / 2f;

                rect.anchoredPosition = new Vector2(
                    originalTimeIconPosition.x,
                    centerY
                );
            }

            timeIcon.gameObject.SetActive(showTime);
        }
    }


    private void RefreshPersonnelUI()
    {
        RoomPersonnel personnel = SelectedPersonnel;

        if (personnel == null)
        {
            if (staffCountText != null)
                staffCountText.text = "—/—";

            if (staffSalaryText != null)
                staffSalaryText.text = "—";

            if (staffTotalSalaryText != null)
                staffTotalSalaryText.text = "—";

            if (staffHireCostText != null)
                staffHireCostText.text = "—";

            RefreshStaffSlots(null);

            if (hireStaffButton != null)
                hireStaffButton.interactable = false;

            return;
        }

        // Количество сотрудников.
        if (staffCountText != null)
        {
            staffCountText.text =
                $"Нанято: {personnel.HiredStaff}/{personnel.MaxStaff}";
        }

        // Зарплата одного сотрудника.
        if (staffSalaryText != null)
        {
            staffSalaryText.text =
                $"Зарплата: {personnel.SalaryPerDay}/день";
        }

        // Общая зарплата сотрудников.
        if (staffTotalSalaryText != null)
        {
            staffTotalSalaryText.text =
                $"Всего: {personnel.TotalSalary}/день";
        }

        // Обновление слотов сотрудников.
        RefreshStaffSlots(personnel);

        // Стоимость найма.
        if (staffHireCostText != null)
        {
            staffHireCostText.text =
                personnel.IsFull
                    ? "MAX"
                    : personnel.HireCost.ToString();
        }

        // Доступность кнопки найма.
        if (hireStaffButton != null)
        {
            hireStaffButton.interactable =
                !personnel.IsFull;
        }
    }

    private void RefreshStaffSlots(RoomPersonnel personnel)
    {
        if (staffSlots == null)
            return;

        for (int i = 0; i < staffSlots.Length; i++)
        {
            Image slot = staffSlots[i];

            if (slot == null)
                continue;

            bool hasPersonnel = personnel != null;
            bool unlocked = hasPersonnel && i < personnel.MaxStaff;
            bool hired = hasPersonnel && i < personnel.HiredStaff;

            // Если слот не нужен для этой должности — полностью скрываем
            slot.gameObject.SetActive(unlocked);

            if (!unlocked)
                continue;

            Sprite slotSprite = hired
                ? staffOccupiedSprite
                : staffEmptySprite;

            if (slotSprite != null)
                slot.sprite = slotSprite;

            slot.color = Color.white;
        }
    }

    public void TryHireSelectedStaff()
    {
        if (hireStaffErrorText != null)
            hireStaffErrorText.text = "";

        RoomPersonnel personnel = SelectedPersonnel;

        if (personnel == null)
            return;

        if (!personnel.TryHire(
            economyManager,
            out string error))
        {
            if (ShowResourceNotice(error))
                return;
            Debug.LogWarning(error);

            if (hireStaffErrorText != null)
                hireStaffErrorText.text = error;

            return;
        }

        RefreshPersonnelUI();
    }

}
