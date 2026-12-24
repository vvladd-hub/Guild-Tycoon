using UnityEngine;

public class CleanerController : MonoBehaviour
{
    [Header("Менеджер уборки")]
    [SerializeField] private CleaningWorkManager workManager;

    [Header("Хозяйственная комната")]
    [SerializeField] private Transform utilityPoint;
    [SerializeField] private RoomUpgradeData utilityUpgradeData;

    [Header("Движение")]
    [SerializeField] private float speed = 2f;

    [Header("Уборка")]
    [SerializeField] private float cleaningTime = 4f;

    private BedroomRoom targetRoom;
    private Transform targetCleaningPoint;

    private float timer;

    public float CleaningProgress => currentState == CleanerState.Cleaning && targetRoom
        ? Mathf.Clamp01(timer / Mathf.Max(.001f, GetCleaningTime())) : -1f;

    private enum CleanerState
    {
        WaitingForWork,
        GoingToRoom,
        Cleaning,
        ReturningToUtility
    }

    private CleanerState currentState =
        CleanerState.WaitingForWork;

    public bool IsIdle =>
        currentState == CleanerState.WaitingForWork;
    private void OnEnable()
    {
        if (utilityPoint == null)
            return;

        if (Vector3.Distance(transform.position, utilityPoint.position) > 0.3f)
            currentState = CleanerState.ReturningToUtility;
        else
            transform.rotation = utilityPoint.rotation;
    }
    private void Update()
    {
        switch (currentState)
        {
            case CleanerState.WaitingForWork:

                if (workManager != null &&
                    workManager.TryReserveRoom(
                        this,
                        out targetRoom,
                        out targetCleaningPoint))
                {
                    currentState =
                        CleanerState.GoingToRoom;
                }

                break;

            case CleanerState.GoingToRoom:

                if (MoveTo(targetCleaningPoint))
                {
                    timer = 0f;
                    currentState = CleanerState.Cleaning;
                    AudioManager.Play(GuildCue.Sweep, transform.position);
                }

                break;

            case CleanerState.Cleaning:

                if (Wait(GetCleaningTime()))
                {
                    if (targetRoom != null)
                        targetRoom.SetClean();

                    ReleaseTargetRoom();

                    currentState =
                        CleanerState.ReturningToUtility;
                }

                break;

            case CleanerState.ReturningToUtility:

                if (MoveTo(utilityPoint))
                {
                    currentState =
                        CleanerState.WaitingForWork;
                }

                break;
        }
    }

    private void ReleaseTargetRoom()
    {
        if (workManager != null)
            workManager.ReleaseRoom(targetRoom, this);

        targetRoom = null;
        targetCleaningPoint = null;
    }

    private float GetCleaningTime()
    {
        if (utilityUpgradeData != null)
        {
            return utilityUpgradeData.GetTimeSeconds(
                utilityUpgradeData.Level
            );
        }

        return cleaningTime;
    }

    private bool MoveTo(Transform target)
    {
        var navigation = GetComponent<GuildCharacterNavigation>();
        if (navigation.MoveTo(target, speed))
            return true;
        if (navigation.Failed)
            enabled = false;
        return false;
    }

    private bool Wait(float duration)
    {
        timer += Time.deltaTime;

        if (timer < duration)
            return false;

        timer = 0f;
        return true;
    }

    private void OnDisable()
    {
        if (TryGetComponent<GuildCharacterNavigation>(out var navigation))
            navigation.CancelRoute();
        ReleaseTargetRoom();

        timer = 0f;

        currentState =
            CleanerState.WaitingForWork;
    }
}