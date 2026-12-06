using UnityEngine;

// One of the ten levels: which map, which enemies, how many, how fast, and an optional boss.
[CreateAssetMenu(menuName = "CalGalDelParPan/Level Data", fileName = "Level")]
public class LevelData : ScriptableObject
{
    public int levelNumber = 1;
    public string subtitle = "";
    [Tooltip("Index into LevelManager.maps (0 = School, 1 = Hospital, 2 = Police Station).")]
    public int mapIndex = 0;

    [Header("Enemies")]
    public EnemyData[] enemyTypes;
    [Tooltip("Relative spawn weight for each entry in Enemy Types.")]
    public float[] enemyWeights;
    [Tooltip("Enemies to defeat to clear the level (ignored on boss levels).")]
    public int killsRequired = 15;
    public float spawnInterval = 1.5f;
    public float minSpawnInterval = 0.6f;
    public int maxAlive = 8;
    public float healthMultiplier = 1f;
    public float speedMultiplier = 1f;
    [Range(0f, 1f)] public float pickupDropChance = 0.12f;

    [Header("Support companion")]
    [Tooltip("Marks a hard level for the support companion: it is summoned when this level's wave ramps up (or when its boss fight starts). Low health and being surrounded can summon it on any level.")]
    public bool difficultLevel = false;

    [Header("Boss")]
    public BossData boss;
    public float bossHealthMultiplier = 1f;
    [Tooltip("Seconds between reinforcement spawns during the boss fight.")]
    public float bossAddsInterval = 5f;
    public int bossAddsMaxAlive = 4;

    public bool IsBossLevel => boss != null;
}
