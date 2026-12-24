using UnityEngine;

public class RoomUpgradeData : MonoBehaviour
{
    [Header("Идентификатор сохранения")]
    [SerializeField] private string saveId;
    public string SaveId => saveId;
    [Header("Уровень комнаты")]
    [SerializeField, Min(1)] private int level = 1;
    [SerializeField, Min(1)] private int maxLevel = 10;

    [Header("Уровни визуальных изменений")]
    [SerializeField]
    private int[] visualUpgradeLevels =
    {
    5, 15, 30, 50
};

    [Header("Стоимость улучшений")]
    [SerializeField, Min(0)] private int baseUpgradeCost = 100;
    [SerializeField, Min(0)] private int costIncrease = 50;

    [Header("Отображаемые характеристики")]
    [SerializeField] private bool showIncome = true;
    [SerializeField] private bool showTime = true;

    public bool ShowIncome => showIncome;
    public bool ShowTime => showTime;

    [Header("Персонал комнаты")]
    [SerializeField] private bool hasPersonnel = false;
    [SerializeField] private string staffName;
    [SerializeField] private Sprite staffAvatar;
    [SerializeField] private Sprite staffProfessionIcon;

    public bool HasPersonnel =>
        hasPersonnel &&
        (!TryGetComponent<RoomPersonnel>(out RoomPersonnel personnel) || personnel.IsAvailable);
    public string StaffName => staffName;
    public Sprite StaffAvatar => staffAvatar;
    public Sprite StaffProfessionIcon => staffProfessionIcon;

    [Header("Характеристики комнаты")]
    [SerializeField, Min(0)] private int baseIncomePerDay = 25;
    [SerializeField, Min(0)] private int incomeIncreasePerLevel = 5;

    [SerializeField, Min(1)] private int baseTimeSeconds = 35;
    [SerializeField, Min(0.1f)] private float timeAtLevel35 = 1f;

    // Лимит покупки не участвует в проверке и восстановлении сохранённых уровней.
    [SerializeField, Min(1)] private int upgradeLimit = 35;

    public event System.Action LevelChanged;

    public int Level => level;
    public int MaxLevel => maxLevel;

    public bool IsMaxLevel => level >= Mathf.Min(maxLevel, upgradeLimit);

    public int NextUpgradeCost
    {
        get
        {
            if (IsMaxLevel)
                return 0;

            return baseUpgradeCost + (level - 1) * costIncrease;
        }
    }
    public void LoadLevel(int savedLevel)
    {
        level = Mathf.Clamp(savedLevel, 1, maxLevel);

        LevelChanged?.Invoke();
    }
    public bool IncreaseLevel()
    {
        if (IsMaxLevel || (TryGetComponent<BedroomRoom>(out var bedroom) && !bedroom.IsPurchased))
            return false;

        level++;

        LevelChanged?.Invoke();

        return true;
    }


    public int GetIncomePerDay(int targetLevel)
    {
        int upgrades = Mathf.Clamp(targetLevel, 1, maxLevel) - 1;

        return baseIncomePerDay + upgrades * incomeIncreasePerLevel;
    }

    public float GetTimeSeconds(int targetLevel)
    {
        float t = Mathf.InverseLerp(1f, 35f, targetLevel);
        return Mathf.Lerp(baseTimeSeconds, timeAtLevel35, t);
    }

    public void GetVisualProgress(
        out float fillAmount,
        out string progressText)
    {
        int previousLevel = 1;
        int nextLevel = int.MaxValue;
        bool hasVisualLevels = false;

        if (visualUpgradeLevels != null)
        {
            foreach (int threshold in visualUpgradeLevels)
            {
                if (threshold <= 1 || threshold > maxLevel)
                    continue;

                hasVisualLevels = true;

                if (threshold <= level)
                    previousLevel = Mathf.Max(
                        previousLevel, threshold
                    );
                else
                    nextLevel = Mathf.Min(
                        nextLevel, threshold
                    );
            }
        }

        if (!hasVisualLevels)
        {
            fillAmount = 0f;
            progressText = "Этапы не заданы";
            return;
        }

        if (nextLevel == int.MaxValue)
        {
            fillAmount = 1f;
            progressText = "Все этапы открыты";
            return;
        }

        int requiredLevels = nextLevel - previousLevel;
        int completedLevels = level - previousLevel;

        fillAmount = Mathf.Clamp01(
            (float)completedLevels / requiredLevels
        );

        progressText =
            $"{completedLevels}/{requiredLevels} → ур. {nextLevel}";
    }

    public int GetVisualStageIndex()
    {
        if (visualUpgradeLevels == null)
            return 0;

        var reachedLevels =
            new System.Collections.Generic.HashSet<int>();

        foreach (int threshold in visualUpgradeLevels)
        {
            if (threshold > 1 &&
                threshold <= maxLevel &&
                level >= threshold)
            {
                reachedLevels.Add(threshold);
            }
        }

        return reachedLevels.Count;
    }


    private void OnValidate()
    {
        maxLevel = Mathf.Max(1, maxLevel);
        level = Mathf.Clamp(level, 1, maxLevel);
        baseUpgradeCost = Mathf.Max(0, baseUpgradeCost);
        costIncrease = Mathf.Max(0, costIncrease);
    }
}
