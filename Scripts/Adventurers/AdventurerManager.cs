using UnityEngine;
using System.Collections.Generic;
public class AdventurerManager : MonoBehaviour
{
    [Header("Игровое время")]
    [SerializeField] private TimeManager timeManager;

    [Header("Создание авантюристов")]
    [SerializeField] private GameObject adventurerTemplate;
    [SerializeField] private Transform spawnPoint;

    [Header("Жилые комнаты")]
    [SerializeField] private BedroomRoom[] bedroomRooms;

    public int BedroomCapacity
    {
        get
        {
            int capacity = 0;
            if (bedroomRooms != null)
                foreach (BedroomRoom room in bedroomRooms)
                    if (room != null && room.IsPurchased)
                        capacity++;

            return capacity;
        }
    }

    [Header("Приход авантюристов")]
    [Min(1f)]
    [SerializeField] private float arrivalInterval = 15f;
    [SerializeField, Range(0f, 1f)] private float NightSpawnMultiplier = 0.5f;

    private float arrivalTimer = 0f;

    private float ArrivalSpeed(float intervalMultiplier, bool isNight)
    {
        // Ночью замедляем таймер, сохраняя уже накопленный прогресс.
        return (isNight ? NightSpawnMultiplier : 1f) / Mathf.Max(0.1f, intervalMultiplier);
    }

    private void Update()
    {
        if (timeManager == null)
            return;

        float timeMultiplier = 1f;

        // Бонус особого контракта рекрутинга.
        if (SpecialContractManager.Instance != null)
        {
            timeMultiplier = SpecialContractManager
                .Instance.ArrivalIntervalMultiplier;
        }

        // Скорость накопления времени до появления посетителя.
        float arrivalSpeed =
            ArrivalSpeed(timeMultiplier, timeManager.IsNight);

        arrivalTimer += Time.deltaTime * arrivalSpeed;

        if (arrivalTimer >= arrivalInterval)
        {
            arrivalTimer = 0f;
            SpawnAdventurer();
        }
    }
    // ==========================================
    // СОХРАНЕНИЕ АВАНТЮРИСТОВ
    // ==========================================

    public AdventurerGroupSaveData GetAdventurerGroupSaveData()
    {
        AdventurerMovement[] adventurers =
            FindObjectsByType<AdventurerMovement>(
                FindObjectsSortMode.None
            );

        List<AdventurerSaveData> savedAdventurers =
            new List<AdventurerSaveData>();

        HashSet<string> occupiedBedrooms =
            new HashSet<string>();

        foreach (AdventurerMovement adventurer in adventurers)
        {
            if (adventurer == null ||
                !adventurer.IsInitializedResident)
            {
                continue;
            }

            AdventurerSaveData data =
                adventurer.GetAdventurerSaveData();

            if (data == null)
            {
                Debug.LogError(
                    "Не удалось получить данные авантюриста."
                );

                return null;
            }

            if (!occupiedBedrooms.Add(data.bedroomId))
            {
                Debug.LogError(
                    "Несколько жильцов в одной спальне: " +
                    data.bedroomId
                );

                return null;
            }

            savedAdventurers.Add(data);
        }

        return new AdventurerGroupSaveData
        {
            arrivalTimer = arrivalTimer,
            residents = savedAdventurers.ToArray()
        };
    }
    // ==========================================
    // СОЗДАНИЕ АВАНТЮРИСТА
    // ==========================================
    private BedroomRoom FindBedroomBySaveId(string bedroomId)
    {
        if (bedroomRooms == null)
            return null;

        foreach (BedroomRoom room in bedroomRooms)
        {
            if (room == null)
                continue;

            RoomUpgradeData upgradeData =
                room.GetComponent<RoomUpgradeData>();

            if (upgradeData != null &&
                upgradeData.SaveId == bedroomId)
            {
                return room;
            }
        }

        return null;
    }
    private bool TryRestoreResident(
    AdventurerSaveData data)
    {
        if (data == null ||
            adventurerTemplate == null ||
            spawnPoint == null)
        {
            return false;
        }

        BedroomRoom room =
            FindBedroomBySaveId(data.bedroomId);

        if (room == null ||
            room.ArrivalPoint == null ||
            !room.IsAvailable)
        {
            Debug.LogError(
                "Невозможно восстановить жильца спальни: " +
                data.bedroomId
            );

            return false;
        }

        GameObject resident = Instantiate(
            adventurerTemplate,
            data.position,
            data.rotation,
            spawnPoint.parent
        );

        resident.SetActive(false);

        resident.name =
            "Adventurer_Restored_" + data.bedroomId;

        AdventurerMovement movement =
            resident.GetComponent<AdventurerMovement>();

        AdventurerArrival arrival =
            resident.GetComponent<AdventurerArrival>();

        if (movement == null)
        {
            Destroy(resident);
            return false;
        }

        if (!room.TryOccupy())
        {
            Destroy(resident);
            return false;
        }

        // Пропускаем повторную регистрацию.
        if (arrival != null)
            arrival.enabled = false;

        movement.enabled = false;

        if (resident.TryGetComponent<GuildCharacterVisual>(out var visual))
            visual.RestoreStyle(data.visualClass);
        resident.SetActive(true);

        if (!movement.InitializeBedroom(room))
        {
            room.Release();
            room.SetClean();

            resident.SetActive(false);
            Destroy(resident);

            return false;
        }

        if (!movement.RestoreResidentData(data))
        {
            if (timeManager != null)
                timeManager.UnregisterAdventurer(movement);

            room.Release();
            room.SetClean();

            resident.SetActive(false);
            Destroy(resident);

            return false;
        }

        movement.enabled = true;

        Debug.Log(
            "Авантюрист восстановлен в спальне: " +
            data.bedroomId
        );

        return true;
    }
    public bool ValidateAdventurerGroupSaveData(
    AdventurerGroupSaveData data)
    {
        if (data == null || data.residents == null)
            return false;

        if (float.IsNaN(data.arrivalTimer) ||
            float.IsInfinity(data.arrivalTimer) ||
            data.arrivalTimer < 0f)
        {
            return false;
        }

        HashSet<string> occupiedBedrooms =
            new HashSet<string>();

        foreach (AdventurerSaveData resident in data.residents)
        {
            if (resident == null ||
                string.IsNullOrWhiteSpace(resident.bedroomId) ||
                !occupiedBedrooms.Add(resident.bedroomId))
            {
                return false;
            }

            BedroomRoom room =
                FindBedroomBySaveId(resident.bedroomId);

            if (room == null || room.ArrivalPoint == null)
                return false;

            if (float.IsNaN(resident.residenceTime) ||
                float.IsInfinity(resident.residenceTime) ||
                resident.residenceTime <= 0f)
            {
                return false;
            }

            if (float.IsNaN(resident.residenceTimer) ||
                float.IsInfinity(resident.residenceTimer) ||
                resident.residenceTimer < 0f)
            {
                return false;
            }

            if (float.IsNaN(resident.timer) ||
                float.IsInfinity(resident.timer) ||
                resident.timer < 0f)
            {
                return false;
            }

            if (float.IsNaN(resident.pendingServiceProgress) ||
                float.IsInfinity(resident.pendingServiceProgress) ||
                resident.pendingServiceProgress < 0f)
            {
                return false;
            }

            if (!AdventurerMovement.ValidateSavedRaidState(resident))
            {
                Debug.LogError(
                    "Некорректное состояние авантюриста: " +
                    resident.bedroomId
                );

                return false;
            }
        }

        return true;
    }
    public bool CanRestoreAdventurers()
    {
        AdventurerMovement[] adventurers =
            FindObjectsByType<AdventurerMovement>(
                FindObjectsSortMode.None
            );

        foreach (AdventurerMovement adventurer in adventurers)
        {
            if (adventurer != null &&
                adventurer.IsInitializedResident)
            {
                return false;
            }
        }

        AdventurerArrival[] arrivals =
            FindObjectsByType<AdventurerArrival>(
                FindObjectsSortMode.None
            );

        foreach (AdventurerArrival arrival in arrivals)
        {
            if (arrival != null &&
                arrival.isActiveAndEnabled)
            {
                return false;
            }
        }

        foreach (BedroomRoom room in bedroomRooms)
        {
            if (room != null && room.IsOccupied)
                return false;
        }

        return true;
    }
    public bool LoadAdventurerGroupSaveData(
    AdventurerGroupSaveData data)
    {
        if (!ValidateAdventurerGroupSaveData(data))
        {
            Debug.LogError(
                "Некорректные данные авантюристов."
            );

            return false;
        }

        if (!CanRestoreAdventurers())
        {
            Debug.LogWarning(
                "В гильдии уже находятся авантюристы."
            );

            return false;
        }

        foreach (AdventurerSaveData resident in data.residents)
        {
            BedroomRoom room =
                FindBedroomBySaveId(resident.bedroomId);

            if (room == null || !room.IsAvailable)
            {
                Debug.LogError(
                    "Спальня недоступна: " +
                    resident.bedroomId
                );

                return false;
            }
        }

        int restoredCount = 0;

        foreach (AdventurerSaveData resident in data.residents)
        {
            if (!TryRestoreResident(resident))
            {
                Debug.LogError(
                    "Не удалось восстановить жильца: " +
                    resident.bedroomId
                );

                return false;
            }

            restoredCount++;
        }

        arrivalTimer = data.arrivalTimer;

        Debug.Log(
            "Авантюристы восстановлены. Количество: " +
            restoredCount
        );

        return true;
    }
    public AdventurerMovement FindResidentByBedroomId(
    string bedroomId)
    {
        if (string.IsNullOrWhiteSpace(bedroomId))
            return null;

        AdventurerMovement[] adventurers =
            FindObjectsByType<AdventurerMovement>(
                FindObjectsSortMode.None
            );

        foreach (AdventurerMovement adventurer in adventurers)
        {
            if (adventurer == null ||
                !adventurer.IsInitializedResident)
            {
                continue;
            }

            if (adventurer.BedroomSaveId == bedroomId)
            {
                return adventurer;
            }
        }

        return null;
    }
    private void SpawnAdventurer()
    {
        if (adventurerTemplate == null || spawnPoint == null)
        {
            Debug.LogWarning(
                "Не назначен шаблон или точка появления."
            );
            return;
        }

        GameObject newAdventurer = Instantiate(
            adventurerTemplate,
            spawnPoint.position,
            spawnPoint.rotation,
            spawnPoint.parent
        );

        newAdventurer.name = "Adventurer_New";

        // Рабочий цикл пока отключён.
        AdventurerMovement movement =
            newAdventurer.GetComponent<AdventurerMovement>();

        if (movement != null)
        {
            movement.enabled = false;
        }

        // Передаём посетителю ссылку на менеджер.
        AdventurerArrival arrival =
            newAdventurer.GetComponent<AdventurerArrival>();

        if (arrival != null)
        {
            arrival.Initialize(this);
        }
        else
        {
            Debug.LogWarning(
                "У нового авантюриста нет AdventurerArrival."
            );
        }

        newAdventurer.SetActive(true);

        Debug.Log("Новый авантюрист появился у входа.");
    }


    // ==========================================
    // ПРОВЕРКА КОМНАТ ПРИ РЕГИСТРАЦИИ
    // ==========================================



    public bool CheckRoomForVisitor(AdventurerArrival visitor)
    {
        if (visitor == null)
            return false;

        // Если комната уже назначена,
        // повторно её не ищем.
        if (visitor.AssignedRoom != null)
            return true;

        BedroomRoom room = FindAvailableBedroom();

        if (room != null)
        {
            // Пытаемся забронировать комнату.
            if (room.TryOccupy())
            {
                // Запоминаем комнату за посетителем.
                visitor.AssignRoom(room);

                Debug.Log(
                    "Авантюрист забронировал комнату: " +
                    room.name
                );

                return true;
            }
        }

        Debug.Log(
            "Свободных чистых комнат нет. " +
            "Посетитель продолжает ожидание."
        );

        return false;
    }




    // ==========================================
    // ПОИСК СВОБОДНОЙ КОМНАТЫ
    // ==========================================

    private BedroomRoom FindAvailableBedroom()
    {
        if (bedroomRooms == null)
            return null;

        foreach (BedroomRoom room in bedroomRooms)
        {
            if (room != null && room.IsAvailable)
            {
                return room;
            }
        }

        return null;
    }
    [ContextMenu("TEST - Получить данные авантюристов")]
    private void TestAdventurerSaveData()
    {
        if (!Application.isPlaying)
            return;

        AdventurerGroupSaveData data =
            GetAdventurerGroupSaveData();

        if (data == null)
        {
            Debug.LogError(
                "Ошибка получения данных авантюристов."
            );

            return;
        }

        string json = JsonUtility.ToJson(data, true);

        Debug.Log(
            "Количество жильцов: " +
            data.residents.Length +
            "\n" +
            json
        );
    }
    [ContextMenu("TEST - Восстановить жильца")]
    [ContextMenu("TEST - Восстановить жильца")]
    private void TestRestoreResident()
    {
        if (!Application.isPlaying)
            return;

        BedroomRoom room = FindAvailableBedroom();

        if (room == null || room.ArrivalPoint == null)
        {
            Debug.LogWarning(
                "Нет свободной спальни для тестирования."
            );

            return;
        }

        RoomUpgradeData upgradeData =
            room.GetComponent<RoomUpgradeData>();

        if (upgradeData == null)
            return;

        AdventurerSaveData data =
            new AdventurerSaveData
            {
                bedroomId = upgradeData.SaveId,

                position = room.ArrivalPoint.position,
                rotation = room.ArrivalPoint.rotation,

                residenceTime = 300f,
                residenceTimer = 120f,
                wantsToLeave = false,

                currentState = "Resting",
                timer = 1f,

                trainedToday = true,

                wasNight = timeManager != null &&
                           timeManager.IsNight,

                nightWorker = false,
                nightContractsCompleted = 0,
                nightContractLimit = 2,

                currentContractIsNight = false,
                currentCycleIsNight = false,

                hasSelectedMission = false,
                currentMissionDuration = 0f,

                pendingRaidInjury = false,
                reservedForRaid = false,
                raidVisualsHidden = false
            };

        if (TryRestoreResident(data))
        {
            Debug.Log(
                "TEST: восстановление жильца успешно."
            );
        }
        else
        {
            Debug.LogError(
                "TEST: восстановление жильца не удалось."
            );
        }
    }
}
