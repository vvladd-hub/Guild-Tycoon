using System;
using UnityEngine;

[Serializable]
public class AdventurerSaveData
{
    // Проживание
    public string bedroomId;
    public int visualClass; // 0 в старых сохранениях, 1–3 только для внешнего вида.
    public float residenceTime;
    public float residenceTimer;
    public bool wantsToLeave;

    // Положение персонажа
    public Vector3 position;
    public Quaternion rotation;

    // Текущее действие
    public string currentState;
    public float timer;
    // Незавершённое обслуживание
    public bool hasPendingServiceProgress;
    public float pendingServiceProgress;
    // Ежедневная тренировка
    public bool trainedToday;

    // Ночная работа
    public bool wasNight;
    public bool nightWorker;
    public int nightContractsCompleted;
    public int nightContractLimit;
    public bool currentContractIsNight;
    public bool currentCycleIsNight;

    // Обычные контракты
    public MissionBoard.MissionData selectedMission;
    public bool hasSelectedMission;
    public float currentMissionDuration;

    // Рейды
    public bool pendingRaidInjury;
    public bool reservedForRaid;
    public bool raidVisualsHidden;
}

[Serializable]
public class AdventurerGroupSaveData
{
    public float arrivalTimer;
    public AdventurerSaveData[] residents;
}