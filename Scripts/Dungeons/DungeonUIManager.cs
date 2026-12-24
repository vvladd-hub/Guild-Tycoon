
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DungeonUIManager : MonoBehaviour
{
    [Header("Окна данжей")]
    [SerializeField] private GameObject dungeonListWindow;
    [SerializeField] private GameObject raidConfirmationWindow;

    [Header("Информация выбранного данжа")]
    [SerializeField] private TMP_Text raidDungeonNameText;
    [SerializeField] private Image raidAvatar;

    [Header("Характеристики рейда")]
    [SerializeField] private Image raidProgressFill;
    [SerializeField] private TMP_Text raidProgressText;
    [SerializeField] private TMP_Text raidAdventurersText;
    [SerializeField] private TMP_Text raidTimeText;
    [SerializeField] private TMP_Text adventurersWarningText;
    [SerializeField] private TMP_Text rewardAmountText;

    [Header("Активный рейд")]
    [SerializeField] private Sprite activeProgressSprite;
    [SerializeField] private Button sendRaidButton;
    [SerializeField] private TMP_Text sendRaidButtonText;
    [SerializeField] private GameObject crystalCostRow;
    [SerializeField] private TMP_Text crystalCostText;
    [SerializeField] private TMP_Text raidErrorText;
    [SerializeField] private float activeButtonTextOffsetY = 11f;

    [Header("Менеджер рейдов")]
    [SerializeField] private DungeonRaidManager raidManager;

    private DungeonCardUI selectedDungeon;

    private Sprite normalProgressSprite;
    private Vector2 originalButtonTextPosition;

    private bool displayedActiveRaid;

    public DungeonCardUI SelectedDungeon =>
        selectedDungeon;

    private void Awake()
    {
        if (raidProgressFill != null)
            normalProgressSprite = raidProgressFill.sprite;

        if (sendRaidButtonText != null)
        {
            originalButtonTextPosition =
                sendRaidButtonText.rectTransform.anchoredPosition;
        }
    }

    private void Start()
    {
        CloseDungeonWindows();
    }

    private void Update()
    {
        if (raidConfirmationWindow.activeInHierarchy &&
            selectedDungeon != null)
        {
            RefreshRaidView();
        }
    }

    public void OpenDungeonList()
    {
        selectedDungeon = null;

        GetComponent<UIWindowManager>().OpenWindow(dungeonListWindow, true);
    }

    public void CloseDungeonWindows()
    {
        GetComponent<UIWindowManager>().CloseWindow(dungeonListWindow);
        raidConfirmationWindow.SetActive(false);

        selectedDungeon = null;
    }

    public void OpenRaidConfirmation(DungeonCardUI dungeon)
    {
        if (dungeon == null)
            return;

        if (dungeon.State == DungeonCardUI.DungeonState.Locked)
            return;

        DungeonDefinition data = dungeon.Definition;

        if (data == null)
        {
            Debug.LogWarning("Не назначены данные данжа.");
            return;
        }

        selectedDungeon = dungeon;
        ClearRaidError();

        // Название и аватарка.
        raidDungeonNameText.text = data.DungeonName;
        raidAvatar.sprite = data.DungeonIcon;

        // Количество участников.
        raidAdventurersText.text =
            $"Авантюристы: {data.RequiredAdventurers}";

        // Продолжительность.
        raidTimeText.text =
            DungeonCardUI.FormatDuration(data.DurationSeconds);

        // Предупреждение.
        RestoreAdventurersWarning();

        // Награда.
        rewardAmountText.text =
            $"{data.GoldReward} монет + {data.ProgressReward}% прогресса";

        // Переключаем окна.
        GetComponent<UIWindowManager>().OpenDialog(dungeonListWindow, raidConfirmationWindow);

        RefreshRaidView();
    }


    private void RefreshRaidView()
    {
        if (selectedDungeon == null)
            return;

        bool returning =
            raidManager != null &&
            raidManager.IsRaidFor(selectedDungeon) &&
            raidManager.IsReturning;

        bool active =
            raidManager != null &&
            raidManager.IsRaidFor(selectedDungeon) &&
            !returning;

        if (displayedActiveRaid != active)
        {
            displayedActiveRaid = active;

            RestoreAdventurersWarning();
            ClearRaidError();
        }

        // Переключаем полоску прогресса.
        if (active)
        {
            if (activeProgressSprite != null)
                raidProgressFill.sprite = activeProgressSprite;

            raidProgressFill.fillAmount =
                selectedDungeon.RaidDisplayFill;

            raidProgressText.text =
                selectedDungeon.RaidDisplayText;
        }
        else
        {
            raidProgressFill.sprite =
                normalProgressSprite;

            raidProgressFill.fillAmount =
                selectedDungeon.ProgressPercent / 100f;

            raidProgressText.text =
                $"{selectedDungeon.ProgressPercent}%";
        }

        // Только два состояния кнопки.
        if (sendRaidButtonText != null)
        {
            sendRaidButtonText.text =
                active ? "Завершить" : "Отправить";

            sendRaidButtonText.rectTransform.anchoredPosition =
                originalButtonTextPosition +
                new Vector2(
                    0f,
                    active ? activeButtonTextOffsetY : 0f
                );
        }

        // Стоимость видна только во время рейда.
        if (crystalCostRow != null)
            crystalCostRow.SetActive(active);

        if (crystalCostText != null && raidManager != null)
        {
            crystalCostText.text =
                raidManager.FinishRaidCrystalCost.ToString();
        }

        if (sendRaidButton != null)
        {
            sendRaidButton.interactable =
                !returning &&
                (!active || raidManager.CanAccelerateRaid);
        }
    }

    private void RestoreAdventurersWarning()
    {
        if (selectedDungeon == null ||
            selectedDungeon.Definition == null ||
            adventurersWarningText == null)
        {
            return;
        }

        int count =
            selectedDungeon.Definition.RequiredAdventurers;

        int lastDigit = count % 10;
        int lastTwoDigits = count % 100;

        if (lastDigit == 1 && lastTwoDigits != 11)
        {
            adventurersWarningText.text =
                $"{count} авантюрист временно покинет гильдию";
        }
        else if (lastDigit >= 2 &&
                 lastDigit <= 4 &&
                 (lastTwoDigits < 12 || lastTwoDigits > 14))
        {
            adventurersWarningText.text =
                $"{count} авантюриста временно покинут гильдию";
        }
        else
        {
            adventurersWarningText.text =
                $"{count} авантюристов временно покинут гильдию";
        }
    }

    public void CloseRaidConfirmation()
    {
        OpenDungeonList();
    }

    public void SendSelectedRaid()
    {
        if (selectedDungeon == null ||
            raidManager == null)
        {
            return;
        }

        ClearRaidError();

        // Если рейд активен, завершаем его.
        if (raidManager.IsRaidFor(selectedDungeon))
        {
            if (!raidManager.TryAccelerateRaid(
                out string accelerationError))
            {
                ShowRaidError(accelerationError);
            }

            RefreshRaidView();

            return;
        }

        // Если рейда нет, отправляем группу.
        if (raidManager.TryStartRaid(
            selectedDungeon,
            out string error))
        {
            RefreshRaidView();
        }
        else
        {
            ShowRaidError(error);
        }
    }

    private void ShowRaidError(string error)
    {
        if (GetComponent<UIWindowManager>().ShowResourceNotice(error))
            return;
        Debug.LogWarning(error);

        if (raidErrorText != null)
            raidErrorText.text = error;
    }
    private void ClearRaidError()
    {
        if (raidErrorText != null)
            raidErrorText.text = "";
    }
}