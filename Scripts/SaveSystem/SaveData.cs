using System;

[Serializable]
public class SaveData
{
    public int saveVersion;

    // Экономика
    public int gold;
    public int crystals;

    // Игровое время
    public int currentDay;
    public float currentHour;

    // Помещения
    public RoomSaveData[] rooms;

    // Данжи
    public DungeonSaveData[] dungeons;
    // Активный рейд
    public DungeonRaidSaveData activeRaid;
    // Задания игрока
    public PlayerTaskData[] playerTasks;
    // Особые контракты
    public SpecialContractSaveData specialContract;
    // Авантюристы
    public AdventurerGroupSaveData adventurers;
}

[Serializable]
public class RoomSaveData
{
    public string roomId;
    public int level;

    // Персонал
    public int hiredStaff;

    // Состояние спальни
    public bool isPurchased;
    public bool isDirty;
}

[Serializable]
public class DungeonSaveData
{
    public string dungeonId;
    public int progressPercent;
}
[Serializable]
public class SpecialContractSaveData
{
    public SpecialContractType activeContract;
    public float remainingTime;
}
