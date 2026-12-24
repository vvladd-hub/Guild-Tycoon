using UnityEngine;
using System.Collections.Generic;

public class RoomServiceManager : MonoBehaviour
{
    [Header("Персонал")]
    [SerializeField] private RoomPersonnel personnel;

    [Header("Места обслуживания")]
    [SerializeField] private Transform[] servicePoints;

    [Header("Места ожидания")]
    [SerializeField] private Transform[] queuePoints;

    public MonoBehaviour ClientAt(int index)
    {
        foreach (var pair in activeVisitors)
            if (pair.Value == index) return pair.Key;
        return null;
    }

    private readonly List<MonoBehaviour> waitingQueue =
        new List<MonoBehaviour>();

    private readonly Dictionary<MonoBehaviour, int>
        activeVisitors =
        new Dictionary<MonoBehaviour, int>();

    private readonly List<MonoBehaviour> inactiveVisitors =
        new List<MonoBehaviour>();


    private void Awake()
    {
        if (personnel == null)
            personnel = GetComponent<RoomPersonnel>();
    }


    public int Capacity
    {
        get
        {
            if (personnel == null || servicePoints == null)
                return 0;

            return Mathf.Clamp(
                personnel.WorkingStaff,
                0,
                servicePoints.Length
            );
        }
    }


    public bool TryGetServicePoint(
        MonoBehaviour visitor,
        out Transform servicePoint)
    {
        servicePoint = null;

        if (visitor == null)
            return false;

        CleanupInactiveVisitors();

        // Если место уже закреплено,
        // возвращаем его повторно.
        if (activeVisitors.TryGetValue(
            visitor,
            out int assignedIndex))
        {
            servicePoint = servicePoints[assignedIndex];

            return servicePoint != null;
        }

        // Добавляем посетителя в очередь.
        if (!waitingQueue.Contains(visitor))
            waitingQueue.Add(visitor);

        // Соблюдаем порядок очереди.
        if (waitingQueue[0] != visitor)
            return false;

        if (activeVisitors.Count >= Capacity)
            return false;

        // Ищем свободное рабочее место.
        for (int i = 0; i < Capacity; i++)
        {
            if (servicePoints[i] == null)
                continue;

            if (activeVisitors.ContainsValue(i))
                continue;

            activeVisitors.Add(visitor, i);
            waitingQueue.RemoveAt(0);

            servicePoint = servicePoints[i];

            Debug.Log(
                gameObject.name + ": " +
                visitor.name +
                " занял место №" + (i + 1)
            );

            return true;
        }

        return false;
    }


    public Transform GetQueuePoint(
        MonoBehaviour visitor)
    {
        if (queuePoints == null ||
            queuePoints.Length == 0)
        {
            return null;
        }

        int index = waitingQueue.IndexOf(visitor);

        if (index < 0)
            return null;

        index = Mathf.Min(
            index,
            queuePoints.Length - 1
        );

        return queuePoints[index];
    }


    public void Release(MonoBehaviour visitor)
    {
        if (visitor == null)
            return;

        waitingQueue.Remove(visitor);

        if (activeVisitors.Remove(visitor))
        {
            Debug.Log(
                gameObject.name +
                ": рабочее место освободилось."
            );
        }
    }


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
            activeVisitors.Remove(visitor);

        inactiveVisitors.Clear();
    }
}
