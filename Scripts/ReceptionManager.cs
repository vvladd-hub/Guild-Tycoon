using UnityEngine;
using System.Collections.Generic;

public class ReceptionManager : MonoBehaviour
{
    [Header("Персонал ресепшена")]
    [SerializeField] private RoomPersonnel receptionPersonnel;

    [Header("Уровень регистрации")]
    [Min(1)]
    [SerializeField] private int level = 1;

    [Header("Вместимость очереди")]
    [SerializeField] private int startingQueueCapacity = 3;
    [SerializeField] private int levelsPerNewQueueSlot = 5;

    [Header("Места ожидания")]
    [SerializeField] private Transform[] queuePoints;

    [Header("Стойки обслуживания")]
    [SerializeField] private Transform[] servicePoints;


    public Transform QueueEntrance => QueueCapacity > 0 ? queuePoints[QueueCapacity - 1] : null;

    public MonoBehaviour ClientAt(int index)
    {
        foreach (var pair in activeVisitors)
            if (pair.Value == index) return pair.Key;
        return null;
    }

    private readonly List<MonoBehaviour> waitingQueue =
        new List<MonoBehaviour>();

    // Каждый посетитель закрепляется
    // за отдельной регистрационной стойкой.
    private readonly Dictionary<MonoBehaviour, int>
        activeVisitors =
        new Dictionary<MonoBehaviour, int>();

    private readonly List<MonoBehaviour> inactiveVisitors =
        new List<MonoBehaviour>();


    // Количество нанятых регистраторов.
    public int WorkingRegistrarCount =>
        receptionPersonnel != null
            ? receptionPersonnel.WorkingStaff
            : 1;


    // Количество работающих стоек.
    public int ServiceCapacity
    {
        get
        {
            if (servicePoints == null)
                return 0;

            return Mathf.Clamp(
                WorkingRegistrarCount,
                0,
                servicePoints.Length
            );
        }
    }


    // Вместимость общей очереди.
    public int QueueCapacity
    {
        get
        {
            int unlockedSlots =
                startingQueueCapacity +
                Mathf.Max(1, level) /
                Mathf.Max(1, levelsPerNewQueueSlot);

            return Mathf.Min(
                unlockedSlots,
                queuePoints == null
                    ? 0
                    : queuePoints.Length
            );
        }
    }


    // Попытка встать в очередь.
    public bool TryJoinQueue(MonoBehaviour adventurer)
    {
        if (adventurer == null)
            return false;

        CleanupInactiveVisitors();

        // Если авантюрист уже обслуживается,
        // повторно в очередь его не добавляем.
        if (activeVisitors.ContainsKey(adventurer))
            return true;

        if (waitingQueue.Contains(adventurer))
            return true;

        if (waitingQueue.Count >= QueueCapacity)
            return false;

        waitingQueue.Add(adventurer);

        Debug.Log(
            "Авантюрист встал в очередь. Место: " +
            waitingQueue.Count
        );

        return true;
    }


    // Получаем физическую точку в очереди.
    public Transform GetQueuePoint(
        MonoBehaviour adventurer)
    {
        int index = waitingQueue.IndexOf(adventurer);

        if (index < 0 || index >= QueueCapacity)
            return null;

        return queuePoints[index];
    }


    // Попытка занять регистрационную стойку.
    public bool TryStartService(
        MonoBehaviour adventurer,
        out Transform servicePoint)
    {
        servicePoint = null;

        if (adventurer == null)
            return false;

        CleanupInactiveVisitors();

        // Если стойка уже назначена,
        // возвращаем её повторно.
        if (activeVisitors.TryGetValue(
            adventurer,
            out int assignedIndex))
        {
            servicePoint = servicePoints[assignedIndex];

            return servicePoint != null;
        }

        // Обслуживаем только первого в очереди.
        if (waitingQueue.Count == 0 ||
            waitingQueue[0] != adventurer)
        {
            return false;
        }

        // Ищем свободную работающую стойку.
        int freeIndex = FindFreeServicePoint();

        if (freeIndex < 0)
            return false;

        // Резервируем стойку.
        activeVisitors.Add(
            adventurer,
            freeIndex
        );

        waitingQueue.RemoveAt(0);

        servicePoint = servicePoints[freeIndex];

        Debug.Log(
            adventurer.name +
            " получил стойку №" +
            (freeIndex + 1)
        );

        return true;
    }


    // Поиск свободной стойки.
    private int FindFreeServicePoint()
    {
        if (activeVisitors.Count >= ServiceCapacity)
            return -1;

        for (int i = 0; i < ServiceCapacity; i++)
        {
            if (servicePoints[i] == null)
                continue;

            if (!activeVisitors.ContainsValue(i))
                return i;
        }

        return -1;
    }


    // Завершение обслуживания.
    public void FinishService(MonoBehaviour adventurer)
    {
        if (adventurer == null)
            return;

        if (!activeVisitors.TryGetValue(
            adventurer,
            out int index))
        {
            return;
        }

        activeVisitors.Remove(adventurer);

        Debug.Log(
            "Стойка №" +
            (index + 1) +
            " освободилась."
        );
    }


    // Отмена ожидания или обслуживания.
    public void CancelRequest(MonoBehaviour adventurer)
    {
        if (adventurer == null)
            return;

        waitingQueue.Remove(adventurer);

        activeVisitors.Remove(adventurer);
    }


    // Освобождаем места, если персонаж
    // был удалён или деактивирован.
    private void CleanupInactiveVisitors()
    {
        waitingQueue.RemoveAll(
            visitor =>
                visitor == null ||
                !visitor.isActiveAndEnabled
        );

        inactiveVisitors.Clear();

        foreach (var visitor in activeVisitors)
        {
            if (visitor.Key == null ||
                !visitor.Key.isActiveAndEnabled)
            {
                inactiveVisitors.Add(visitor.Key);
            }
        }

        foreach (MonoBehaviour visitor in inactiveVisitors)
        {
            activeVisitors.Remove(visitor);
        }

        inactiveVisitors.Clear();
    }


    private void Start()
    {
        Debug.Log(
            "Регистрация. Доступно мест в очереди: " +
            QueueCapacity
        );

        Debug.Log(
            "Работающих регистрационных стоек: " +
            ServiceCapacity
        );
    }
}