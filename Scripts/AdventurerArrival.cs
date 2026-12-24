
using UnityEngine;

public class AdventurerArrival : MonoBehaviour
{
    [Header("Регистрация")]
    [SerializeField] private Transform receptionPoint;

    [Header("Общая очередь")]
    [SerializeField] private ReceptionManager receptionManager;

    private bool hasJoinedQueue = false;

    private bool isGoingToService = false;
    private Transform assignedServicePoint;

    [Header("Обслуживание у стойки")]
    [Min(1f)]
    [SerializeField] private float serviceDuration = 30f;

    private float serviceTimer = 0f;
    private bool hasFinishedService = false;




    [Header("Движение")]
    [SerializeField] private float speed = 2f;

    private AdventurerManager adventurerManager;

    private bool hasArrived = false;



    [Header("Уход из гильдии")]
    [SerializeField] private Transform guildExitPoint;

    private bool roomFound = false;
    private bool handedOff;
    private bool isLeaving = false;


    public float RegistrationProgress => hasArrived && isGoingToService && !hasFinishedService
        ? Mathf.Clamp01(serviceTimer / serviceDuration) : -1f;

    private void Refuse()
    {
        isLeaving = true;
        AudioManager.Play(GuildCue.Denied, transform.position);
        if (TryGetComponent<CharacterIndicator>(out var indicator))
            indicator.ShowEmotion(GuildEmotion.Angry);
    }


    public BedroomRoom AssignedRoom { get; private set; }

    // Запоминаем комнату, выделенную посетителю.
    public void AssignRoom(BedroomRoom room)
    {
        AssignedRoom = room;
    }



    // Получаем ссылку на менеджер при создании.
    public void Initialize(AdventurerManager manager)
    {
        adventurerManager = manager;
    }



    private void Update()
    {

        // Уход посетителя, которому не досталась комната.
        if (isLeaving)
        {
            if (guildExitPoint == null)
            {
                Debug.LogError("Не назначен GuildExitPoint.");
                enabled = false;
                return;
            }

            if (MoveTo(guildExitPoint, 0.58f))
            {
                Debug.Log(
                    "Посетитель покинул гильдию без заселения."
                );

                gameObject.SetActive(false);
            }

            return;
        }

        // Если комната забронирована,
        // направляемся к ней.
        if (roomFound)
        {
            if (AssignedRoom == null ||
                AssignedRoom.ArrivalPoint == null)
            {
                Debug.LogError(
                    "У забронированной комнаты нет точки заселения."
                );

                enabled = false;
                return;
            }

            Transform target = AssignedRoom.ArrivalPoint;

            if (MoveTo(target))
            {

                Debug.Log(
                    "Авантюрист прибыл в жилую комнату: " +
                    AssignedRoom.name
                );

                // Получаем компонент обычного поведения.
                AdventurerMovement movement =
                    GetComponent<AdventurerMovement>();

                if (movement == null)
                {
                    Debug.LogError(
                        "У авантюриста отсутствует AdventurerMovement."
                    );

                    enabled = false;
                    return;
                }

                // Передаём забронированную комнату.
                if (!movement.InitializeBedroom(AssignedRoom))
                {
                    enabled = false;
                    return;
                }

                handedOff = true;

                // Отключаем регистрацию.
                enabled = false;

                // Запускаем обычный жизненный цикл.
                movement.enabled = true;

                Debug.Log(
                    "Новый авантюрист приступил к жизни в гильдии."
                );

            }

            return;
        }

        // Сначала пытаемся занять место в очереди.
        if (!hasJoinedQueue)
        {
            if (receptionManager == null)
            {
                Debug.LogError("Не назначен ReceptionManager.");
                enabled = false;
                return;
            }



            // Место в очереди запрашиваем только у входа в неё.
            Transform entrance = receptionManager.QueueEntrance;
            if (!MoveTo(entrance ? entrance : receptionPoint, .65f))
                return;

            if (!receptionManager.TryJoinQueue(this))
            {
                // Очередь переполнена.
                Refuse();

                Debug.Log(
                    "Очередь переполнена. " +
                    "Новый авантюрист недоволен и уходит."
                );

                return;
            }



            hasJoinedQueue = true;
        }

        // Пока персонаж находится в очереди,
        // движемся к назначенной точке.

        // Если авантюриста вызвали к стойке,
        // он направляется к месту обслуживания.

        if (isGoingToService)
        {
            // Сначала авантюрист должен
            // физически дойти до стойки.
            if (!hasArrived)
            {
                if (assignedServicePoint == null)
                    return;

                if (MoveTo(assignedServicePoint))
                {
                    hasArrived = true;
                    AudioManager.Play(GuildCue.Bell, transform.position);

                    Debug.Log(
                        "Авантюрист дошёл до стойки. Началась регистрация."
                    );
                }

                return;
            }

            // Отсчёт начинается только после прибытия.
            if (!hasFinishedService)
            {
                serviceTimer += Time.deltaTime;


                if (serviceTimer >= serviceDuration)
                {
                    hasFinishedService = true;

                    if (adventurerManager == null ||
                        receptionManager == null)
                    {
                        Debug.LogError(
                            "Не назначен менеджер регистрации."
                        );

                        enabled = false;
                        return;
                    }

                    // После 30 секунд проверяем комнату.
                    // Если она есть, менеджер бронирует её.
                    roomFound =
                        adventurerManager.CheckRoomForVisitor(this);

                    // Освобождаем стойку для следующего.
                    receptionManager.FinishService(this);

                    if (roomFound)
                    {
                        Debug.Log(
                            "Регистрация завершена. Комната забронирована."
                        );
                    }

                    else
                    {
                        // Места нет. Посетитель отправляется к выходу.
                        Refuse();

                        Debug.Log(
                            "Регистрация завершена. Комнат нет, посетитель уходит."
                        );
                    }

                }

            }

            return;
        }


        // Пока авантюрист в очереди,
        // он занимает своё место ожидания.
        if (hasJoinedQueue)
        {
            Transform queuePoint =
                receptionManager.GetQueuePoint(this);

            if (queuePoint != null)
            {
                if (MoveTo(queuePoint, 0.09f))
                {
                    transform.rotation = queuePoint.rotation;
                    if (receptionManager.TryStartService(
                        this,
                        out Transform servicePoint))
                    {
                        assignedServicePoint = servicePoint;
                        isGoingToService = true;

                        Debug.Log(
                            "Авантюрист вышел из очереди и идёт к стойке."
                        );
                    }
                }
            }

            return;
        }

    }

    private bool MoveTo(Transform target, float tolerance = GuildCharacterNavigation.DefaultArrivalTolerance)
    {
        var navigation = GetComponent<GuildCharacterNavigation>();
        if (navigation.MoveTo(target, speed, tolerance))
            return true;
        if (navigation.Failed)
            enabled = false;
        return false;
    }

    private void OnDisable()
    {
        if (TryGetComponent<GuildCharacterNavigation>(out var navigation))
            navigation.CancelRoute();
        if (receptionManager != null)
            receptionManager.CancelRequest(this);

        // Бронирование становится постоянным после успешного заселения.
        if (AssignedRoom != null && !handedOff)
        {
            AssignedRoom.Release();
            AssignedRoom.SetClean();
            AssignedRoom = null;
        }
        if (!handedOff)
        {
            isLeaving = false;
            hasJoinedQueue = false;
            isGoingToService = false;
            hasArrived = false;
            hasFinishedService = false;
            assignedServicePoint = null;
            roomFound = false;
            serviceTimer = 0f;
        }
    }
}
