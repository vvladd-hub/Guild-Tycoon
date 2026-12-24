using System.Collections.Generic;
using UnityEngine;

public class TrainingRoom : MonoBehaviour
{
    private RoomPersonnel personnel;

    private RoomPersonnel Personnel
    {
        get
        {
            if (personnel == null)
                personnel = GetComponent<RoomPersonnel>();

            return personnel;
        }
    }

    [Header("Общая система улучшений")]
    [SerializeField] private RoomUpgradeData upgradeData;

    private int CurrentLevel =>
        upgradeData != null ? upgradeData.Level : 1;


    [Header("Улучшения")]
    [SerializeField] private int levelsPerNewSlot = 5;

    [Header("Ускорение обычных заданий")]
    [SerializeField, Range(0.1f, 0.9f)]
    private float maxMissionTimeReduction = 0.60f;

    [SerializeField, Min(1f)]
    private float levelsForHalfBonus = 30f;


    [Header("Тренировка")]
    [SerializeField] private float trainingTime = 3f;

    [Header("Тренировочные места")]
    [SerializeField] private Transform[] trainingPoints;

    [Header("Очередь")]
    [SerializeField] private Transform[] queuePoints;

    private readonly List<AdventurerMovement> waitingAdventurers =
        new List<AdventurerMovement>();

    private readonly Dictionary<AdventurerMovement, int> activeAdventurers =
        new Dictionary<AdventurerMovement, int>();

    private readonly List<AdventurerMovement> inactiveAdventurers =
        new List<AdventurerMovement>();

    private void Awake()
    {
        if (upgradeData == null)
            upgradeData = GetComponent<RoomUpgradeData>();

        if (upgradeData == null)
            Debug.LogWarning(
                "TrainingRoom: не назначен RoomUpgradeData.",
                this
            );
    }

    public float TrainingTime
    {
        get { return trainingTime; }
    }

    public int PhysicalCapacity
    {
        get
        {
            if (trainingPoints == null || trainingPoints.Length == 0)
                return 0;


            int capacityByLevel =
                1 + (CurrentLevel - 1) /
                Mathf.Max(1, levelsPerNewSlot);


            return Mathf.Min(
                capacityByLevel,
                trainingPoints.Length
            );
        }
    }

    public int Capacity
    {
        get
        {
            if (Personnel == null || !Personnel.IsAvailable)
                return PhysicalCapacity;

            return Mathf.Min(
                PhysicalCapacity,
                Personnel.WorkingStaff
            );
        }
    }

    public void JoinQueue(AdventurerMovement adventurer)
    {
        if (adventurer == null || !adventurer.gameObject.activeInHierarchy)
            return;

        if (waitingAdventurers.Contains(adventurer))
            return;

        if (activeAdventurers.ContainsKey(adventurer))
            return;

        waitingAdventurers.Add(adventurer);

        AssignAvailableSlots();
    }

    public bool TryGetTrainingPoint(
        AdventurerMovement adventurer,
        out Transform trainingPoint)
    {
        trainingPoint = null;

        if (adventurer == null || !adventurer.gameObject.activeInHierarchy)
            return false;

        AssignAvailableSlots();

        if (!activeAdventurers.TryGetValue(
                adventurer,
                out int slotIndex))
        {
            return false;
        }

        if (slotIndex < 0 ||
            slotIndex >= trainingPoints.Length)
        {
            return false;
        }

        trainingPoint = trainingPoints[slotIndex];

        return trainingPoint != null;
    }

    public Transform GetQueuePoint(
        AdventurerMovement adventurer)
    {
        if (queuePoints == null ||
            queuePoints.Length == 0)
        {
            return null;
        }

        int queueIndex =
            waitingAdventurers.IndexOf(adventurer);

        if (queueIndex < 0)
            return null;

        queueIndex = Mathf.Min(
            queueIndex,
            queuePoints.Length - 1
        );

        return queuePoints[queueIndex];
    }

    public void FinishTraining(
        AdventurerMovement adventurer)
    {
        activeAdventurers.Remove(adventurer);
        waitingAdventurers.Remove(adventurer);

        AssignAvailableSlots();
    }

    public void CancelTraining(
        AdventurerMovement adventurer)
    {
        activeAdventurers.Remove(adventurer);
        waitingAdventurers.Remove(adventurer);

        AssignAvailableSlots();
    }

    public float GetMissionTimeReduction(int targetLevel)
    {
        float level = Mathf.Max(1, targetLevel);

        float reduction =
            maxMissionTimeReduction *
            level / (level + levelsForHalfBonus);

        return Mathf.Clamp01(reduction);
    }

    public float GetMissionDuration(float baseDuration)
    {
        float reduction =
            GetMissionTimeReduction(CurrentLevel);

        return baseDuration * (1f - reduction);
    }


    private void AssignAvailableSlots()
    {
        CleanupInactiveAdventurers();

        while (waitingAdventurers.Count > 0 &&
               activeAdventurers.Count < Capacity)
        {
            int freeSlot = FindFreeSlot();

            if (freeSlot == -1)
                return;

            AdventurerMovement adventurer =
                waitingAdventurers[0];

            waitingAdventurers.RemoveAt(0);

            if (adventurer == null)
                continue;

            activeAdventurers.Add(
                adventurer,
                freeSlot
            );
        }
    }

    private void CleanupInactiveAdventurers()
    {
        // При восстановлении жильца GameObject уже активен, а сам
        // AdventurerMovement временно отключён до завершения загрузки.
        waitingAdventurers.RemoveAll(adventurer =>
            adventurer == null || !adventurer.gameObject.activeInHierarchy);

        inactiveAdventurers.Clear();
        foreach (var active in activeAdventurers)
        {
            if (active.Key == null || !active.Key.gameObject.activeInHierarchy)
                inactiveAdventurers.Add(active.Key);
        }

        foreach (AdventurerMovement adventurer in inactiveAdventurers)
            activeAdventurers.Remove(adventurer);

        inactiveAdventurers.Clear();
    }

    private int FindFreeSlot()
    {
        for (int i = 0; i < Capacity; i++)
        {
            if (trainingPoints[i] == null)
                continue;

            if (!activeAdventurers.ContainsValue(i))
                return i;
        }

        return -1;
    }
}
