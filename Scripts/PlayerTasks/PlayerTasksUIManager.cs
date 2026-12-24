using UnityEngine;

public class PlayerTasksUIManager : MonoBehaviour
{
    [Header("Менеджер заданий")]
    [SerializeField] private PlayerTaskManager taskManager;

    [Header("Окно заданий")]
    [SerializeField] private GameObject playerTasksWindow;

    [Header("Карточки заданий")]
    [SerializeField] private PlayerTaskCardUI[] taskCards;

    private void OnEnable()
    {
        if (taskManager != null)
            taskManager.TasksChanged += RefreshUI;
    }

    private void OnDisable()
    {
        if (taskManager != null)
            taskManager.TasksChanged -= RefreshUI;
    }

    private void Start()
    {
        RefreshUI();

        if (playerTasksWindow != null)
            GetComponent<UIWindowManager>().CloseWindow(playerTasksWindow);
    }

    public void OpenTasks()
    {
        if (playerTasksWindow == null)
            return;

        GetComponent<UIWindowManager>().OpenWindow(playerTasksWindow, true);

        RefreshUI();
    }

    public void CloseTasks()
    {
        if (playerTasksWindow != null)
            GetComponent<UIWindowManager>().CloseWindow(playerTasksWindow);
    }

    public void RefreshUI()
    {
        if (taskManager == null || taskCards == null)
            return;

        for (int i = 0; i < taskCards.Length; i++)
        {
            if (taskCards[i] == null)
                continue;

            taskCards[i].Refresh(taskManager, i);
        }
    }
}