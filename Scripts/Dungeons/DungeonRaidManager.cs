
using UnityEngine;
using System.Collections.Generic;

public class DungeonRaidManager : MonoBehaviour
{
    private enum RaidPhase
    {
        Idle,
        Gathering,
        Departing,
        InRaid,
        Returning
    }

    [Header("Настройки рейдов")]
    [SerializeField, Min(1f)]
    private float gatheringTimeout = 120f;

    [SerializeField, Min(1f)]
    private float departureTimeout = 30f;

    [Header("Возвращение авантюристов")]
    [SerializeField, Min(0.1f)]
    private float returnInterval = 1.5f;

    [Header("Экономика")]
    [SerializeField] private EconomyManager economyManager;
    [Header("Прогрессия подземелий")]
    [SerializeField] private DungeonCardUI firstDungeon;
    [SerializeField] private DungeonCardUI secondDungeon;
    [Header("Ускорение рейдов")]
    [SerializeField, Min(1)]
    private int finishRaidCrystalCost = 1;
    private RaidPhase phase = RaidPhase.Idle;
    private DungeonCardUI activeCard;
    private DungeonDefinition activeDungeon;

    private readonly List<AdventurerMovement> participants =
        new List<AdventurerMovement>();

    private float remainingTime;
    private float phaseTimer;

    public bool RaidInProgress => phase != RaidPhase.Idle;
    public float RemainingTime => remainingTime;
    public DungeonDefinition ActiveDungeon => activeDungeon;
    public int FinishRaidCrystalCost => finishRaidCrystalCost;
    public bool CanAccelerateRaid =>
        (phase == RaidPhase.Gathering ||
         phase == RaidPhase.Departing ||
         phase == RaidPhase.InRaid) &&
        economyManager != null &&
        activeDungeon != null &&
        activeCard != null;

    public bool IsReturning =>
        phase == RaidPhase.Returning;

    public bool HasCrystalsForAcceleration =>
        economyManager != null &&
        economyManager.Crystals >= finishRaidCrystalCost;

    public bool IsRaidFor(DungeonCardUI card)
    {
        return RaidInProgress &&
               card != null &&
               activeCard == card;
    }

    // Запрос на запуск рейда.
    public bool TryStartRaid(
        DungeonCardUI card,
        out string error)
    {
        error = "";

        if (economyManager == null)
        {
            error = "Не назначен менеджер экономики.";
            return false;
        }

        if (RaidInProgress)
        {
            error = "Другой рейд уже выполняется.";
            return false;
        }

        if (card == null || card.Definition == null)
        {
            error = "Данж не назначен.";
            return false;
        }

        if (card.State !=
            DungeonCardUI.DungeonState.Available)
        {
            error = "Данж недоступен.";
            return false;
        }

        AdventurerMovement[] adventurers =
            FindObjectsByType<AdventurerMovement>(
                FindObjectsSortMode.None
            );

        int availableCount = 0;


        Debug.Log("===== ПРОВЕРКА УЧАСТНИКОВ РЕЙДА =====");

        foreach (AdventurerMovement adventurer in adventurers)
        {
            Debug.Log(adventurer.GetRaidDebugInfo(), adventurer);

            if (adventurer.CanBeRecruitedForDungeonRaid)
                availableCount++;
        }

        Debug.Log("Всего доступно авантюристов: " + availableCount);


        int required = card.Definition.RequiredAdventurers;

        if (availableCount < required)
        {
            error =
                $"Недостаточно авантюристов: " +
                $"{availableCount}/{required}";

            return false;
        }

        activeCard = card;
        activeDungeon = card.Definition;

        participants.Clear();

        phase = RaidPhase.Gathering;
        phaseTimer = 0f;
        remainingTime = activeDungeon.DurationSeconds;

        activeCard.SetState(
            DungeonCardUI.DungeonState.Active
        );

        activeCard.SetRaidDisplay("Сбор группы", 0f);

        Debug.Log(
            "Начался сбор группы: " +
            activeDungeon.DungeonName
        );

        return true;
    }

    private void Update()
    {
        if (phase == RaidPhase.Idle)
            return;

        if (phase == RaidPhase.Returning)
        {
            phaseTimer += Time.deltaTime;

            UpdateReturning();

            return;
        }

        if (activeCard == null || activeDungeon == null)
        {
            CancelRaid("Потеряны данные рейда.");
            return;
        }

        foreach (AdventurerMovement adventurer in participants)
        {
            if (adventurer == null ||
                !adventurer.isActiveAndEnabled)
            {
                CancelRaid("Участник рейда недоступен.");
                return;
            }
        }

        phaseTimer += Time.deltaTime;

        switch (phase)
        {
            case RaidPhase.Gathering:
                UpdateGathering();
                break;

            case RaidPhase.Departing:
                UpdateDeparture();
                break;

            case RaidPhase.InRaid:
                UpdateRaidTimer();
                break;
        }
    }

    // Постепенно собираем свободных авантюристов.
    private void UpdateGathering()
    {
        if (phaseTimer >= gatheringTimeout)
        {
            CancelRaid("Не удалось собрать группу вовремя.");
            return;
        }

        int required = activeDungeon.RequiredAdventurers;

        AdventurerMovement[] adventurers =
            FindObjectsByType<AdventurerMovement>(
                FindObjectsSortMode.None
            );

        foreach (AdventurerMovement adventurer in adventurers)
        {
            if (participants.Count >= required)
                break;

            if (!adventurer.CanJoinDungeonRaid)
                continue;

            if (adventurer.TryReserveForDungeonRaid())
            {
                participants.Add(adventurer);

                Debug.Log(
                    "Авантюрист зарезервирован: " +
                    participants.Count + "/" + required
                );
            }
        }

        activeCard.SetRaidDisplay(
            $"Сбор: {participants.Count}/{required}",
            (float)participants.Count / required
        );

        if (participants.Count >= required)
            SendParticipants();
    }

    // Отправляем собранную группу к выходу.
    private void SendParticipants()
    {
        foreach (AdventurerMovement adventurer in participants)
        {
            if (!adventurer.BeginDungeonRaid())
            {
                CancelRaid("Не удалось отправить группу.");
                return;
            }
        }

        phase = RaidPhase.Departing;
        phaseTimer = 0f;

        activeCard.SetRaidDisplay("Отправление", 1f);

        Debug.Log("Группа направляется к выходу.");
    }

    // Ждём, пока все участники доберутся до выхода.
    private void UpdateDeparture()
    {
        if (phaseTimer >= departureTimeout)
        {
            CancelRaid("Группа не добралась до выхода.");
            return;
        }

        foreach (AdventurerMovement adventurer in participants)
        {
            if (!adventurer.IsReadyForDungeonRaid)
                return;
        }

        phase = RaidPhase.InRaid;
        phaseTimer = 0f;

        remainingTime = activeDungeon.DurationSeconds;

        activeCard.SetRaidDisplay(
            FormatTimer(remainingTime),
            1f
        );

        Debug.Log(
            "Рейд начался: " + activeDungeon.DungeonName
        );
    }

    // Отсчитываем настоящее время рейда.
    private void UpdateRaidTimer()
    {
        float timeMultiplier = 1f;

        // Бонус особого контракта экспедиции.
        if (SpecialContractManager.Instance != null)
        {
            timeMultiplier =
                SpecialContractManager.Instance.RaidTimeMultiplier;
        }

        // Рассчитываем скорость прохождения рейда.
        float raidSpeed =
            1f / Mathf.Max(0.1f, timeMultiplier);

        remainingTime = Mathf.Max(
            0f,
            remainingTime - Time.deltaTime * raidSpeed
        );

        float fill = remainingTime /
            Mathf.Max(1f, activeDungeon.DurationSeconds);

        activeCard.SetRaidDisplay(
            FormatTimer(remainingTime),
            fill
        );

        if (remainingTime <= 0f)
            FinishRaid();
    }

    public bool TryAccelerateRaid(out string error)
    {
        error = "";

        if (!CanAccelerateRaid)
        {
            error = "Сейчас рейд нельзя завершить.";
            return false;
        }

        if (!HasCrystalsForAcceleration)
        {
            error = "Недостаточно кристаллов!";
            return false;
        }

        // Проверяем уже собранных участников.
        foreach (AdventurerMovement adventurer in participants)
        {
            if (adventurer == null ||
                !adventurer.isActiveAndEnabled)
            {
                error = "Участник рейда недоступен.";
                return false;
            }
        }

        int required = activeDungeon.RequiredAdventurers;

        List<AdventurerMovement> freeParticipants =
            new List<AdventurerMovement>();

        List<AdventurerMovement> busyParticipants =
            new List<AdventurerMovement>();

        AdventurerMovement[] adventurers =
            FindObjectsByType<AdventurerMovement>(
                FindObjectsSortMode.None
            );

        // Сначала подбираем свободных авантюристов.
        foreach (AdventurerMovement adventurer in adventurers)
        {
            if (participants.Count +
                freeParticipants.Count >= required)
            {
                break;
            }

            if (participants.Contains(adventurer))
                continue;

            if (adventurer.CanJoinDungeonRaid)
            {
                freeParticipants.Add(adventurer);
            }
        }

        // Если свободных не хватает,
        // учитываем занятых обычными заданиями.
        foreach (AdventurerMovement adventurer in adventurers)
        {
            if (participants.Count +
                freeParticipants.Count +
                busyParticipants.Count >= required)
            {
                break;
            }

            if (participants.Contains(adventurer) ||
                freeParticipants.Contains(adventurer))
            {
                continue;
            }

            if (adventurer.CanCompleteRaidWhileBusy)
            {
                busyParticipants.Add(adventurer);
            }
        }

        int totalParticipants =
            participants.Count +
            freeParticipants.Count +
            busyParticipants.Count;

        // Проверяем реальное количество участников.
        if (totalParticipants < required)
        {
            error = "Недостаточно участников рейда.";
            return false;
        }

        // Резервируем свободных авантюристов.
        foreach (AdventurerMovement adventurer in freeParticipants)
        {
            if (adventurer.TryReserveForDungeonRaid())
            {
                participants.Add(adventurer);
            }
            else
            {
                error = "Не удалось назначить участника.";
                return false;
            }
        }

        // Списываем кристаллы.
        if (!economyManager.TrySpendCrystals(
            finishRaidCrystalCost))
        {
            error = "Недостаточно кристаллов!";
            return false;
        }

        // Рассчитываем ранения занятых авантюристов,
        // не прерывая их текущие контракты.
        foreach (AdventurerMovement adventurer in busyParticipants)
        {
            float chance = GetRaidInjuryChance();

            bool injured = chance >= 1f ||
                (chance > 0f && Random.value < chance);

            adventurer.ApplyInstantRaidResult(injured);
        }

        remainingTime = 0f;

        // Завершаем рейд.
        FinishRaid(true);

        Debug.Log("Рейд мгновенно завершён.");

        return true;
    }

    // Завершаем рейд.
    private void FinishRaid(bool accelerated = false)
    {
        if (!accelerated && phase != RaidPhase.InRaid)
            return;

        if (activeDungeon == null ||
            activeCard == null ||
            economyManager == null)
        {
            CancelRaid("Не удалось завершить рейд.");
            return;
        }

        // Начисляем золото.
        int reward = activeDungeon.GoldReward;

        economyManager.AddGold(reward);
        if (PlayerTaskManager.Instance != null)
        {
            PlayerTaskManager.Instance.ReportProgress(
                PlayerTaskType.CompleteRaids,
                1
            );
        }
        // Начисляем прогресс данжа.
        int previousProgress = activeCard.ProgressPercent;

        int newProgress = Mathf.Clamp(
            previousProgress + activeDungeon.ProgressReward,
            0,
            100
        );

        activeCard.SetProgress(newProgress);

        Debug.Log(
            "Прогресс данжа: " +
            previousProgress + "% → " +
            newProgress + "%"
        );

        Debug.Log(
            "Награда за рейд: " + reward + " монет."
        );

        phase = RaidPhase.Returning;
        phaseTimer = returnInterval;

        // При ускорении сразу освобождаем
        // авантюристов, которые ещё в гильдии.
        if (accelerated)
        {
            for (int i = participants.Count - 1; i >= 0; i--)
            {
                AdventurerMovement adventurer =
                    participants[i];

                if (adventurer == null)
                {
                    participants.RemoveAt(i);
                    continue;
                }

                // Участников, покинувших гильдию,
                // возвращаем по очереди.
                if (adventurer.IsReadyForDungeonRaid)
                    continue;

                participants.RemoveAt(i);

                ReturnRaidParticipant(adventurer, true);
            }
        }

        activeCard.SetRaidDisplay(
            "Возвращение",
            0f
        );

        UpdateReturning();
    }
    private float GetRaidInjuryChance()
    {
        if (activeDungeon == null)
            return 0f;

        float chance = activeDungeon.InjuryChance;

        if (SpecialContractManager.Instance != null)
        {
            chance *= SpecialContractManager
                .Instance.InjuryChanceMultiplier;
        }

        return Mathf.Clamp01(chance);
    }

    private void ReturnRaidParticipant(
        AdventurerMovement adventurer,
        bool accelerated = false)
    {
        if (adventurer == null)
            return;

        float chance = GetRaidInjuryChance();

        bool injured = chance >= 1f ||
            (chance > 0f && Random.value < chance);

        adventurer.FinishDungeonRaid(
            injured,
            accelerated
        );

        if (injured)
        {
            Debug.Log(
                adventurer.name + " получил ранение."
            );
        }
    }
    private void UpdateReturning()
    {
        if (participants.Count == 0)
        {
            ResetRaid();
            return;
        }

        if (phaseTimer < returnInterval)
            return;

        phaseTimer = 0f;

        AdventurerMovement adventurer = participants[0];

        participants.RemoveAt(0);

        if (adventurer != null)
        {
            if (adventurer.isActiveAndEnabled &&
                adventurer.IsReadyForDungeonRaid)
            {
                ReturnRaidParticipant(adventurer);
            }
            else
            {
                adventurer.CancelDungeonRaidReservation();
            }
        }

        if (participants.Count == 0)
        {
            ResetRaid();
        }
    }

    // Отменяем рейд при возникновении проблемы.
    private void CancelRaid(string reason)
    {
        Debug.LogWarning("Рейд отменён: " + reason);

        foreach (AdventurerMovement adventurer in participants)
        {
            if (adventurer != null)
                adventurer.CancelDungeonRaidReservation();
        }

        ResetRaid();
    }
    // ==========================================
    // СОХРАНЕНИЕ АКТИВНОГО РЕЙДА
    // ==========================================
    private DungeonCardUI FindDungeonCardById(string dungeonId)
    {
        if (string.IsNullOrWhiteSpace(dungeonId))
            return null;

        if (firstDungeon != null &&
            firstDungeon.Definition != null &&
            firstDungeon.Definition.DungeonId == dungeonId)
        {
            return firstDungeon;
        }

        if (secondDungeon != null &&
            secondDungeon.Definition != null &&
            secondDungeon.Definition.DungeonId == dungeonId)
        {
            return secondDungeon;
        }

        return null;
    }
    public bool ValidateRaidSaveData(
    DungeonRaidSaveData data,
    AdventurerGroupSaveData adventurerData)
    {
        if (!HasValidDungeonReferences())
            return false;

        if (data == null ||
            data.participantBedroomIds == null ||
            adventurerData == null ||
            adventurerData.residents == null)
        {
            return false;
        }

        // Проверяем стадию рейда.
        if (!System.Enum.TryParse<RaidPhase>(
                data.phase,
                out RaidPhase savedPhase) ||
            !System.Enum.IsDefined(
                typeof(RaidPhase),
                savedPhase))
        {
            return false;
        }

        // Проверяем таймеры.
        if (float.IsNaN(data.remainingTime) ||
            float.IsInfinity(data.remainingTime) ||
            data.remainingTime < 0f ||
            float.IsNaN(data.phaseTimer) ||
            float.IsInfinity(data.phaseTimer) ||
            data.phaseTimer < 0f)
        {
            return false;
        }

        Dictionary<string, AdventurerSaveData> residents =
            new Dictionary<string, AdventurerSaveData>();

        foreach (AdventurerSaveData resident
                 in adventurerData.residents)
        {
            if (resident == null ||
                string.IsNullOrWhiteSpace(resident.bedroomId) ||
                residents.ContainsKey(resident.bedroomId) ||
                !AdventurerMovement.ValidateSavedRaidState(resident))
            {
                return false;
            }

            residents.Add(resident.bedroomId, resident);
        }

        // Проверяем отсутствие активного рейда.
        if (!data.isActive)
        {
            if (savedPhase != RaidPhase.Idle ||
                data.participantBedroomIds.Length != 0 ||
                !string.IsNullOrEmpty(data.dungeonId) ||
                data.remainingTime != 0f ||
                data.phaseTimer != 0f)
            {
                return false;
            }

            foreach (AdventurerSaveData resident
                     in adventurerData.residents)
            {
                if (resident.reservedForRaid)
                    return false;
            }

            return true;
        }

        if (savedPhase == RaidPhase.Idle)
            return false;

        DungeonCardUI card =
            FindDungeonCardById(data.dungeonId);

        if (card == null)
            return false;

        int required =
            card.Definition.RequiredAdventurers;

        int count =
            data.participantBedroomIds.Length;

        // В старых сохранениях рейд mossy_02 длился 360 с.
        float savedDurationLimit = card.Definition.DurationSeconds;
        if (data.dungeonId == "mossy_02")
            savedDurationLimit = Mathf.Max(savedDurationLimit, 360f);

        if (required <= 0 ||
            count > required ||
            data.remainingTime > savedDurationLimit)
        {
            return false;
        }

        // После отправления группа должна быть полной.
        if ((savedPhase == RaidPhase.Departing ||
             savedPhase == RaidPhase.InRaid) &&
            count != required)
        {
            return false;
        }

        // При возвращении хотя бы один участник
        // должен ещё находиться в данже.
        if (savedPhase == RaidPhase.Returning &&
            (count == 0 || data.remainingTime != 0f))
        {
            return false;
        }

        HashSet<string> participantIds =
            new HashSet<string>();

        foreach (string bedroomId
                 in data.participantBedroomIds)
        {
            if (string.IsNullOrWhiteSpace(bedroomId) ||
                !participantIds.Add(bedroomId) ||
                !residents.TryGetValue(
                    bedroomId,
                    out AdventurerSaveData resident))
            {
                return false;
            }

            if (!resident.reservedForRaid)
                return false;

            // Проверяем соответствие состояния
            // авантюриста текущей стадии рейда.
            switch (savedPhase)
            {
                case RaidPhase.Gathering:

                    if (resident.currentState !=
                        "WaitingForDungeonRaid")
                    {
                        return false;
                    }

                    break;

                case RaidPhase.Departing:

                    if (resident.currentState !=
                            "GoingToDungeonRaid" &&
                        resident.currentState !=
                            "OnDungeonRaid")
                    {
                        return false;
                    }

                    break;

                case RaidPhase.InRaid:
                case RaidPhase.Returning:

                    if (resident.currentState !=
                        "OnDungeonRaid")
                    {
                        return false;
                    }

                    break;
            }
        }

        // Не должно быть зарезервированных
        // авантюристов вне списка участников.
        foreach (AdventurerSaveData resident
                 in adventurerData.residents)
        {
            if (resident.reservedForRaid &&
                !participantIds.Contains(resident.bedroomId))
            {
                return false;
            }
        }

        return true;
    }
    public bool ValidateRaidDungeonAvailability(
    DungeonRaidSaveData raidData,
    DungeonSaveData[] dungeonData)
    {
        if (raidData == null ||
            !ValidateDungeonSaveData(dungeonData))
        {
            return false;
        }

        if (!raidData.isActive)
            return true;

        DungeonCardUI card =
            FindDungeonCardById(raidData.dungeonId);

        if (card == null)
            return false;

        // Первый данж доступен изначально.
        if (card == firstDungeon)
            return true;

        // Второй данж доступен только после
        // полного прохождения первого.
        if (card == secondDungeon)
        {
            string firstDungeonId =
                firstDungeon.Definition.DungeonId;

            foreach (DungeonSaveData savedDungeon
                     in dungeonData)
            {
                if (savedDungeon.dungeonId ==
                    firstDungeonId)
                {
                    return savedDungeon.progressPercent >= 100;
                }
            }
        }

        return false;
    }
    private void RestoreRaidDisplay()
    {
        if (activeCard == null || activeDungeon == null)
            return;

        activeCard.SetState(
            DungeonCardUI.DungeonState.Active
        );

        switch (phase)
        {
            case RaidPhase.Gathering:

                int required =
                    activeDungeon.RequiredAdventurers;

                activeCard.SetRaidDisplay(
                    $"Сбор: {participants.Count}/{required}",
                    (float)participants.Count /
                    Mathf.Max(1, required)
                );

                break;

            case RaidPhase.Departing:

                activeCard.SetRaidDisplay(
                    "Отправление",
                    1f
                );

                break;

            case RaidPhase.InRaid:

                float fill =
                    remainingTime /
                    Mathf.Max(
                        1f,
                        activeDungeon.DurationSeconds
                    );

                activeCard.SetRaidDisplay(
                    FormatTimer(remainingTime),
                    Mathf.Clamp01(fill)
                );

                break;

            case RaidPhase.Returning:

                activeCard.SetRaidDisplay(
                    "Возвращение",
                    0f
                );

                break;
        }
    }
    public bool LoadRaidSaveData(
    DungeonRaidSaveData data,
    AdventurerManager adventurerManager)
    {
        if (RaidInProgress ||
            participants.Count != 0 ||
            adventurerManager == null)
        {
            return false;
        }

        AdventurerGroupSaveData adventurerData =
            adventurerManager.GetAdventurerGroupSaveData();

        if (!ValidateRaidSaveData(data, adventurerData))
        {
            Debug.LogError(
                "Некорректные данные активного рейда."
            );

            return false;
        }

        // Если активного рейда не было.
        if (!data.isActive)
        {
            Debug.Log(
                "Активный рейд отсутствует."
            );

            return true;
        }

        DungeonCardUI card =
            FindDungeonCardById(data.dungeonId);

        if (card == null ||
            card.State !=
                DungeonCardUI.DungeonState.Available)
        {
            Debug.LogError(
                "Сохранённый данж недоступен."
            );

            return false;
        }

        if (!System.Enum.TryParse<RaidPhase>(
                data.phase,
                out RaidPhase savedPhase))
        {
            return false;
        }

        // Сначала собираем участников во временный список.
        List<AdventurerMovement> restoredParticipants =
            new List<AdventurerMovement>();

        foreach (string bedroomId
                 in data.participantBedroomIds)
        {
            AdventurerMovement adventurer =
                adventurerManager.FindResidentByBedroomId(
                    bedroomId
                );

            if (adventurer == null ||
                !adventurer.IsInitializedResident ||
                !adventurer.IsReservedForDungeonRaid)
            {
                Debug.LogError(
                    "Не удалось найти участника рейда: " +
                    bedroomId
                );

                return false;
            }

            restoredParticipants.Add(adventurer);
        }

        // Восстанавливаем данные только после проверок.
        activeCard = card;
        activeDungeon = card.Definition;

        participants.Clear();
        participants.AddRange(restoredParticipants);

        remainingTime = data.remainingTime;
        phaseTimer = data.phaseTimer;
        phase = savedPhase;

        // Восстанавливаем интерфейс.
        RestoreRaidDisplay();

        Debug.Log(
            "Активный рейд восстановлен: " +
            activeDungeon.DungeonName +
            " | Стадия: " + phase +
            " | Участников: " + participants.Count +
            " | Осталось времени: " +
            remainingTime.ToString("F2") +
            " | Таймер стадии: " +
            phaseTimer.ToString("F2")
        );

        return true;
    }
    public DungeonRaidSaveData GetRaidSaveData()
    {
        DungeonRaidSaveData data =
            new DungeonRaidSaveData();

        data.isActive = RaidInProgress;
        data.phase = phase.ToString();
        data.remainingTime = remainingTime;
        data.phaseTimer = phaseTimer;

        // Если активного рейда нет.
        if (!RaidInProgress)
        {
            data.dungeonId = string.Empty;
            data.remainingTime = 0f;
            data.phaseTimer = 0f;
            data.participantBedroomIds = new string[0];

            return data;
        }

        // Проверяем данные активного подземелья.
        if (activeDungeon == null ||
            activeCard == null ||
            string.IsNullOrWhiteSpace(
                activeDungeon.DungeonId))
        {
            Debug.LogError(
                "Не удалось получить данные активного рейда."
            );

            return null;
        }

        data.dungeonId = activeDungeon.DungeonId;

        List<string> participantIds =
            new List<string>();

        HashSet<string> uniqueIds =
            new HashSet<string>();

        foreach (AdventurerMovement adventurer in participants)
        {
            if (adventurer == null ||
                !adventurer.IsInitializedResident ||
                !adventurer.IsReservedForDungeonRaid)
            {
                Debug.LogError(
                    "Некорректный участник активного рейда."
                );

                return null;
            }

            string bedroomId = adventurer.BedroomSaveId;

            if (string.IsNullOrWhiteSpace(bedroomId) ||
                !uniqueIds.Add(bedroomId))
            {
                Debug.LogError(
                    "Некорректный идентификатор участника рейда."
                );

                return null;
            }

            participantIds.Add(bedroomId);
        }

        data.participantBedroomIds =
            participantIds.ToArray();

        return data;
    }
    public DungeonSaveData[] GetDungeonSaveData()
    {
        if (!HasValidDungeonReferences())
            return null;

        return new DungeonSaveData[]
        {
        new DungeonSaveData
        {
            dungeonId = firstDungeon.Definition.DungeonId,
            progressPercent = firstDungeon.ProgressPercent
        },

        new DungeonSaveData
        {
            dungeonId = secondDungeon.Definition.DungeonId,
            progressPercent = secondDungeon.ProgressPercent
        }
        };
    }
    private bool HasValidDungeonReferences()
    {
        return firstDungeon != null &&
               secondDungeon != null &&
               firstDungeon.Definition != null &&
               secondDungeon.Definition != null &&
               !string.IsNullOrWhiteSpace(
                   firstDungeon.Definition.DungeonId) &&
               !string.IsNullOrWhiteSpace(
                   secondDungeon.Definition.DungeonId) &&
               firstDungeon.Definition.DungeonId !=
                   secondDungeon.Definition.DungeonId;
    }
    public bool ValidateDungeonSaveData(
    DungeonSaveData[] savedDungeons)
    {
        if (!HasValidDungeonReferences())
            return false;

        if (savedDungeons == null ||
            savedDungeons.Length != 2)
            return false;

        HashSet<string> loadedIds = new HashSet<string>();

        string firstId = firstDungeon.Definition.DungeonId;
        string secondId = secondDungeon.Definition.DungeonId;

        int firstProgress = 0;
        int secondProgress = 0;

        foreach (DungeonSaveData data in savedDungeons)
        {
            if (data == null ||
                string.IsNullOrWhiteSpace(data.dungeonId) ||
                data.progressPercent < 0 ||
                data.progressPercent > 100)
            {
                return false;
            }

            if (!loadedIds.Add(data.dungeonId))
                return false;

            if (data.dungeonId == firstId)
            {
                firstProgress = data.progressPercent;
            }
            else if (data.dungeonId == secondId)
            {
                secondProgress = data.progressPercent;
            }
            else
            {
                return false;
            }
        }

        // Второй данж не может иметь прогресс,
        // если первый ещё не пройден.
        if (firstProgress < 100 && secondProgress > 0)
            return false;

        return true;
    }
    public void LoadDungeonSaveData(
    DungeonSaveData[] savedDungeons)
    {
        if (RaidInProgress)
            return;

        if (!ValidateDungeonSaveData(savedDungeons))
            return;

        foreach (DungeonSaveData data in savedDungeons)
        {
            if (data.dungeonId ==
                firstDungeon.Definition.DungeonId)
            {
                firstDungeon.SetProgress(
                    data.progressPercent
                );
            }
            else if (data.dungeonId ==
                     secondDungeon.Definition.DungeonId)
            {
                secondDungeon.SetProgress(
                    data.progressPercent
                );
            }
        }

        firstDungeon.SetState(
            DungeonCardUI.DungeonState.Available
        );

        secondDungeon.SetState(
            firstDungeon.ProgressPercent >= 100
                ? DungeonCardUI.DungeonState.Available
                : DungeonCardUI.DungeonState.Locked
        );

        firstDungeon.SetRaidDisplay("", 0f);
        secondDungeon.SetRaidDisplay("", 0f);

        firstDungeon.RefreshDungeonData();
        secondDungeon.RefreshDungeonData();

        Debug.Log("Прогресс данжей восстановлен.");
    }

    private void CheckDungeonUnlocks()
    {
        if (firstDungeon == null ||
            secondDungeon == null)
        {
            return;
        }

        if (firstDungeon.ProgressPercent >= 100 &&
            secondDungeon.State ==
            DungeonCardUI.DungeonState.Locked)
        {
            secondDungeon.SetState(
                DungeonCardUI.DungeonState.Available
            );

            secondDungeon.RefreshDungeonData();

            Debug.Log(
                "Открыто новое подземелье: " +
                secondDungeon.Definition.DungeonName
            );
        }
    }

    private void ResetRaid()
    {
        if (activeCard != null)
        {
            activeCard.SetState(
                DungeonCardUI.DungeonState.Available
            );

            activeCard.RefreshDungeonData();
        }

        participants.Clear();

        activeCard = null;
        activeDungeon = null;

        remainingTime = 0f;
        phaseTimer = 0f;

        phase = RaidPhase.Idle;
        CheckDungeonUnlocks();
    }

    private void OnDisable()
    {
        if (RaidInProgress)
            CancelRaid("Менеджер рейдов отключён.");
    }

    private string FormatTimer(float seconds)
    {
        int total = Mathf.CeilToInt(seconds);

        int hours = total / 3600;
        int minutes = (total % 3600) / 60;
        int secs = total % 60;

        return $"{hours:00}:{minutes:00}:{secs:00}";
    }
    [ContextMenu("TEST - Получить данные активного рейда")]
    private void TestRaidSaveData()
    {
        if (!Application.isPlaying)
            return;

        DungeonRaidSaveData data =
            GetRaidSaveData();

        if (data == null)
        {
            Debug.LogError(
                "Ошибка получения данных рейда."
            );

            return;
        }

        string json = JsonUtility.ToJson(data, true);

        Debug.Log(
            "Данные активного рейда:\n" + json
        );
    }
}
