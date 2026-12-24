using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class TimeManager : MonoBehaviour
{
    public event System.Action<int> NewDayStarted;

    public enum DayPeriod
    {
        Morning,
        Day,
        Evening,
        Night
    }

    public bool IsNight
    {
        get { return currentPeriod == DayPeriod.Night; }
    }

    [Header("Настройки времени")]
    [Min(1f)]
    [SerializeField] private float realSecondsPerDay = 120f;

    [Header("Текущее игровое время")]
    [SerializeField] private int currentDay = 1;
    [SerializeField] private float currentHour = 0f;
    [SerializeField] private DayPeriod currentPeriod;

    [Header("Игровой интерфейс")]
    [SerializeField] private TMP_Text timeText;


    [Header("Авантюристы")]
    [SerializeField] private AdventurerMovement[] adventurers;

    [Header("Ночная работа")]
    [Range(0f, 1f)]
    [SerializeField] private float nightWorkerShare = 0.15f;
    // Данные для системы сохранений.

    public int CurrentDay => currentDay;

    public float CurrentHour => currentHour;

    public void LoadTimeData(int savedDay, float savedHour)
    {
        currentDay = Mathf.Max(1, savedDay);

        currentHour = Mathf.Clamp(
            savedHour,
            0f,
            23.9999f
        );

        currentPeriod = GetPeriod(currentHour);
        AudioManager.Restored(IsNight);

        UpdateClockText();

        Debug.Log(
            "Игровое время восстановлено. День: " +
            currentDay + ", время: " + currentHour
        );
    }

    private void Start()
    {
        currentPeriod = GetPeriod(currentHour);
        if (IsNight)
        {
            AssignNightWorkers();
        }
    }

    private void Update()
    {
        currentHour += Time.deltaTime * 24f / realSecondsPerDay;

        // Наступление нового дня
        while (currentHour >= 24f)
        {
            currentHour -= 24f;
            currentDay++;
            NewDayStarted?.Invoke(currentDay);

            Debug.Log("Начался игровой день: " + currentDay);

            foreach (AdventurerMovement adventurer in adventurers)
            {
                if (adventurer != null)
                {
                    adventurer.StartNewDay();
                }
            }
        }

        // Проверка периода суток
        DayPeriod newPeriod = GetPeriod(currentHour);

        UpdateClockText();


        if (newPeriod != currentPeriod)
        {
            currentPeriod = newPeriod;

            Debug.Log(
                "Наступил период суток: " + currentPeriod
            );

            // При наступлении ночи
            // заново выбираем работников.
            if (currentPeriod == DayPeriod.Night)
            {
                AssignNightWorkers();
            }
        }

    }

    public void RegisterAdventurer(AdventurerMovement adventurer)
    {
        if (adventurer == null)
            return;

        if (adventurers == null)
            adventurers = new AdventurerMovement[0];

        // Не допускаем повторной регистрации.
        if (System.Array.IndexOf(adventurers, adventurer) >= 0)
            return;

        System.Array.Resize(
            ref adventurers,
            adventurers.Length + 1
        );

        adventurers[adventurers.Length - 1] = adventurer;

        Debug.Log(
            "TimeManager: новый авантюрист зарегистрирован."
        );
    }

    private void UpdateClockText()
    {
        if (timeText == null)
            return;

        // Получаем игровые часы.
        int hours = Mathf.FloorToInt(currentHour);

        // Переводим дробную часть часа в минуты.
        int minutes = Mathf.FloorToInt(
            (currentHour - hours) * 60f
        );

        // Формат времени: 08:30, 14:45, 23:00.
        timeText.text = $"{hours:00}:{minutes:00}";
    }

    public void UnregisterAdventurer(AdventurerMovement adventurer)
    {
        if (adventurers == null || adventurer == null)
            return;

        int index = System.Array.IndexOf(adventurers, adventurer);

        if (index < 0)
            return;

        for (int i = index; i < adventurers.Length - 1; i++)
        {
            adventurers[i] = adventurers[i + 1];
        }

        System.Array.Resize(
            ref adventurers,
            adventurers.Length - 1
        );
    }

    private void AssignNightWorkers()
    {
        List<AdventurerMovement> candidates =
            new List<AdventurerMovement>();

        if (adventurers == null)
            return;

        // Снимаем прежние назначения
        // и собираем действующих жильцов.
        foreach (AdventurerMovement adventurer in adventurers)
        {
            if (adventurer == null)
                continue;

            adventurer.SetNightWorker(false);

            if (adventurer.CanWorkAtNight &&
                !candidates.Contains(adventurer))
            {
                candidates.Add(adventurer);
            }
        }

        // Рассчитываем примерное количество
        // ночных работников.
        float expectedCount =
            candidates.Count * nightWorkerShare;

        int workerCount =
            Mathf.FloorToInt(expectedCount);

        // Случайное округление для маленьких групп.
        if (Random.value < expectedCount - workerCount)
        {
            workerCount++;
        }

        // Случайно выбираем нужных работников.
        for (int i = 0; i < workerCount; i++)
        {
            int randomIndex =
                Random.Range(i, candidates.Count);

            AdventurerMovement temp = candidates[i];
            candidates[i] = candidates[randomIndex];
            candidates[randomIndex] = temp;

            candidates[i].SetNightWorker(true);
        }

        Debug.Log(
            "Ночная смена: " + workerCount +
            " из " + candidates.Count + " авантюристов."
        );
    }

    private DayPeriod GetPeriod(float hour)
    {
        if (hour >= 6f && hour < 12f)
            return DayPeriod.Morning;

        if (hour >= 12f && hour < 18f)
            return DayPeriod.Day;

        if (hour >= 18f && hour < 22f)
            return DayPeriod.Evening;

        return DayPeriod.Night;
    }
}
