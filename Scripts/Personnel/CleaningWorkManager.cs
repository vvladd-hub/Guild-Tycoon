using UnityEngine;
using System.Collections.Generic;

public class CleaningWorkManager : MonoBehaviour
{
    [Header("Персонал")]
    [SerializeField] private RoomPersonnel personnel;

    [Header("Уборщицы")]
    [SerializeField] private CleanerController[] cleaners;

    [System.Serializable]
    public class CleaningTarget
    {
        public BedroomRoom room;
        public Transform cleaningPoint;
    }

    [Header("Комнаты для уборки")]
    [SerializeField] private CleaningTarget[] cleaningTargets;

    private readonly Dictionary<BedroomRoom, CleanerController>
        reservedRooms =
        new Dictionary<BedroomRoom, CleanerController>();

    public int WorkingCleanerCount =>
        personnel != null ? personnel.WorkingStaff : 0;

    private void Awake()
    {
        if (personnel == null)
            personnel = GetComponent<RoomPersonnel>();
    }

    private void Update()
    {
        RefreshCleaners();
    }

    private void RefreshCleaners()
    {
        if (cleaners == null)
            return;

        for (int i = 0; i < cleaners.Length; i++)
        {
            CleanerController cleaner = cleaners[i];

            if (cleaner == null)
                continue;

            bool shouldWork = i < WorkingCleanerCount;

            if (shouldWork)
            {
                if (!cleaner.gameObject.activeSelf)
                    cleaner.gameObject.SetActive(true);
            }
            else if (cleaner.IsIdle)
            {
                if (cleaner.gameObject.activeSelf)
                    cleaner.gameObject.SetActive(false);
            }
        }
    }

    public bool CanTakeWork(CleanerController cleaner)
    {
        if (cleaners == null || !isActiveAndEnabled)
            return false;

        int index = System.Array.IndexOf(cleaners, cleaner);

        return index >= 0 && index < WorkingCleanerCount;
    }

    public bool TryReserveRoom(
        CleanerController cleaner,
        out BedroomRoom room,
        out Transform cleaningPoint)
    {
        room = null;
        cleaningPoint = null;

        if (!CanTakeWork(cleaner))
            return false;

        if (cleaningTargets == null)
            return false;

        foreach (CleaningTarget target in cleaningTargets)
        {
            if (target == null ||
                target.room == null ||
                target.cleaningPoint == null)
                continue;

            if (!target.room.IsPurchased || !target.room.IsDirty)
                continue;

            if (reservedRooms.TryGetValue(
                target.room, out CleanerController owner))
            {
                if (owner != null && owner.isActiveAndEnabled)
                    continue;

                reservedRooms.Remove(target.room);
            }

            reservedRooms.Add(target.room, cleaner);

            room = target.room;
            cleaningPoint = target.cleaningPoint;

            Debug.Log(
                cleaner.name +
                " отправилась убирать " + room.name
            );

            return true;
        }

        return false;
    }

    public void ReleaseRoom(
        BedroomRoom room,
        CleanerController cleaner)
    {
        if (room == null)
            return;

        if (reservedRooms.TryGetValue(
            room, out CleanerController owner) &&
            owner == cleaner)
        {
            reservedRooms.Remove(room);
        }
    }
}
