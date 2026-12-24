using UnityEngine;
using System.Collections.Generic;

public class PlayerTaskManager : MonoBehaviour
{
    public static PlayerTaskManager Instance
    {
        get;
        private set;
    }

    [Header("Менеджеры")]
    [SerializeField] private EconomyManager economyManager;

    [Header("Доступные механики")]
    [SerializeField] private bool contractsUnlocked = true;
    [SerializeField] private bool upgradesUnlocked = true;
    [SerializeField] private bool raidsUnlocked = true;

    [Header("Активные задания")]
    [SerializeField]
    private List<PlayerTaskData> activeTasks =
        new List<PlayerTaskData>();

    public event System.Action TasksChanged;

    private const int TaskCount = 3;

    private bool isClaimingReward;

    public int ActiveTaskCount => activeTasks.Count;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        GenerateInitialTasks();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
    private PlayerTaskData CopyTask(PlayerTaskData task)
    {
        return new PlayerTaskData
        {
            taskType = task.taskType,
            title = task.title,
            target = task.target,
            progress = task.progress,
            goldReward = task.goldReward,
            crystalReward = task.crystalReward
        };
    }
    public PlayerTaskData[] GetTaskSaveData()
    {
        PlayerTaskData[] savedTasks =
            new PlayerTaskData[activeTasks.Count];

        for (int i = 0; i < activeTasks.Count; i++)
        {
            if (activeTasks[i] == null)
                return null;

            savedTasks[i] = CopyTask(activeTasks[i]);
        }

        return savedTasks;
    }
    public bool ValidateTaskSaveData(
    PlayerTaskData[] savedTasks)
    {
        if (savedTasks == null ||
            savedTasks.Length != TaskCount)
        {
            return false;
        }

        foreach (PlayerTaskData task in savedTasks)
        {
            if (task == null)
                return false;

            if (!System.Enum.IsDefined(
                    typeof(PlayerTaskType),
                    task.taskType))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(task.title))
                return false;

            if (task.target <= 0 ||
                task.progress < 0 ||
                task.progress > task.target)
            {
                return false;
            }

            if (task.goldReward < 0 ||
                task.crystalReward < 0)
            {
                return false;
            }

            // Магические камни выдаются только
            // за задания, связанные с рейдами.
            if (task.taskType != PlayerTaskType.CompleteRaids &&
                task.crystalReward > 0)
            {
                return false;
            }
        }

        return true;
    }
    public void LoadTaskSaveData(
    PlayerTaskData[] savedTasks)
    {
        if (!ValidateTaskSaveData(savedTasks))
        {
            Debug.LogError(
                "Некорректное сохранение заданий."
            );

            return;
        }

        List<PlayerTaskData> restoredTasks =
            new List<PlayerTaskData>();

        foreach (PlayerTaskData task in savedTasks)
        {
            restoredTasks.Add(CopyTask(task));
        }

        activeTasks.Clear();
        activeTasks.AddRange(restoredTasks);

        TasksChanged?.Invoke();

        Debug.Log("Задания игрока восстановлены.");
    }
    // Получаем задание по его номеру.
    public PlayerTaskData GetTask(int index)
    {
        if (index < 0 || index >= activeTasks.Count)
            return null;

        return activeTasks[index];
    }

    // Создаём стартовые задания.
    private void GenerateInitialTasks()
    {
        activeTasks.Clear();

        for (int i = 0; i < TaskCount; i++)
        {
            activeTasks.Add(GenerateTask(-1));
        }

        TasksChanged?.Invoke();
    }

    // Формируем список доступных типов.
    private List<PlayerTaskType> GetAvailableTypes()
    {
        List<PlayerTaskType> types =
            new List<PlayerTaskType>();

        types.Add(PlayerTaskType.EarnGold);

        if (contractsUnlocked)
            types.Add(PlayerTaskType.CompleteContracts);

        if (upgradesUnlocked)
            types.Add(PlayerTaskType.UpgradeRooms);

        if (raidsUnlocked)
            types.Add(PlayerTaskType.CompleteRaids);

        return types;
    }

    // Генерируем новое задание.
    private PlayerTaskData GenerateTask(int replaceIndex)
    {
        List<PlayerTaskType> availableTypes =
            GetAvailableTypes();

        List<PlayerTaskType> uniqueTypes =
            new List<PlayerTaskType>(availableTypes);

        // Стараемся не создавать одинаковые
        // задания одновременно.
        for (int i = 0; i < activeTasks.Count; i++)
        {
            if (i == replaceIndex)
                continue;

            uniqueTypes.Remove(
                activeTasks[i].taskType
            );
        }

        if (uniqueTypes.Count > 0)
            availableTypes = uniqueTypes;

        PlayerTaskType selectedType =
            availableTypes[
                Random.Range(0, availableTypes.Count)
            ];

        PlayerTaskData task = new PlayerTaskData();

        task.taskType = selectedType;
        task.progress = 0;

        switch (selectedType)
        {
            case PlayerTaskType.EarnGold:

                task.target = Random.Range(3, 11) * 100;
                task.title =
                    $"Заработать {task.target} золота";

                task.goldReward = task.target / 10;

                break;

            case PlayerTaskType.CompleteContracts:

                task.target = Random.Range(2, 6);
                task.title =
                    $"Выполнить контрактов: {task.target}";

                task.goldReward = task.target * 15;

                break;

            case PlayerTaskType.UpgradeRooms:

                task.target = Random.Range(1, 4);
                task.title =
                    $"Улучшить помещения: {task.target}";

                task.goldReward = task.target * 20;

                break;

            case PlayerTaskType.CompleteRaids:

                task.target = Random.Range(1, 3);
                task.title =
                    $"Завершить рейдов: {task.target}";

                task.goldReward = task.target * 80;
                task.crystalReward = task.target * 2;

                break;
        }

        return task;
    }

    // Обновление прогресса задания.
    public void ReportProgress(
        PlayerTaskType type,
        int amount = 1)
    {
        if (amount <= 0 || isClaimingReward)
            return;

        bool changed = false;

        foreach (PlayerTaskData task in activeTasks)
        {
            if (task.taskType != type)
                continue;

            if (task.IsCompleted)
                continue;

            task.progress += Mathf.Min(
                amount,
                task.target - task.progress
            );

            changed = true;

            Debug.Log(
                "Задание: " + task.title +
                " | " + task.progress +
                "/" + task.target
            );

            if (task.IsCompleted)
            {
                AudioManager.Play(GuildCue.Completed);
                Debug.Log(
                    "Задание выполнено: " + task.title
                );
            }
        }

        if (changed)
            TasksChanged?.Invoke();
    }

    // Получение награды.
    public bool ClaimReward(int index)
    {
        PlayerTaskData task = GetTask(index);

        if (task == null ||
            !task.IsCompleted ||
            economyManager == null ||
            isClaimingReward)
        {
            return false;
        }

        isClaimingReward = true;

        try
        {
            if (task.goldReward > 0)
                economyManager.AddGold(task.goldReward);

            if (task.crystalReward > 0)
                economyManager.AddCrystals(
                    task.crystalReward
                );

            Debug.Log(
                "Получена награда за: " + task.title
            );

            // Заменяем выполненное задание.
            activeTasks[index] = GenerateTask(index);
            AudioManager.TaskReplaced();
        }
        finally
        {
            isClaimingReward = false;
        }

        TasksChanged?.Invoke();

        return true;
    }
}