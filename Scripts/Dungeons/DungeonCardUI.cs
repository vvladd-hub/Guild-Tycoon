
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DungeonCardUI : MonoBehaviour
{
    public enum DungeonState
    {
        Available,
        Locked,
        Active
    }

    [Header("Состояние данжа")]
    [SerializeField]
    private DungeonState state =
        DungeonState.Available;

    [Header("Менеджер интерфейса")]
    [SerializeField] private DungeonUIManager uiManager;

    [Header("Информация данжа")]
    [SerializeField] private TMP_Text dungeonNameText;
    [SerializeField] private Image dungeonAvatar;

    [Header("Визуальные состояния")]
    [SerializeField] private GameObject availableState;
    [SerializeField] private GameObject lockedState;
    [SerializeField] private GameObject activeState;

    [Header("Изображения карточки")]
    [SerializeField] private Sprite normalFrame;
    [SerializeField] private Sprite lockedFrame;

    [Header("Данные данжа")]
    [SerializeField] private DungeonDefinition dungeonDefinition;

    [SerializeField, Range(0, 100)]
    private int progressPercent = 0;

    [Header("Открытый данж")]
    [SerializeField] private Image availableProgressFill;
    [SerializeField] private TMP_Text availableProgressText;
    [SerializeField] private TMP_Text availableProgressInfoText;
    [SerializeField] private TMP_Text availableAdventurersText;
    [SerializeField] private TMP_Text availableDurationText;

    [Header("Активный данж")]
    [SerializeField] private TMP_Text activeProgressInfoText;
    [SerializeField] private TMP_Text activeAdventurersText;
    [SerializeField] private TMP_Text activeDurationText;
    [SerializeField] private Image activeProgressFill;
    [SerializeField] private TMP_Text activeTimerText;


    public DungeonDefinition Definition => dungeonDefinition;
    public int ProgressPercent => progressPercent;
    public string RaidDisplayText { get; private set; } = "";
    public float RaidDisplayFill { get; private set; }

    private Button cardButton;
    private Image cardImage;

    public DungeonState State => state;

    public string DungeonName => dungeonNameText.text;

    public Sprite Avatar => dungeonAvatar.sprite;

    private void Awake()
    {
        cardButton = GetComponent<Button>();
        cardImage = GetComponent<Image>();

        SetState(state);
        RefreshDungeonData();
    }


    public void SetState(DungeonState newState)
    {
        state = newState;

        availableState.SetActive(
            state == DungeonState.Available
        );

        lockedState.SetActive(
            state == DungeonState.Locked
        );

        activeState.SetActive(
            state == DungeonState.Active
        );

        if (cardButton == null)
            cardButton = GetComponent<Button>();

        if (cardImage == null)
            cardImage = GetComponent<Image>();

        cardButton.interactable =
            state != DungeonState.Locked;

        cardImage.sprite =
            state == DungeonState.Locked
                ? lockedFrame
                : normalFrame;
    }

    public void OnCardClicked()
    {
        if (state == DungeonState.Locked)
            return;

        if (uiManager != null)
            uiManager.OpenRaidConfirmation(this);
    }

    public void RefreshDungeonData()
    {
        if (dungeonDefinition == null)
            return;

        dungeonNameText.text =
            dungeonDefinition.DungeonName;

        dungeonAvatar.sprite =
            dungeonDefinition.DungeonIcon;

        availableProgressFill.fillAmount =
            progressPercent / 100f;

        availableProgressText.text =
            $"{progressPercent}%";

        availableProgressInfoText.text =
            $"Прогресс: {progressPercent}%";

        availableAdventurersText.text =
            $"Авантюристы: {dungeonDefinition.RequiredAdventurers}";

        availableDurationText.text =
            FormatDuration(dungeonDefinition.DurationSeconds);

        activeProgressInfoText.text =
            $"Прогресс: {progressPercent}%";

        activeAdventurersText.text =
            availableAdventurersText.text;

        activeDurationText.text =
            availableDurationText.text;
    }

    public void SetProgress(int newProgress)
    {
        progressPercent = Mathf.Clamp(newProgress, 0, 100);

        RefreshDungeonData();
    }

    public static string FormatDuration(float seconds)
    {
        int totalSeconds = Mathf.CeilToInt(
            Mathf.Max(0f, seconds)
        );

        int minutes = totalSeconds / 60;
        int remainingSeconds = totalSeconds % 60;

        if (minutes == 0)
            return $"{remainingSeconds} сек";

        if (remainingSeconds == 0)
            return $"{minutes} мин";

        return $"{minutes} мин {remainingSeconds} сек";
    }
    public void SetRaidDisplay(string timerText, float fillAmount)
    {
        RaidDisplayText = timerText;
        RaidDisplayFill = Mathf.Clamp01(fillAmount);

        if (activeTimerText != null)
            activeTimerText.text = RaidDisplayText;

        if (activeProgressFill != null)
            activeProgressFill.fillAmount = RaidDisplayFill;
    }
}