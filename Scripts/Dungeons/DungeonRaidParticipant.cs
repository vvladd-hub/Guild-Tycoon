using UnityEngine;

public class DungeonRaidParticipant : MonoBehaviour
{
    [Header("Состояние рейда")]
    [SerializeField] private bool reservedForRaid = false;

    public bool IsReservedForRaid => reservedForRaid;

    public bool TryReserve()
    {
        if (reservedForRaid)
            return false;

        reservedForRaid = true;

        return true;
    }

    public void Release()
    {
        reservedForRaid = false;
    }

    // Восстановление резервирования из сохранения.
    public void RestoreReservation(bool reserved)
    {
        reservedForRaid = reserved;
    }
}