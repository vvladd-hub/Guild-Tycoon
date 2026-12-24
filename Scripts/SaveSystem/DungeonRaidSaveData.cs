using System;

[Serializable]
public class DungeonRaidSaveData
{
    // Наличие активного рейда.
    public bool isActive;

    // Идентификатор подземелья.
    public string dungeonId;

    // Текущая стадия рейда.
    public string phase;

    // Оставшееся время выполнения.
    public float remainingTime;

    // Таймер текущей стадии.
    public float phaseTimer;

    // Участники рейда в порядке их регистрации.
    public string[] participantBedroomIds;
}