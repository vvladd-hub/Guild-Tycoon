
using UnityEngine;

public class RoomPersonnel : MonoBehaviour
{
    [Header("Доступность профессии")]
    [SerializeField] private bool isAvailable = true;

    [Header("Количество сотрудников")]

    [SerializeField, Min(0)]
    private int hiredStaff = 1;

    [SerializeField, Range(1, 5)]
    private int maxStaff = 5;

    [Header("Разблокировка рабочих мест")]

    [SerializeField, Min(1)]
    private int initialStaffSlots = 1;

    [SerializeField]
    private int[] staffUnlockLevels =
    {
        5, 10, 20, 30
    };
    [Header("Рабочие смены")]
    [SerializeField] private TimeManager timeManager;

    [SerializeField, Min(1)]
    private int nightStaffCount = 1;
    [Header("Экономика персонала")]

    [SerializeField, Min(0)]
    private int hireCost = 500;

    [SerializeField, Min(0)]
    private int salaryPerDay = 100;


    public event System.Action PersonnelChanged;

    public bool IsAvailable => isAvailable;
    public int HiredStaff => hiredStaff;
    public bool IsNightShift =>
    timeManager != null && timeManager.IsNight;

    public int WorkingStaff
    {
        get
        {
            if (!IsAvailable)
                return 0;

            if (IsNightShift)
            {
                return Mathf.Min(
                    hiredStaff,
                    nightStaffCount
                );
            }

            return hiredStaff;
        }
    }
    public int HireCost => hireCost;

    public int SalaryPerDay => salaryPerDay;

    public int TotalSalary =>
        IsAvailable ? hiredStaff * salaryPerDay : 0;

    public int FreeSlots =>
        IsAvailable ? Mathf.Max(0, MaxStaff - hiredStaff) : 0;

    public bool IsFull =>
        FreeSlots == 0;

    public void SetAvailable(bool available)
    {
        if (isAvailable == available)
            return;

        isAvailable = available;
        PersonnelChanged?.Invoke();
    }


    // Текущий доступный лимит персонала.
    public int MaxStaff
    {
        get
        {
            RoomUpgradeData room =
                GetComponent<RoomUpgradeData>();

            int roomLevel =
                room != null ? room.Level : 1;

            int slots = initialStaffSlots;

            if (staffUnlockLevels != null)
            {
                foreach (int unlockLevel in staffUnlockLevels)
                {
                    if (unlockLevel > 1 &&
                        roomLevel >= unlockLevel)
                    {
                        slots++;
                    }
                }
            }

            return Mathf.Clamp(
                slots,
                1,
                maxStaff
            );
        }
    }
    public void LoadPersonnelData(int savedHiredStaff)
    {
        hiredStaff = Mathf.Clamp(
            savedHiredStaff,
            0,
            MaxStaff
        );

        PersonnelChanged?.Invoke();
    }

    public bool TryHire(
        EconomyManager economyManager,
        out string error)
    {
        error = "";

        if (!IsAvailable)
        {
            error = "Эта профессия временно недоступна.";
            return false;
        }

        if (economyManager == null)
        {
            error = "Не назначен менеджер экономики.";
            return false;
        }

        if (IsFull)
        {
            error = "Нет свободных рабочих мест.";
            return false;
        }

        if (economyManager.Gold < hireCost)
        {
            error = "Недостаточно золота!";
            return false;
        }

        economyManager.SpendGold(hireCost);

        hiredStaff++;
        AudioManager.Play(GuildCue.Hire);

        PersonnelChanged?.Invoke();

        Debug.Log(
            "Нанят сотрудник: " +
            gameObject.name + " | " +
            hiredStaff + "/" + MaxStaff
        );

        return true;
    }

    private void OnValidate()
    {
        maxStaff = Mathf.Clamp(maxStaff, 1, 5);

        initialStaffSlots = Mathf.Clamp(
            initialStaffSlots,
            1,
            maxStaff
        );

        hiredStaff = Mathf.Clamp(
            hiredStaff,
            0,
            maxStaff
        );

        hireCost = Mathf.Max(0, hireCost);
        salaryPerDay = Mathf.Max(0, salaryPerDay);
    }
}
