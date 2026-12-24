using UnityEngine;
using UnityEngine.AI;

// Запечённая сетка не зависит от коллайдеров выбора и текущих визуальных объектов.
[DefaultExecutionOrder(-500)]
public sealed class GuildNavigationSurface : MonoBehaviour
{
    [SerializeField] private NavMeshData navigationData;
    private NavMeshDataInstance instance;

    private void OnEnable()
    {
        if (navigationData != null)
            instance = NavMesh.AddNavMeshData(navigationData);
    }

    private void OnDisable()
    {
        if (instance.valid)
            instance.Remove();
    }
}

