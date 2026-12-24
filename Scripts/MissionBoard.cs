
using UnityEngine;

public class MissionBoard : MonoBehaviour
{
    [System.Serializable]
    public class MissionData
    {
        public string missionName;

        [Min(1f)]
        public float durationSeconds = 20f;

        [Min(0)]
        public int goldReward = 30;
    }

    [Header("Доступные задания")]
    [SerializeField]
    private MissionData[] missions =
    {
        new MissionData
        {
            missionName = "Патрулирование окрестностей",
            durationSeconds = 20f,
            goldReward = 30
        },

        new MissionData
        {
            missionName = "Поиск потерянных припасов",
            durationSeconds = 35f,
            goldReward = 55
        },

        new MissionData
        {
            missionName = "Зачистка логова монстров",
            durationSeconds = 50f,
            goldReward = 90
        }
    };

    public MissionData GetRandomMission()
    {
        if (missions == null || missions.Length == 0)
        {
            Debug.LogWarning(
                "На доске объявлений нет доступных заданий."
            );

            return null;
        }

        int randomIndex = Random.Range(0, missions.Length);

        return missions[randomIndex];
    }
}
