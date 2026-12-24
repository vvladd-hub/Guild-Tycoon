
using UnityEngine;
using System.Collections.Generic;

public class RoomDailyIncomeManager : MonoBehaviour
{
    [Header("Менеджеры")]
    [SerializeField] private TimeManager timeManager;
    [SerializeField] private EconomyManager economyManager;

    [Header("Комнаты с ежедневным доходом")]
    [SerializeField] private RoomUpgradeData[] incomeRooms;

    private void OnEnable()
    {
        if (timeManager != null)
            timeManager.NewDayStarted += PayDailyIncome;
    }

    private void OnDisable()
    {
        if (timeManager != null)
            timeManager.NewDayStarted -= PayDailyIncome;
    }

    private void PayDailyIncome(int day)
    {
        if (economyManager == null)
        {
            Debug.LogWarning(
                "RoomDailyIncomeManager: EconomyManager не назначен."
            );
            return;
        }

        int totalIncome = 0;

        HashSet<RoomUpgradeData> countedRooms =
            new HashSet<RoomUpgradeData>();

        if (incomeRooms != null)
        {
            foreach (RoomUpgradeData room in incomeRooms)
            {
                if (room == null || !room.isActiveAndEnabled)
                    continue;

                if (!room.ShowIncome)
                    continue;

                if (room.TryGetComponent<BedroomRoom>(out var bedroom) && !bedroom.IsPurchased)
                    continue;


                // Защита от случайного дублирования комнаты.
                if (!countedRooms.Add(room))
                    continue;

                totalIncome += Mathf.Max(
                    0,
                    room.GetIncomePerDay(room.Level)
                );
            }
        }

        if (totalIncome > 0)
            economyManager.AddGold(totalIncome);

        Debug.Log(
            "Доход комнат за день " + day +
            ": +" + totalIncome + " золота."
        );
    }
}
