using System;

public enum PlayerTaskType
{
    EarnGold,
    CompleteContracts,
    UpgradeRooms,
    CompleteRaids
}

[Serializable]
public class PlayerTaskData
{
    public PlayerTaskType taskType;

    public string title;

    public int target;
    public int progress;

    public int goldReward;
    public int crystalReward;

    // Выполнено ли задание.
    public bool IsCompleted =>
        progress >= target;

    // Заполнение полоски прогресса.
    public float ProgressNormalized =>
        target > 0
            ? (float)progress / target
            : 0f;
}