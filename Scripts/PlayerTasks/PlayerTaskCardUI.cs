using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerTaskCardUI : MonoBehaviour
{
    [Header("Информация о задании")]
    [SerializeField] private TMP_Text taskTitleText;
    [SerializeField] private TMP_Text taskDescriptionText;

    [Header("Прогресс")]
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Image progressFill;

    [Header("Награда золотом")]
    [SerializeField] private GameObject goldRewardRow;
    [SerializeField] private TMP_Text goldAmountText;

    [Header("Награда кристаллами")]
    [SerializeField] private GameObject crystalRewardRow;
    [SerializeField] private TMP_Text crystalAmountText;

    [Header("Кнопка получения награды")]
    [SerializeField] private Button claimButton;
    [SerializeField] private Image claimButtonImage;
    [SerializeField] private TMP_Text claimButtonText;

    [Header("Спрайты кнопки")]
    [SerializeField] private Sprite activeButtonSprite;
    [SerializeField] private Sprite inactiveButtonSprite;

    private PlayerTaskManager taskManager;
    private int taskIndex = -1;

    public void Refresh(
        PlayerTaskManager manager,
        int index)
    {
        taskManager = manager;
        taskIndex = index;

        PlayerTaskData task = manager.GetTask(index);

        gameObject.SetActive(task != null);

        if (task == null)
            return;

        // Название задания.
        if (taskTitleText != null)
            taskTitleText.text = GetTaskTitle(task);

        // Описание задания.
        if (taskDescriptionText != null)
            taskDescriptionText.text =
                GetTaskDescription(task);

        // Текст прогресса.
        if (progressText != null)
        {
            progressText.text =
                $"{task.progress} / {task.target}";
        }

        // Полоска прогресса.
        if (progressFill != null)
        {
            progressFill.fillAmount =
                Mathf.Clamp01(task.ProgressNormalized);
        }

        // Награда золотом.
        if (goldRewardRow != null)
            goldRewardRow.SetActive(task.goldReward > 0);

        if (goldAmountText != null)
            goldAmountText.text = task.goldReward.ToString();

        // Награда кристаллами.
        if (crystalRewardRow != null)
        {
            crystalRewardRow.SetActive(
                task.crystalReward > 0
            );
        }

        if (crystalAmountText != null)
        {
            crystalAmountText.text =
                task.crystalReward.ToString();
        }

        // Состояние кнопки.
        bool completed = task.IsCompleted;

        if (claimButton != null)
            claimButton.interactable = completed;

        if (claimButtonText != null)
        {
            claimButtonText.text = completed
                ? "Забрать"
                : "В процессе";
        }

        if (claimButtonImage != null)
        {
            Sprite buttonSprite = completed
                ? activeButtonSprite
                : inactiveButtonSprite;

            if (buttonSprite != null)
                claimButtonImage.sprite = buttonSprite;
        }
    }

    private string GetTaskTitle(PlayerTaskData task)
    {
        switch (task.taskType)
        {
            case PlayerTaskType.EarnGold:
                return "Заработать золото";

            case PlayerTaskType.CompleteContracts:
                return "Выполнить контракты";

            case PlayerTaskType.UpgradeRooms:
                return "Улучшить комнаты";

            case PlayerTaskType.CompleteRaids:
                return "Завершить рейды";

            default:
                return task.title;
        }
    }

    private string GetTaskDescription(PlayerTaskData task)
    {
        switch (task.taskType)
        {
            case PlayerTaskType.EarnGold:
                return $"Заработайте {task.target} золота в гильдии.";

            case PlayerTaskType.CompleteContracts:
                return $"Выполните контракты. Количество: {task.target}.";

            case PlayerTaskType.UpgradeRooms:
                return $"Улучшите помещения {task.target} раз.";

            case PlayerTaskType.CompleteRaids:
                return $"Завершите рейды. Количество: {task.target}.";

            default:
                return task.title;
        }
    }

    public void ClaimReward()
    {
        if (taskManager == null || taskIndex < 0)
            return;

        taskManager.ClaimReward(taskIndex);
    }
}