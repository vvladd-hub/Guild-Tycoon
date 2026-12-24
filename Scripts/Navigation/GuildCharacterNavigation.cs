using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public sealed class GuildCharacterNavigation : MonoBehaviour
{
    // Точки взаимодействия и позиции в сохранении отсчитываются
    // на один метр выше пола, в том числе на лестнице.
    public const float PositionOffset = 1f;
    public const float DefaultArrivalTolerance = 0.22f;
    private const int MaxAttempts = 3;
    private const float StuckSeconds = 7f;
    private const float RetryDelay = 0.5f;

    private NavMeshAgent agent;
    private Transform destination;
    private Vector3 destinationPosition;
    private float arrivalTolerance;
    private float bestDistance;
    private Vector3 progressPosition;
    private float progressTime;
    private float routeDeadline;
    private float retryAfter;
    private int attempts;
    private bool routeActive;
    private bool arrived;
    private int requestedFrame = -1;

    public bool Failed { get; private set; }
    private NavMeshAgent Agent => agent != null ? agent : (agent = GetComponent<NavMeshAgent>());

    private void Awake()
    {
        // Разные приоритеты помогают разойтись при встрече в узком проходе.
        Agent.avoidancePriority = 30 + Mathf.Abs(GetHashCode() % 40);
    }

    public bool MoveTo(Transform target, float speed, float tolerance = DefaultArrivalTolerance)
    {
        requestedFrame = Time.frameCount;
        if (target == null)
        {
            if (!Failed)
            {
                CancelRoute();
                Failed = true;
                Debug.LogWarning($"{name}: точка маршрута не назначена.", this);
            }
            return false;
        }

        if (target != destination || (target.position - destinationPosition).sqrMagnitude > 0.01f)
        {
            CancelRoute();
            destination = target;
            destinationPosition = target.position;
            arrivalTolerance = tolerance;
        }

        if (Failed)
            return false;

        if (arrived && IsNearDestination())
            return true;
        arrived = false;

        Agent.speed = speed;
        if (!routeActive)
        {
            if (Time.time >= retryAfter && !TryStartRoute())
                RetryOrFail("не удалось построить полный маршрут");
            return false;
        }

        if (!Agent.isOnNavMesh)
        {
            RetryOrFail("агент вне NavMesh");
            return false;
        }

        if (!Agent.pathPending)
        {
            if (IsNearDestination() && Agent.pathStatus == NavMeshPathStatus.PathComplete &&
                Agent.remainingDistance <= arrivalTolerance)
            {
                StopPath();
                arrived = true;
                return true;
            }
            if (Agent.pathStatus != NavMeshPathStatus.PathComplete || !Agent.hasPath || Agent.isPathStale)
            {
                RetryOrFail();
                return false;
            }
            if (Agent.remainingDistance < bestDistance - 0.15f)
            {
                bestDistance = Agent.remainingDistance;
                progressTime = Time.time;
            }
        }

        if ((transform.position - progressPosition).sqrMagnitude >= 0.04f)
        {
            progressPosition = transform.position;
            progressTime = Time.time;
        }

        // Уступка другому агенту может временно увеличить длину пути.
        // Абсолютный срок попытки всё равно ограничивает колебания на месте.
        if (Time.time >= routeDeadline)
            RetryOrFail("истекло время маршрута");
        else if (Time.time - progressTime >= StuckSeconds)
            RetryOrFail("нет продвижения");

        return false;
    }

    private bool IsNearDestination()
    {
        Vector3 offset = transform.position - destinationPosition;
        return Mathf.Abs(offset.y) <= 0.25f && new Vector2(offset.x, offset.z).magnitude <= arrivalTolerance;
    }

    private bool TryStartRoute()
    {
        attempts++;
        if (!EnsureAgent())
            return false;

        Vector3 floor = destinationPosition - Vector3.up * PositionOffset;
        var filter = new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
        if (!NavMesh.SamplePosition(floor, out NavMeshHit hit, 0.22f, filter) ||
            Mathf.Abs(hit.position.y - floor.y) > 0.2f)
            return false;

        var path = new NavMeshPath();
        if (!Agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
            return false;

        Agent.isStopped = false;
        if (!Agent.SetPath(path))
            return false;

        float length = 0f;
        Vector3[] corners = path.corners;
        for (int i = 1; i < corners.Length; i++)
            length += Vector3.Distance(corners[i - 1], corners[i]);

        routeActive = true;
        bestDistance = length + 0.15f;
        progressPosition = transform.position;
        progressTime = Time.time;
        routeDeadline = Time.time + 12f + length / Mathf.Max(0.1f, Agent.speed) * 3f;
        return true;
    }

    // При появлении или загрузке допустима лишь небольшая коррекция
    // на поверхности своего этажа. Движение к цели выполняет агент.
    public bool EnsureAgent()
    {
        if (Agent.enabled && Agent.isOnNavMesh)
            return true;

        Agent.enabled = false;
        Vector3 floor = transform.position - Vector3.up * PositionOffset;
        var filter = new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
        if (!NavMesh.SamplePosition(floor, out NavMeshHit hit, 0.35f, filter) ||
            Mathf.Abs(hit.position.y - floor.y) > 0.25f)
            return false;

        transform.position = hit.position + Vector3.up * PositionOffset;
        Agent.enabled = true;
        if (!Agent.isOnNavMesh)
        {
            Agent.enabled = false;
            return false;
        }
        Agent.isStopped = true;
        return true;
    }

    private void RetryOrFail(string reason = "путь потерян")
    {
        StopPath();
        if (attempts < MaxAttempts)
        {
            retryAfter = Time.time + RetryDelay;
            return;
        }

        Failed = true;
        Debug.LogWarning($"{name}: маршрут к {destination?.name} недоступен после {attempts} попыток ({reason}).", this);
    }

    private void StopPath()
    {
        routeActive = false;
        if (Agent.enabled && Agent.isOnNavMesh)
        {
            Agent.isStopped = true;
            Agent.ResetPath();
            Agent.velocity = Vector3.zero;
        }
    }

    public void CancelRoute()
    {
        StopPath();
        destination = null;
        arrived = false;
        attempts = 0;
        retryAfter = 0f;
        Failed = false;
    }

    public void Suspend()
    {
        CancelRoute();
        Agent.enabled = false;
    }

    private void LateUpdate()
    {
        // Смена действия или потеря места в очереди отменяет прежний маршрут.
        if (destination != null && !Failed && requestedFrame != Time.frameCount)
            CancelRoute();

        // Неподвижный персонаж остаётся у точки обслуживания, а другие обходят его.
        if (!routeActive && Agent.enabled && Agent.isOnNavMesh)
            Agent.velocity = Vector3.zero;
    }

    private void OnDisable()
    {
        Suspend();
    }
}
