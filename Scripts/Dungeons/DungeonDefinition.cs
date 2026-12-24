
using UnityEngine;

[CreateAssetMenu(
    fileName = "Dungeon_New",
    menuName = "Guild Tycoon/Dungeon"
)]
public class DungeonDefinition : ScriptableObject
{
    [Header("Основная информация")]
    [SerializeField] private string dungeonId = "forest_01";
    [SerializeField] private string dungeonName = "Лесные руины";

    [TextArea(2, 4)]
    [SerializeField] private string description;

    [SerializeField] private Sprite dungeonIcon;

    [Header("Условия прохождения")]
    [SerializeField, Min(1)]
    private int requiredAdventurers = 2;

    [SerializeField, Min(1f)]
    private float durationSeconds = 120f;

    [Header("Награды")]
    [SerializeField, Min(0)]
    private int goldReward = 180;

    [SerializeField, Min(0)]
    private int crystalReward = 0;

    [SerializeField, Range(1, 100)]
    private int progressReward = 10;

    [Header("Опасность")]
    [SerializeField, Range(0f, 1f)]
    private float injuryChance = 0.15f;
    public string DungeonId => dungeonId;
    public string DungeonName => dungeonName;
    public string Description => description;
    public Sprite DungeonIcon => dungeonIcon;
    public int RequiredAdventurers => requiredAdventurers;
    public float DurationSeconds => durationSeconds;
    public int GoldReward => goldReward;
    public int CrystalReward => crystalReward;
    public int ProgressReward => progressReward;
    public float InjuryChance => injuryChance;
}
