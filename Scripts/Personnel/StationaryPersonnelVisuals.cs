using UnityEngine;

[DisallowMultipleComponent]
public class StationaryPersonnelVisuals : MonoBehaviour
{
    [SerializeField] private RoomPersonnel personnel;

    [Tooltip("Визуальные сотрудники в порядке рабочих мест. Объекты должны содержать только визуальное представление.")]
    [SerializeField] private GameObject[] workerVisuals;

    private int visibleCount = -1;

    private void OnEnable()
    {
        if (personnel == null)
            personnel = GetComponentInParent<RoomPersonnel>();

        if (personnel != null)
            personnel.PersonnelChanged += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        if (personnel != null)
            personnel.PersonnelChanged -= Refresh;

        visibleCount = -1;
    }

    private void Update()
    {
        // Смена времени суток меняет WorkingStaff без события PersonnelChanged.
        int requiredCount = GetRequiredCount();
        if (visibleCount != requiredCount)
            ApplyVisibleCount(requiredCount);
    }

    private void Refresh()
    {
        ApplyVisibleCount(GetRequiredCount());
    }

    private int GetRequiredCount()
    {
        if (personnel == null || workerVisuals == null)
            return 0;

        return Mathf.Clamp(personnel.WorkingStaff, 0, workerVisuals.Length);
    }

    private void ApplyVisibleCount(int count)
    {
        if (workerVisuals != null)
        {
            for (int i = 0; i < workerVisuals.Length; i++)
            {
                GameObject worker = workerVisuals[i];
                bool shouldBeVisible = i < count;

                if (worker != null && worker.activeSelf != shouldBeVisible)
                    worker.SetActive(shouldBeVisible);
            }
        }

        visibleCount = count;
    }
}
