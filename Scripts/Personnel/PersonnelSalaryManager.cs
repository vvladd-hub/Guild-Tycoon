using UnityEngine;
using System.Collections.Generic;

public class PersonnelSalaryManager : MonoBehaviour
{
    [Header("Менеджеры")]
    [SerializeField] private TimeManager timeManager;
    [SerializeField] private EconomyManager economyManager;

    [Header("Помещения с персоналом")]
    [SerializeField] private RoomPersonnel[] personnelRooms;


    private void OnEnable()
    {
        if (timeManager != null)
            timeManager.NewDayStarted += PayDailySalaries;
    }


    private void OnDisable()
    {
        if (timeManager != null)
            timeManager.NewDayStarted -= PayDailySalaries;
    }


    public int GetTotalDailySalary()
    {
        int total = 0;

        if (personnelRooms == null)
            return total;

        HashSet<RoomPersonnel> countedRooms =
            new HashSet<RoomPersonnel>();

        foreach (RoomPersonnel personnel in personnelRooms)
        {
            if (personnel == null)
                continue;

            if (!countedRooms.Add(personnel))
                continue;

            total += personnel.TotalSalary;
        }

        return total;
    }


    private void PayDailySalaries()
    {
        if (economyManager == null)
            return;

        int totalSalary = GetTotalDailySalary();

        if (totalSalary <= 0)
            return;

        economyManager.SpendGold(totalSalary);

        Debug.Log(
            "===== ВЫПЛАТА ЗАРПЛАТ ====="
        );

        Debug.Log(
            "Выплачено персоналу: " +
            totalSalary + " монет."
        );

        Debug.Log(
            "Текущий баланс гильдии: " +
            economyManager.Gold
        );
    }


    private void PayDailySalaries(int day)
    {
        PayDailySalaries();
    }
}
