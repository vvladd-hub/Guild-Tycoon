using UnityEngine;
using System.Collections.Generic;

public class AdventurerMovement : MonoBehaviour
{
    [Header("Обслуживание в помещениях")]
    [SerializeField] private RoomServiceManager tavernService;
    [SerializeField] private RoomServiceManager hospitalService;
    [Header("Точки")]
    [SerializeField] private Transform bedroomPoint;
    [SerializeField] private Transform tavernPoint;
    [SerializeField] private RoomUpgradeData tavernUpgradeData;
    [SerializeField] private Transform receptionPoint;
    [SerializeField] private Transform missionExitPoint;
    [SerializeField] private Transform hospitalPoint;
    [SerializeField] private RoomUpgradeData hospitalUpgradeData;
    [SerializeField] private Transform guildExitPoint;

    [Header("Жилая комната")]
    [SerializeField] private BedroomRoom bedroomRoom;

    [Header("Тренировочный зал")]
    [SerializeField] private TrainingRoom trainingRoom;


    [Header("Доска объявлений")]
    [SerializeField] private Transform missionBoardPoint;

    [Min(0f)]
    [SerializeField] private float missionBoardWaitTime = 2f;

    [SerializeField] private MissionBoard missionBoard;

    private MissionBoard.MissionData selectedMission;



    [Header("Общая регистрация")]
    [SerializeField] private ReceptionManager receptionManager;
    [SerializeField] private RoomUpgradeData receptionUpgradeData;
    private Transform contractServicePoint;
    private Transform returnServicePoint;


    [Header("Игровое время")]
    [SerializeField] private TimeManager timeManager;

    [Header("Движение")]
    [SerializeField] private float speed = 2f;

    [Header("Время")]
    [SerializeField] private float bedroomWaitTime = 2f;
    [SerializeField] private float tavernWaitTime = 2f;
    [SerializeField] private float receptionWaitTime = 1f;
    [SerializeField] private float missionTime = 5f;
    [SerializeField] private float treatmentTime = 4f;

    [Header("Ранения")]
    [Range(0f, 1f)]
    [SerializeField] private float injuryChance = 0.5f;

    [Header("Проживание")]
    [SerializeField] private float residenceTime = 30f;
    [SerializeField] private float packingTime = 3f;
    public GuildAction GetIndicatorAction(out float progress)
    {
        progress = -1;
        if (!residentInitialized || raidVisualsHidden || navigationHalted) return GuildAction.None;
        switch (currentState)
        {
            case AdventurerState.InTraining when trainingRoom:
                progress = Fraction(trainingRoom.TrainingTime);
                return GuildAction.Train;
            case AdventurerState.InTreatment:
                progress = Fraction(GetHospitalTreatmentTime());
                return GuildAction.Heal;
            case AdventurerState.InTavern:
                progress = Fraction(GetTavernWaitTime());
                return GuildAction.Eat;
            case AdventurerState.ChoosingMission:
                progress = Fraction(missionBoardWaitTime);
                return GuildAction.Choose;
            case AdventurerState.Resting:
                progress = Fraction(RestDuration);
                return GuildAction.Rest;
            case AdventurerState.Sleeping:
                return GuildAction.Sleep;
            default:
                return GuildAction.None;
        }
    }

    public GuildAction GetStaffAction(out float progress)
    {
        if (currentState == AdventurerState.TakingContract || currentState == AdventurerState.TurningInContract)
        {
            progress = Fraction(GetReceptionWaitTime());
            return GuildAction.Reception;
        }
        return GetIndicatorAction(out progress) switch
        {
            GuildAction.Heal => GuildAction.Medic,
            GuildAction.Eat => GuildAction.Cook,
            _ => GuildAction.None
        };
    }

    private float RestDuration => bedroomRoom ? bedroomRoom.GetRestTime(bedroomWaitTime) : bedroomWaitTime;
    private float Fraction(float duration) => duration > 0 ? Mathf.Clamp01(timer / duration) : -1;

    [Header("Экономика")]
    [SerializeField] private EconomyManager economyManager;
    [SerializeField] private int missionReward = 100;
    [SerializeField] private int treatmentCost = 50;

    private float timer = 0f;
    private float residenceTimer = 0f;
    // Восстановление незавершённого обслуживания.
    private bool hasPendingServiceProgress = false;
    private float pendingServiceProgress = 0f;
    private bool wantsToLeave = false;

    // Проходил ли авантюрист тренировку в текущий игровой день.
    private bool trainedToday = false;

    private bool wasNight = false;


    [Header("Ночная работа (тест)")]
    [SerializeField] private bool testNightWorker = false;

    public bool CanWorkAtNight
    {
        get
        {
            return isActiveAndEnabled && !wantsToLeave;
        }
    }

    // TimeManager назначает ночную работу.
    public void SetNightWorker(bool selected)
    {
        testNightWorker = selected;
    }


    // Сколько ночных контрактов выполнено.
    private int nightContractsCompleted = 0;

    private bool currentContractIsNight = false;

    private bool currentCycleIsNight = false;


    // Максимальное число контрактов за ночь.
    private int nightContractLimit = 2;

    // Проверяем, достигнут ли лимит.
    private bool nightContractCompleted
    {
        get { return nightContractsCompleted >= nightContractLimit; }
    }


    // Реальное время текущего задания после бонуса тренировочного зала.
    private float currentMissionDuration = 0f;

    [Header("Участие в рейдах")]
    private DungeonRaidParticipant dungeonRaidParticipant;
    private bool residentInitialized = false;
    private bool navigationHalted;
    private bool resumeServiceOnEnable;
    private bool raidVisualsHidden = false;
    private bool pendingRaidInjury = false;
    private readonly List<Renderer> hiddenRaidRenderers =
        new List<Renderer>();
    private readonly List<Collider> disabledRaidColliders =
        new List<Collider>();

    private enum AdventurerState
    {
        GoingToBedroom,
        Resting,
        Sleeping,

        GoingToTraining,
        InTraining,

        GoingToTavern,
        InTavern,

        GoingToMissionBoard,
        ChoosingMission,

        GoingToReceptionForContract,
        TakingContract,

        GoingToMission,
        OnMission,

        ReturningToReception,
        TurningInContract,

        GoingToHospital,
        InTreatment,

        WaitingForDungeonRaid,
        GoingToDungeonRaid,
        OnDungeonRaid,

        GoingToBedroomBeforeLeaving,
        PackingBeforeLeaving,
        GoingToGuildExit
    }

    private AdventurerState currentState =
        AdventurerState.GoingToBedroom;

    private void Awake()
    {
        dungeonRaidParticipant =
            GetComponent<DungeonRaidParticipant>();
    }

    private void Update()
    {
        if (navigationHalted)
            return;

        bool nightNow = timeManager != null && timeManager.IsNight;

        if (nightNow != wasNight)
        {
            wasNight = nightNow;

            if (nightNow)
            {
                // Каждую ночь сбрасываем счётчик.
                nightContractsCompleted = 0;

                // Случайный лимит: 2 или 3 контракта.
                nightContractLimit = Random.Range(2, 4);

                Debug.Log("Авантюрист: сейчас ночь.");

                if (testNightWorker)
                {
                    Debug.Log(
                        "Ночной работник назначен. Лимит контрактов: " +
                        nightContractLimit
                    );
                }
            }
            else
            {
                Debug.Log("Авантюрист: ночь закончилась.");
            }
        }

        UpdateResidence();


        switch (currentState)
        {
            // -------------------------
            // ЖИЛАЯ КОМНАТА
            // -------------------------

            case AdventurerState.GoingToBedroom:

                if (MoveTo(bedroomPoint))
                {
                    currentState = AdventurerState.Resting;
                }

                break;


            case AdventurerState.Resting:

                if (timeManager != null &&
                    timeManager.IsNight &&
                    !wantsToLeave)
                {
                    timer = 0f;

                    if (testNightWorker && !nightContractCompleted)
                    {
                        currentCycleIsNight = true;
                        // Ночной работник идёт за контрактом.
                        // Утреннюю тренировку пропускаем.
                        currentState = AdventurerState.GoingToTavern;

                        Debug.Log("Ночной работник отправился на задание.");
                    }

                    else
                    {
                        currentCycleIsNight = false;

                        currentState = AdventurerState.Sleeping;

                        Debug.Log("Авантюрист лёг спать.");
                    }

                    break;
                }


                if (Wait(RestDuration))
                {
                    currentCycleIsNight = false;
                    // Если авантюрист уже решил уйти,
                    // тренировка ему больше не нужна.
                    if (wantsToLeave)
                    {
                        currentState =
                            AdventurerState.GoingToBedroomBeforeLeaving;
                    }
                    // Если сегодня ещё не тренировался,
                    // обязан сначала пойти в тренировочный зал.
                    else if (!trainedToday && trainingRoom != null)
                    {
                        trainingRoom.JoinQueue(this);

                        currentState =
                            AdventurerState.GoingToTraining;
                    }
                    // Если тренировку сегодня уже прошёл,
                    // продолжает обычный цикл.
                    else
                    {
                        currentState =
                            AdventurerState.GoingToTavern;
                    }
                }

                break;


            case AdventurerState.Sleeping:

                // Если срок проживания закончился,
                // авантюрист начинает собираться.
                if (wantsToLeave)
                {
                    currentState =
                        AdventurerState.GoingToBedroomBeforeLeaving;

                    break;
                }

                // Когда ночь закончилась, просыпаемся.
                if (timeManager == null || !timeManager.IsNight)
                {
                    timer = 0f;

                    currentState = AdventurerState.Resting;

                    Debug.Log("Авантюрист проснулся.");
                }

                break;



            // -------------------------
            // ТРЕНИРОВОЧНЫЙ ЗАЛ
            // -------------------------

            case AdventurerState.GoingToTraining:
                {
                    // Если во время ожидания в очереди
                    // срок проживания закончился,
                    // авантюрист больше не занимает очередь.
                    if (wantsToLeave)
                    {
                        if (trainingRoom != null)
                        {
                            trainingRoom.CancelTraining(this);
                        }

                        ClearPendingServiceProgress();

                        currentState =
                            AdventurerState.GoingToBedroomBeforeLeaving;

                        break;
                    }
                    if (trainingRoom == null)
                    {
                        ClearPendingServiceProgress();

                        currentState =
                            AdventurerState.GoingToTavern;

                        break;
                    }

                    // Проверяем, получил ли авантюрист
                    // свободное тренировочное место.
                    if (trainingRoom.TryGetTrainingPoint(
                            this,
                            out Transform trainingPoint))
                    {
                        // Если место появилось,
                        // идём непосредственно к нему.
                        if (MoveTo(trainingPoint))
                        {
                            currentState =
                                AdventurerState.InTraining;

                            RestorePendingServiceProgress();
                        }
                    }
                    else
                    {
                        // Если мест нет, авантюрист стоит
                        // на своей позиции в очереди.
                        Transform queuePoint =
                            trainingRoom.GetQueuePoint(this);

                        if (queuePoint != null)
                        {
                            MoveTo(queuePoint);
                        }
                    }

                    break;
                }


            case AdventurerState.InTraining:

                if (trainingRoom == null)
                {
                    trainedToday = true;

                    currentState =
                        AdventurerState.GoingToTavern;

                    break;
                }

                if (Wait(trainingRoom.TrainingTime))
                {
                    trainedToday = true;

                    trainingRoom.FinishTraining(this);

                    Debug.Log(
                        "Авантюрист завершил ежедневную тренировку."
                    );

                    // Если срок проживания закончился
                    // непосредственно во время тренировки,
                    // сначала он её заканчивает,
                    // затем идёт собираться.
                    if (wantsToLeave)
                    {
                        currentState =
                            AdventurerState.GoingToBedroomBeforeLeaving;
                    }
                    else
                    {
                        currentState =
                            AdventurerState.GoingToTavern;
                    }
                }

                break;


            // -------------------------
            // ТАВЕРНА
            // -------------------------

            case AdventurerState.GoingToTavern:

                if (MoveToRoomService(tavernService, tavernPoint))
                {
                    currentState =
                        AdventurerState.InTavern;

                    RestorePendingServiceProgress();
                }

                break;


            case AdventurerState.InTavern:

                if (Wait(GetTavernWaitTime()))
                {
                    if (tavernService != null)
                        tavernService.Release(this);
                    // После таверны сначала идём
                    // выбирать задание на доске.
                    currentState =
                        AdventurerState.GoingToMissionBoard;
                }

                break;

            // -------------------------
            // ДОСКА ОБЪЯВЛЕНИЙ
            // -------------------------

            case AdventurerState.GoingToMissionBoard:

                // Подходим к доске объявлений.
                if (MoveTo(missionBoardPoint, 0.58f))
                {
                    timer = 0f;

                    currentState =
                        AdventurerState.ChoosingMission;

                    Debug.Log(
                        "Авантюрист подошёл к доске объявлений."
                    );
                }

                break;



            case AdventurerState.ChoosingMission:

                if (Wait(missionBoardWaitTime))
                {
                    // Получаем случайное задание с доски.
                    if (missionBoard != null)
                    {
                        selectedMission = missionBoard.GetRandomMission();
                    }
                    else
                    {
                        selectedMission = null;

                        Debug.LogWarning(
                            "Авантюрист: доска объявлений не назначена."
                        );
                    }

                    if (selectedMission != null)
                    {
                        Debug.Log(
                            "Авантюрист выбрал задание: " +
                            selectedMission.missionName +
                            " | Время: " +
                            selectedMission.durationSeconds +
                            " сек. | Награда: " +
                            selectedMission.goldReward +
                            " золота."
                        );
                    }

                    // Отправляемся подтверждать контракт.
                    currentState =
                        AdventurerState.GoingToReceptionForContract;
                }

                break;



            // -------------------------
            // ПОЛУЧЕНИЕ КОНТРАКТА
            // -------------------------


            case AdventurerState.GoingToReceptionForContract:
                {
                    if (receptionManager == null)
                    {
                        Debug.LogError(
                            "У авантюриста не назначен ReceptionManager."
                        );
                        break;
                    }

                    // Если стойка уже назначена,
                    // направляемся к ней.
                    if (contractServicePoint != null)
                    {
                        if (MoveTo(contractServicePoint))
                        {
                            timer = 0f;

                            currentState =
                                AdventurerState.TakingContract;

                            RestorePendingServiceProgress();
                        }

                        break;
                    }

                    // Пытаемся встать в общую очередь.
                    // Если мест нет, ожидаем свободного места.
                    if (!receptionManager.TryJoinQueue(this))
                        break;

                    // Получаем свою позицию в очереди.
                    Transform queuePoint =
                        receptionManager.GetQueuePoint(this);

                    if (queuePoint == null)
                        break;

                    // Двигаемся к своему месту.
                    if (MoveTo(queuePoint, 0.09f))
                    {
                    transform.rotation = queuePoint.rotation;
                        // Только первый в очереди может
                        // занять свободную стойку.
                        if (receptionManager.TryStartService(
                            this,
                            out Transform servicePoint))
                        {
                            contractServicePoint = servicePoint;

                            Debug.Log(
                                "Авантюрист направляется получать контракт."
                            );
                        }
                    }

                    break;
                }




            case AdventurerState.TakingContract:

                if (Wait(GetReceptionWaitTime()))
                {
                    // Запоминаем, получен ли контракт ночью.
                    currentContractIsNight = currentCycleIsNight;


                    // Контракт получен.
                    // Освобождаем стойку для следующего.
                    if (receptionManager != null)
                    {
                        receptionManager.FinishService(this);
                    }

                    contractServicePoint = null;

                    currentState =
                        AdventurerState.GoingToMission;
                }

                break;



            // -------------------------
            // ОБЫЧНОЕ ЗАДАНИЕ
            // -------------------------

            case AdventurerState.GoingToMission:

                if (MoveTo(missionExitPoint, 0.58f))
                {
                    // Сначала берём базовое время задания.

                    float baseDuration = selectedMission != null
                        ? selectedMission.durationSeconds
                        : missionTime;

                    currentMissionDuration = baseDuration;


                    // Если ежедневная тренировка пройдена,
                    // уровень тренировочного зала
                    // уменьшает время задания.

                    if (trainedToday && trainingRoom != null)
                    {
                        currentMissionDuration =
                            trainingRoom.GetMissionDuration(
                                baseDuration
                            );
                    }


                    Debug.Log(
                        "Время выполнения задания: " +
                        currentMissionDuration +
                        " сек."
                    );

                    currentState =
                        AdventurerState.OnMission;
                }

                break;


            case AdventurerState.OnMission:

                if (Wait(currentMissionDuration))
                {
                    currentState =
                        AdventurerState.ReturningToReception;
                }

                break;


            // -------------------------
            // СДАЧА КОНТРАКТА
            // -------------------------


            case AdventurerState.ReturningToReception:
                {
                    if (receptionManager == null)
                        break;

                    // Если стойка уже назначена,
                    // направляемся непосредственно к ней.
                    if (returnServicePoint != null)
                    {
                        if (MoveTo(returnServicePoint))
                        {
                            timer = 0f;

                            currentState =
                                AdventurerState.TurningInContract;

                            RestorePendingServiceProgress();
                        }

                        break;
                    }

                    // Пытаемся встать в общую очередь.
                    // Если очередь заполнена, просто ждём.
                    if (!receptionManager.TryJoinQueue(this))
                        break;

                    // Получаем место в очереди.
                    Transform queuePoint =
                        receptionManager.GetQueuePoint(this);

                    if (queuePoint == null)
                        break;

                    // Двигаемся к своему месту ожидания.
                    if (MoveTo(queuePoint, 0.09f))
                    {
                    transform.rotation = queuePoint.rotation;
                        // Только первый в очереди может
                        // получить свободную стойку.
                        if (receptionManager.TryStartService(
                            this,
                            out Transform servicePoint))
                        {
                            returnServicePoint = servicePoint;

                            Debug.Log(
                                "Авантюрист направляется сдавать контракт."
                            );
                        }
                    }

                    break;
                }



            case AdventurerState.TurningInContract:

                if (Wait(GetReceptionWaitTime()))
                {
                    GiveMissionReward();
                    if (PlayerTaskManager.Instance != null)
                    {
                        PlayerTaskManager.Instance.ReportProgress(
                            PlayerTaskType.CompleteContracts,
                            1
                        );
                    }
                    selectedMission = null;

                    // Контракт сдан, награда начислена.
                    // Освобождаем регистрационную стойку.
                    if (receptionManager != null)
                    {
                        receptionManager.FinishService(this);
                    }

                    returnServicePoint = null;



                    if (currentContractIsNight)
                    {
                        nightContractsCompleted++;

                        Debug.Log(
                            "Ночных контрактов выполнено: " +
                            nightContractsCompleted + "/" +
                            nightContractLimit
                        );

                        // Контракт сдан, сбрасываем отметку.
                        currentContractIsNight = false;
                    }

                    bool injuredAfterContract =
                        IsInjured() || pendingRaidInjury;

                    pendingRaidInjury = false;

                    if (injuredAfterContract)

                    {
                        Debug.Log(
                            "Авантюрист получил ранение."
                        );

                        currentState =
                            AdventurerState.GoingToHospital;
                    }
                    else if (wantsToLeave)
                    {
                        currentState =
                            AdventurerState.GoingToBedroomBeforeLeaving;
                    }
                    else
                    {
                        Debug.Log(
                            "Авантюрист вернулся без ранений."
                        );

                        currentState =
                            AdventurerState.GoingToBedroom;
                    }
                }

                break;


            // -------------------------
            // МЕДПУНКТ
            // -------------------------

            case AdventurerState.GoingToHospital:

                if (MoveToRoomService(hospitalService, hospitalPoint))
                {
                    currentState =
                        AdventurerState.InTreatment;

                    RestorePendingServiceProgress();
                }

                break;


            case AdventurerState.InTreatment:

                if (Wait(
                    GetHospitalTreatmentTime(),
                    GetHospitalTreatmentSpeed()))
                {
                    if (hospitalService != null)
                        hospitalService.Release(this);
                    PayForTreatment();

                    Debug.Log(
                        "Лечение завершено."
                    );

                    if (wantsToLeave)
                    {
                        currentState =
                            AdventurerState.GoingToBedroomBeforeLeaving;
                    }
                    else
                    {
                        currentState =
                            AdventurerState.GoingToBedroom;
                    }
                }

                break;



            // -------------------------
            // РЕЙДЫ В ДАНЖИ
            // -------------------------

            case AdventurerState.WaitingForDungeonRaid:

                // Ожидаем начала рейда у своей спальни.
                MoveTo(bedroomPoint);
                break;


            case AdventurerState.GoingToDungeonRaid:

                if (MoveTo(missionExitPoint, 0.58f))
                {
                    currentState =
                        AdventurerState.OnDungeonRaid;

                    HideForDungeonRaid();

                    Debug.Log(
                        "Авантюрист покинул гильдию для рейда."
                    );
                }

                break;


            case AdventurerState.OnDungeonRaid:

                // Ожидаем завершения рейда менеджером.
                // Обычный игровой цикл приостановлен.
                break;

            // -------------------------
            // УХОД ИЗ ГИЛЬДИИ
            // -------------------------

            case AdventurerState.GoingToBedroomBeforeLeaving:

                if (MoveTo(bedroomPoint))
                {
                    currentState =
                        AdventurerState.PackingBeforeLeaving;
                }

                break;


            case AdventurerState.PackingBeforeLeaving:

                if (Wait(packingTime))
                {
                    currentState =
                        AdventurerState.GoingToGuildExit;
                }

                break;


            case AdventurerState.GoingToGuildExit:

                if (MoveTo(guildExitPoint, 0.58f))
                {
                    if (bedroomRoom != null)
                    {
                        // Освобождаем комнату после
                        // физического ухода авантюриста.
                        bedroomRoom.Release();
                    }

                    // После ухода убираем жильца из системы времени.
                    if (timeManager != null)
                    {
                        timeManager.UnregisterAdventurer(this);
                    }

                    gameObject.SetActive(false);
                }

                break;
        }
    }


    // ==========================================
    // ДВИЖЕНИЕ
    // ==========================================
    private bool MoveToRoomService(
    RoomServiceManager service,
    Transform fallbackPoint)
    {
        if (service == null)
            return MoveTo(fallbackPoint);

        if (service.TryGetServicePoint(
            this,
            out Transform servicePoint))
        {
            return MoveTo(servicePoint);
        }

        Transform queuePoint =
            service.GetQueuePoint(this);

        if (queuePoint != null)
            MoveTo(queuePoint);

        return false;
    }

    private bool MoveTo(Transform target, float tolerance = GuildCharacterNavigation.DefaultArrivalTolerance)
    {
        var navigation = GetComponent<GuildCharacterNavigation>();
        if (navigation.MoveTo(target, speed, tolerance))
            return true;
        if (navigation.Failed)
        {
            navigationHalted = true;
            ReleaseServiceRequests();
        }
        return false;
    }

    private void OnEnable()
    {
        if (!resumeServiceOnEnable)
            return;

        resumeServiceOnEnable = false;
        navigationHalted = false;
        GetComponent<GuildCharacterNavigation>().CancelRoute();
        RestoreInterruptedService();
    }

    private void OnDisable()
    {
        resumeServiceOnEnable = residentInitialized;
        if (TryGetComponent<GuildCharacterNavigation>(out var navigation))
            navigation.CancelRoute();
        ReleaseServiceRequests();
    }

    private void ReleaseServiceRequests()
    {
        contractServicePoint = null;
        returnServicePoint = null;
        if (trainingRoom != null)
            trainingRoom.CancelTraining(this);
        if (receptionManager != null)
            receptionManager.CancelRequest(this);
        if (tavernService != null)
            tavernService.Release(this);
        if (hospitalService != null)
            hospitalService.Release(this);
    }


    // ==========================================
    // ОЖИДАНИЕ
    // ==========================================

    private float GetTavernWaitTime()
    {
        if (tavernUpgradeData == null)
            return tavernWaitTime;

        return tavernUpgradeData.GetTimeSeconds(
            tavernUpgradeData.Level
        );
    }

    private float GetHospitalTreatmentTime()
    {
        if (hospitalUpgradeData == null)
            return treatmentTime;

        return hospitalUpgradeData.GetTimeSeconds(
            hospitalUpgradeData.Level
        );
    }
    private float GetHospitalTreatmentSpeed()
    {
        if (SpecialContractManager.Instance == null)
            return 1f;

        float timeMultiplier =
            SpecialContractManager.Instance.TreatmentTimeMultiplier;

        return 1f / Mathf.Max(0.1f, timeMultiplier);
    }

    private float GetReceptionWaitTime()
    {
        if (receptionUpgradeData == null)
            return receptionWaitTime;

        return receptionUpgradeData.GetTimeSeconds(
            receptionUpgradeData.Level
        );
    }
    private void RestorePendingServiceProgress()
    {
        if (!hasPendingServiceProgress)
            return;

        timer = pendingServiceProgress;

        hasPendingServiceProgress = false;
        pendingServiceProgress = 0f;

        Debug.Log(
            "Прогресс обслуживания восстановлен: " +
            timer.ToString("F2") +
            " сек."
        );
    }

    private void ClearPendingServiceProgress()
    {
        hasPendingServiceProgress = false;
        pendingServiceProgress = 0f;
    }
    private bool Wait(float duration, float speedMultiplier = 1f)
    {
        timer += Time.deltaTime * speedMultiplier;

        if (timer >= duration)
        {
            timer = 0f;
            return true;
        }

        return false;
    }


    // ==========================================
    // РАНЕНИЕ
    // ==========================================

    private bool IsInjured()
    {
        float chance = injuryChance;

        if (SpecialContractManager.Instance != null)
        {
            chance *= SpecialContractManager
                .Instance.InjuryChanceMultiplier;
        }

        chance = Mathf.Clamp01(chance);

        return chance >= 1f ||
            (chance > 0f && Random.value < chance);
    }


    // ==========================================
    // ПРОЖИВАНИЕ
    // ==========================================

    private void UpdateResidence()
    {
        if (dungeonRaidParticipant != null &&
    dungeonRaidParticipant.IsReservedForRaid)
        {
            return;
        }

        if (wantsToLeave)
            return;

        residenceTimer += Time.deltaTime;

        if (residenceTimer >= residenceTime)
        {
            wantsToLeave = true;

            if (TryGetComponent<CharacterIndicator>(out var indicator))
                indicator.ShowEmotion(GuildEmotion.Leave);

            Debug.Log(
                "Авантюрист собирается покинуть гильдию."
            );
        }
    }
    // ==========================================
    // СИСТЕМА СОХРАНЕНИЙ
    // ==========================================

    public bool IsInitializedResident =>
        isActiveAndEnabled && residentInitialized;
    public string BedroomSaveId
    {
        get
        {
            if (bedroomRoom == null)
                return string.Empty;

            RoomUpgradeData roomData =
                bedroomRoom.GetComponent<RoomUpgradeData>();

            return roomData != null
                ? roomData.SaveId
                : string.Empty;
        }
    }

    public bool IsReservedForDungeonRaid =>
        dungeonRaidParticipant != null &&
        dungeonRaidParticipant.IsReservedForRaid;
    public AdventurerSaveData GetAdventurerSaveData()
    {
        if (!IsInitializedResident || bedroomRoom == null)
            return null;

        RoomUpgradeData roomData =
            bedroomRoom.GetComponent<RoomUpgradeData>();

        if (roomData == null ||
            string.IsNullOrWhiteSpace(roomData.SaveId))
        {
            Debug.LogError(
                "Не найден идентификатор спальни."
            );

            return null;
        }

        AdventurerSaveData data =
            new AdventurerSaveData();

        // Проживание.
        data.bedroomId = roomData.SaveId;
        if (TryGetComponent<GuildCharacterVisual>(out var visual))
            data.visualClass = (int)visual.ClassId;
        data.residenceTime = residenceTime;
        data.residenceTimer = residenceTimer;
        data.wantsToLeave = wantsToLeave;

        // Положение.
        data.position = transform.position;
        data.rotation = transform.rotation;

        // Текущее действие.
        data.currentState = currentState.ToString();
        data.timer = timer;
        data.hasPendingServiceProgress =
            hasPendingServiceProgress;

        data.pendingServiceProgress =
            pendingServiceProgress;
        // Тренировка.
        data.trainedToday = trainedToday;

        // Ночная работа.
        data.wasNight = wasNight;
        data.nightWorker = testNightWorker;
        data.nightContractsCompleted =
            nightContractsCompleted;

        data.nightContractLimit = nightContractLimit;
        data.currentContractIsNight = currentContractIsNight;
        data.currentCycleIsNight = currentCycleIsNight;

        // Обычный контракт.
        data.currentMissionDuration =
            currentMissionDuration;
        data.hasSelectedMission = selectedMission != null;
        if (selectedMission != null)
        {
            data.selectedMission =
                new MissionBoard.MissionData
                {
                    missionName =
                        selectedMission.missionName,

                    durationSeconds =
                        selectedMission.durationSeconds,

                    goldReward =
                        selectedMission.goldReward
                };
        }

        // Рейды.
        data.pendingRaidInjury = pendingRaidInjury;

        data.reservedForRaid =
            dungeonRaidParticipant != null &&
            dungeonRaidParticipant.IsReservedForRaid;

        data.raidVisualsHidden = raidVisualsHidden;

        return data;
    }
    public static bool ValidateSavedRaidState(
    AdventurerSaveData data)
    {
        if (data == null)
            return false;

        if (!System.Enum.TryParse<AdventurerState>(
                data.currentState,
                out AdventurerState state) ||
            !System.Enum.IsDefined(
                typeof(AdventurerState),
                state))
        {
            return false;
        }

        bool isRaidState =
            state == AdventurerState.WaitingForDungeonRaid ||
            state == AdventurerState.GoingToDungeonRaid ||
            state == AdventurerState.OnDungeonRaid;

        // Рейдовое состояние должно соответствовать
        // наличию резервирования.
        if (data.reservedForRaid != isRaidState)
            return false;

        // Модель скрывается только после выхода из гильдии.
        bool shouldBeHidden =
            state == AdventurerState.OnDungeonRaid;

        if (data.raidVisualsHidden != shouldBeHidden)
            return false;

        return true;
    }
    public bool RestoreResidentData(AdventurerSaveData data)
    {
        if (data == null || !residentInitialized)
            return false;

        if (!System.Enum.TryParse<AdventurerState>(
                data.currentState,
                out AdventurerState restoredState) ||
            !System.Enum.IsDefined(
                typeof(AdventurerState),
                restoredState))
        {
            Debug.LogError(
                "Неизвестное состояние авантюриста: " +
                data.currentState
            );

            return false;
        }

        // Проверяем состояние участника рейда.
        if (!ValidateSavedRaidState(data))
        {
            Debug.LogError(
                "Некорректное состояние участника рейда."
            );

            return false;
        }

        if (data.reservedForRaid &&
            (dungeonRaidParticipant == null ||
             missionExitPoint == null ||
             bedroomPoint == null))
        {
            Debug.LogError(
                "Отсутствуют необходимые компоненты участника рейда."
            );

            return false;
        }

        // Проживание.
        residenceTime = data.residenceTime;
        residenceTimer = data.residenceTimer;
        wantsToLeave = data.wantsToLeave;

        // Положение.
        GetComponent<GuildCharacterNavigation>().Suspend();
        navigationHalted = false;
        transform.position = data.position;
        transform.rotation = data.rotation;

        // Текущее действие.
        currentState = restoredState;
        timer = data.timer;
        hasPendingServiceProgress =
            data.hasPendingServiceProgress;

        pendingServiceProgress =
            data.pendingServiceProgress;
        // Ежедневная тренировка.
        trainedToday = data.trainedToday;

        // Ночная работа.
        wasNight = data.wasNight;
        testNightWorker = data.nightWorker;
        nightContractsCompleted = data.nightContractsCompleted;
        nightContractLimit = data.nightContractLimit;
        currentContractIsNight = data.currentContractIsNight;
        currentCycleIsNight = data.currentCycleIsNight;

        // Обычный контракт.
        currentMissionDuration = data.currentMissionDuration;

        selectedMission = null;

        if (data.hasSelectedMission &&
            data.selectedMission != null)
        {
            selectedMission = new MissionBoard.MissionData
            {
                missionName = data.selectedMission.missionName,
                durationSeconds = data.selectedMission.durationSeconds,
                goldReward = data.selectedMission.goldReward
            };
        }

        // Отложенное ранение.
        pendingRaidInjury = data.pendingRaidInjury;
        // Восстанавливаем резервирование для рейда.
        if (dungeonRaidParticipant != null)
        {
            dungeonRaidParticipant.RestoreReservation(
                data.reservedForRaid
            );
        }

        // Восстанавливаем видимость персонажа.
        if (data.raidVisualsHidden)
        {
            HideForDungeonRaid();
        }
        else
        {
            ShowAfterDungeonRaid();
            if (!GetComponent<GuildCharacterNavigation>().EnsureAgent())
                Debug.LogWarning("Сохранённая позиция авантюриста находится вне NavMesh.", this);
        }

        if (data.reservedForRaid)
        {
            Debug.Log(
                "Участник рейда восстановлен: " +
                BedroomSaveId +
                " | Состояние: " +
                currentState +
                " | Модель скрыта: " +
                raidVisualsHidden
            );
        }
        // Индикатор ухода.
        if (TryGetComponent<CharacterIndicator>(out var indicator))
            indicator.ShowEmotion(GuildEmotion.None);

        resumeServiceOnEnable = false;
        RestoreInterruptedService();

        Debug.Log(
            "Состояние авантюриста восстановлено: " +
            currentState +
            " | Таймер: " + timer +
            " | Проживание: " +
            residenceTimer + "/" + residenceTime
        );

        return true;
    }
    private void RestoreInterruptedService()
    {
        // Временное восстановление состояний обслуживания.
        // Восстанавливаем незавершённое обслуживание.
        switch (currentState)
        {
            case AdventurerState.InTraining:

                hasPendingServiceProgress = true;
                pendingServiceProgress = timer;

                goto case AdventurerState.GoingToTraining;

            case AdventurerState.GoingToTraining:

                if (trainingRoom != null)
                {
                    trainingRoom.JoinQueue(this);

                    currentState =
                        AdventurerState.GoingToTraining;
                }
                else
                {
                    currentState =
                        AdventurerState.GoingToTavern;

                    ClearPendingServiceProgress();
                }

                timer = 0f;
                break;

            case AdventurerState.InTavern:

                hasPendingServiceProgress = true;
                pendingServiceProgress = timer;

                currentState =
                    AdventurerState.GoingToTavern;

                timer = 0f;
                break;

            case AdventurerState.TakingContract:

                hasPendingServiceProgress = true;
                pendingServiceProgress = timer;

                currentState =
                    AdventurerState.GoingToReceptionForContract;

                timer = 0f;
                break;

            case AdventurerState.TurningInContract:

                hasPendingServiceProgress = true;
                pendingServiceProgress = timer;

                currentState =
                    AdventurerState.ReturningToReception;

                timer = 0f;
                break;

            case AdventurerState.InTreatment:

                hasPendingServiceProgress = true;
                pendingServiceProgress = timer;

                currentState =
                    AdventurerState.GoingToHospital;

                timer = 0f;
                break;
        }

    }

    public bool InitializeBedroom(BedroomRoom room)
    {
        if (room == null || room.ArrivalPoint == null)
        {
            Debug.LogError(
                "Не удалось назначить жилую комнату."
            );

            return false;
        }

        // Назначаем собственную комнату.
        bedroomRoom = room;
        bedroomPoint = room.ArrivalPoint;
        residentInitialized = true;

        // Начинаем обычный жизненный цикл.
        currentState = AdventurerState.GoingToBedroom;

        timer = 0f;
        residenceTimer = 0f;
        pendingRaidInjury = false;

        Debug.Log(
            "Авантюрист начал проживание в комнате: " +
            room.name
        );


        // Регистрируем нового жильца в системе времени.
        if (timeManager != null)
        {
            timeManager.RegisterAdventurer(this);
        }
        else
        {
            Debug.LogWarning(
                "У авантюриста не назначен TimeManager."
            );
        }

        return true;
    }

    public string GetRaidDebugInfo()
    {
        return
            $"Авантюрист: {gameObject.name} | " +
            $"ID: {GetInstanceID()} | " +
            $"Активен: {isActiveAndEnabled} | " +
            $"Заселён: {residentInitialized} | " +
            $"Комната: {bedroomRoom != null} | " +
            $"Точка спальни: {bedroomPoint != null} | " +
            $"Компонент рейда: {dungeonRaidParticipant != null} | " +
            $"Зарезервирован: {dungeonRaidParticipant != null && dungeonRaidParticipant.IsReservedForRaid} | " +
            $"Собирается уходить: {wantsToLeave} | " +
            $"Точка выхода: {missionExitPoint != null} | " +
            $"Срок проживания: {residenceTimer:F1}/{residenceTime} | " +
            $"Состояние: {currentState} | " +
            $"Доступен для рейда: {CanBeRecruitedForDungeonRaid}";
    }

    private void HideForDungeonRaid()
    {
        if (raidVisualsHidden)
            return;

        GetComponent<GuildCharacterNavigation>().Suspend();

        hiddenRaidRenderers.Clear();
        disabledRaidColliders.Clear();

        foreach (Renderer modelRenderer
            in GetComponentsInChildren<Renderer>(true))
        {
            if (modelRenderer.enabled)
            {
                hiddenRaidRenderers.Add(modelRenderer);
                modelRenderer.enabled = false;
            }
        }

        foreach (Collider characterCollider
            in GetComponentsInChildren<Collider>(true))
        {
            if (characterCollider.enabled)
            {
                disabledRaidColliders.Add(characterCollider);
                characterCollider.enabled = false;
            }
        }

        raidVisualsHidden = true;
    }

    private void ShowAfterDungeonRaid()
    {
        if (!raidVisualsHidden)
            return;

        foreach (Renderer modelRenderer in hiddenRaidRenderers)
        {
            if (modelRenderer != null)
                modelRenderer.enabled = true;
        }

        foreach (Collider characterCollider in disabledRaidColliders)
        {
            if (characterCollider != null)
                characterCollider.enabled = true;
        }

        hiddenRaidRenderers.Clear();
        disabledRaidColliders.Clear();

        raidVisualsHidden = false;
    }

    public bool CanBeRecruitedForDungeonRaid
    {
        get
        {
            return isActiveAndEnabled &&
                   residentInitialized &&
                   dungeonRaidParticipant != null &&
                   !dungeonRaidParticipant.IsReservedForRaid &&
                   bedroomRoom != null &&
                   bedroomPoint != null &&
                   missionExitPoint != null &&
                   !wantsToLeave;
        }
    }

    // Можно ли сейчас выбрать авантюриста для рейда?

    public bool CanJoinDungeonRaid
    {
        get
        {
            if (!CanBeRecruitedForDungeonRaid)
                return false;

            switch (currentState)
            {
                case AdventurerState.GoingToBedroom:
                case AdventurerState.Resting:
                case AdventurerState.Sleeping:

                case AdventurerState.GoingToTraining:
                case AdventurerState.InTraining:

                case AdventurerState.GoingToTavern:
                case AdventurerState.InTavern:

                case AdventurerState.GoingToMissionBoard:
                case AdventurerState.ChoosingMission:

                case AdventurerState.GoingToReceptionForContract:
                case AdventurerState.TakingContract:

                    return true;

                default:
                    return false;
            }
        }
    }

    private void InterruptCycleForDungeonRaid()
    {
        navigationHalted = false;
        GetComponent<GuildCharacterNavigation>().CancelRoute();
        ClearPendingServiceProgress();
        if (tavernService != null)
            tavernService.Release(this);

        if (hospitalService != null)
            hospitalService.Release(this);
        // Освобождаем очередь и место тренировки.
        if (currentState == AdventurerState.GoingToTraining ||
            currentState == AdventurerState.InTraining)
        {
            if (trainingRoom != null)
                trainingRoom.CancelTraining(this);
        }

        // Освобождаем очередь и стойку ресепшена.
        if (currentState == AdventurerState.GoingToReceptionForContract ||
            currentState == AdventurerState.TakingContract)
        {
            if (receptionManager != null)
                receptionManager.CancelRequest(this);

            contractServicePoint = null;
        }

        // Отменяем ещё не подтверждённое задание.
        selectedMission = null;

        currentMissionDuration = 0f;
        currentContractIsNight = false;
        currentCycleIsNight = false;

        timer = 0f;

        Debug.Log(
            "Авантюрист прервал обычный цикл для участия в рейде."
        );
    }

    public bool CanCompleteRaidWhileBusy
    {
        get
        {
            if (!CanBeRecruitedForDungeonRaid)
                return false;

            switch (currentState)
            {
                case AdventurerState.GoingToMission:
                case AdventurerState.OnMission:
                case AdventurerState.ReturningToReception:
                case AdventurerState.TurningInContract:
                case AdventurerState.GoingToHospital:
                case AdventurerState.InTreatment:

                    return true;

                default:
                    return false;
            }
        }
    }

    public void ApplyInstantRaidResult(bool injured)
    {
        if (!injured || !CanCompleteRaidWhileBusy)
            return;

        // Если авантюрист уже лечится,
        // текущее лечение учитывает ранение.
        if (currentState == AdventurerState.GoingToHospital ||
            currentState == AdventurerState.InTreatment)
        {
            return;
        }

        pendingRaidInjury = true;

        Debug.Log(
            "Авантюрист получил ранение от ускоренного рейда. " +
            "Лечение после сдачи контракта."
        );
    }

    // Резервируем авантюриста.
    public bool TryReserveForDungeonRaid()
    {
        if (!CanJoinDungeonRaid)
            return false;

        if (!dungeonRaidParticipant.TryReserve())
            return false;

        // Прерываем текущие действия.
        InterruptCycleForDungeonRaid();

        timer = 0f;

        currentState =
            AdventurerState.WaitingForDungeonRaid;

        return true;
    }

    // Отправляем зарезервированного авантюриста.
    public bool BeginDungeonRaid()
    {
        if (dungeonRaidParticipant == null ||
            !dungeonRaidParticipant.IsReservedForRaid ||
            currentState != AdventurerState.WaitingForDungeonRaid ||
            missionExitPoint == null)
        {
            return false;
        }

        navigationHalted = false;
        GetComponent<GuildCharacterNavigation>().CancelRoute();
        timer = 0f;

        currentState =
            AdventurerState.GoingToDungeonRaid;

        return true;
    }

    // Проверяем, добрался ли участник до выхода.
    public bool IsReadyForDungeonRaid =>
        currentState == AdventurerState.OnDungeonRaid &&
        dungeonRaidParticipant != null &&
        dungeonRaidParticipant.IsReservedForRaid;

    // Завершаем участие в рейде.
    public void FinishDungeonRaid(
        bool injured,
        bool accelerated = false)
    {
        if (!IsReadyForDungeonRaid)
        {
            if (!accelerated ||
                dungeonRaidParticipant == null ||
                !dungeonRaidParticipant.IsReservedForRaid)
            {
                return;
            }
        }

        navigationHalted = false;
        GetComponent<GuildCharacterNavigation>().CancelRoute();
        ShowAfterDungeonRaid();

        dungeonRaidParticipant.Release();

        timer = 0f;

        if (injured)
        {
            currentState =
                AdventurerState.GoingToHospital;
        }
        else if (wantsToLeave)
        {
            currentState =
                AdventurerState.GoingToBedroomBeforeLeaving;
        }
        else
        {
            currentState =
                AdventurerState.GoingToBedroom;
        }
    }

    // Отменяем резервирование или отправку.
    public void CancelDungeonRaidReservation()
    {
        if (dungeonRaidParticipant == null ||
            !dungeonRaidParticipant.IsReservedForRaid)
        {
            return;
        }
        navigationHalted = false;
        GetComponent<GuildCharacterNavigation>().CancelRoute();

        ShowAfterDungeonRaid();

        dungeonRaidParticipant.Release();

        timer = 0f;

        currentState =
            AdventurerState.GoingToBedroom;
    }

    // ==========================================
    // НОВЫЙ ИГРОВОЙ ДЕНЬ
    // ==========================================

    public void StartNewDay()
    {
        // Каждое новое утро авантюрист
        // снова обязан пройти тренировку.
        trainedToday = false;

        Debug.Log(
            "Новый день. Авантюристу снова требуется тренировка."
        );
    }


    // ==========================================
    // ЭКОНОМИКА
    // ==========================================


    private void GiveMissionReward()
    {
        if (economyManager == null)
            return;

        // Получаем награду выбранного задания.
        // Если задание отсутствует, используем
        // прежнюю стандартную награду.
        int reward = selectedMission != null
            ? selectedMission.goldReward
            : missionReward;

        economyManager.AddGold(reward);

        Debug.Log(
            "Авантюрист получил награду: " +
            reward + " золота."
        );
    }

    private void PayForTreatment()
    {
        if (economyManager == null)
            return;

        economyManager.SpendGold(
            treatmentCost
        );
    }
}