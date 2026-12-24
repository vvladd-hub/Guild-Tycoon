using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class RoomVisualStageController : MonoBehaviour
{
    [Serializable]
    private class VisualGroup
    {
        public string name;
        public VisualVariant[] variants;
    }

    [Serializable]
    private class VisualVariant
    {
        [Min(1)] public int minLevel = 1;
        public GameObject visualObject;

        [Tooltip("Скрыть все объекты группы с этого уровня. Объект не назначать.")]
        public bool hide;
    }

    [Header("Данные комнаты")]
    [SerializeField] private RoomUpgradeData roomData;

    [Header("Независимые визуальные группы")]
    [Tooltip("Варианты должны быть отдельными дочерними визуальными объектами. При равных порогах выбирается первый вариант.")]
    [SerializeField] private VisualGroup[] visualGroups;

    [Header("Прежние визуальные стадии")]
    [Tooltip("Используются только при отсутствии новых визуальных групп.")]
    [SerializeField] private GameObject[] visualStages;

    private RoomUpgradeData subscribedRoom;

    private void OnEnable()
    {
        if (roomData == null)
            roomData = GetComponentInParent<RoomUpgradeData>();

        if (roomData == null)
            return;

        subscribedRoom = roomData;
        subscribedRoom.LevelChanged += RefreshVisuals;
        RefreshVisuals();
    }

    private void OnDisable()
    {
        if (subscribedRoom != null)
            subscribedRoom.LevelChanged -= RefreshVisuals;

        subscribedRoom = null;
    }

    public void RefreshVisuals()
    {
        if (roomData == null)
            return;

        if (visualGroups != null && visualGroups.Length > 0)
            RefreshVisualGroups();
        else
            RefreshLegacyStages();
    }

    private void RefreshVisualGroups()
    {
        var desiredStates = new Dictionary<GameObject, bool>();

        foreach (VisualGroup group in visualGroups)
        {
            if (group == null || group.variants == null)
                continue;

            var groupObjects = new HashSet<GameObject>();
            VisualVariant selected = null;

            foreach (VisualVariant variant in group.variants)
            {
                if (variant == null)
                    continue;

                if (variant.hide)
                {
                    if (variant.visualObject != null)
                        continue;
                }
                else
                {
                    if (!IsVisualObject(variant.visualObject))
                        continue;

                    groupObjects.Add(variant.visualObject);
                }

                if (variant.minLevel < 1 || variant.minLevel > roomData.Level)
                    continue;

                if (selected == null || variant.minLevel > selected.minLevel)
                    selected = variant;
            }

            foreach (GameObject visual in groupObjects)
            {
                // Перекрывающиеся цели делают независимое управление группами невозможным.
                // При конфликте текущие состояния всех объектов остаются прежними.
                foreach (GameObject other in desiredStates.Keys)
                {
                    if (visual.transform.IsChildOf(other.transform) ||
                        other.transform.IsChildOf(visual.transform))
                        return;
                }

                bool shouldBeActive = selected != null &&
                                      !selected.hide &&
                                      selected.visualObject == visual;

                desiredStates.Add(visual, shouldBeActive);
            }
        }

        foreach (KeyValuePair<GameObject, bool> state in desiredStates)
        {
            if (state.Key.activeSelf != state.Value)
                state.Key.SetActive(state.Value);
        }
    }

    private bool IsVisualObject(GameObject visual)
    {
        if (visual == null ||
            visual.transform == transform ||
            !visual.transform.IsChildOf(transform))
            return false;

        // Игровые и физические компоненты должны находиться вне переключаемых визуалов.
        return visual.GetComponentInChildren<MonoBehaviour>(true) == null &&
               visual.GetComponentInChildren<Collider>(true) == null &&
               visual.GetComponentInChildren<Collider2D>(true) == null &&
               visual.GetComponentInChildren<Rigidbody>(true) == null &&
               visual.GetComponentInChildren<Rigidbody2D>(true) == null &&
               visual.GetComponentInChildren<NavMeshAgent>(true) == null &&
               visual.GetComponentInChildren<NavMeshObstacle>(true) == null;
    }

    private void RefreshLegacyStages()
    {
        if (visualStages == null || visualStages.Length == 0)
            return;

        int stageIndex = Mathf.Clamp(
            roomData.GetVisualStageIndex(),
            0,
            visualStages.Length - 1
        );

        for (int i = 0; i < visualStages.Length; i++)
        {
            if (visualStages[i] != null && visualStages[i].activeSelf != (i == stageIndex))
                visualStages[i].SetActive(i == stageIndex);
        }
    }
}
