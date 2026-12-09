using UnityEngine;

// Every tunable value for the support companion: when it is summoned, how it moves, fights,
// heals and survives. One asset (Assets/Data/Companion/SupportCompanion.asset) drives the
// reusable CompanionController, so a different ally only needs a different asset.
[CreateAssetMenu(menuName = "CalGalDelParPan/Companion Data", fileName = "Companion")]
public class CompanionData : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "SUPPORT";
    public Sprite sprite;
    public Sprite portrait;
    public float visualHeight = 1.45f;
    public float colliderRadius = 0.3f;
    public Color bulletTint = new Color(0.55f, 1f, 0.65f);

    [Header("Summon conditions (any one triggers a reinforcement)")]
    [Tooltip("No reinforcement before this level number (keeps the opening levels unassisted).")]
    public int earliestLevel = 2;
    [Tooltip("Summon on levels flagged 'Difficult Level' once this share of the kill quota is reached (the wave has ramped up).")]
    public bool summonOnDifficultWave = true;
    [Range(0f, 1f)] public float difficultWaveProgress = 0.45f;
    [Tooltip("Summon when this many enemies are within the radius around the player.")]
    public bool summonWhenSurrounded = true;
    public int surroundedEnemyCount = 5;
    public float surroundedRadius = 3.2f;
    [Tooltip("Seconds the player must stay surrounded before help is sent.")]
    public float surroundedTime = 0.75f;
    [Tooltip("Summon when the player's health drops to or below this fraction of max.")]
    public bool summonOnLowHealth = true;
    [Range(0f, 1f)] public float lowHealthFraction = 0.3f;
    [Tooltip("Summon shortly after a boss fight starts on levels flagged 'Difficult Level'.")]
    public bool summonOnDifficultBoss = true;
    public float bossSummonDelay = 2.5f;

    [Header("Summon limits")]
    public int maxSummonsPerLevel = 1;
    [Tooltip("Total reinforcements available in one run (Retry Level refunds the ones used on that level).")]
    public int maxSummonsPerRun = 4;
    public float spawnMinDistance = 1.6f;
    public float spawnMaxDistance = 3.4f;

    [Header("Movement")]
    public float moveSpeed = 4.6f;
    public float acceleration = 14f;
    [Tooltip("Preferred distance band from the player while idle.")]
    public float followMinDistance = 1.3f;
    public float followMaxDistance = 2.4f;
    [Tooltip("Looser band while fighting.")]
    public float combatMaxDistance = 4f;
    [Tooltip("Warp back next to the player if separated by more than this.")]
    public float teleportDistance = 14f;

    [Header("Combat")]
    [Tooltip("Damage per shot. The player's base attack is 10, so the companion matches one base player bullet.")]
    public int attackDamage = 10;
    [Tooltip("Seconds between shots. The player fires every 0.16 s, so the companion's damage output stays well below the player's.")]
    public float fireInterval = 0.5f;
    [Tooltip("Slower fire against bosses so the player still does most of the work.")]
    public float bossFireInterval = 0.8f;
    public float bulletSpeed = 15f;
    public float attackRange = 7.5f;
    [Tooltip("Only enemies within this distance of the player are engaged (the companion assists, it doesn't clear the map).")]
    public float leashRange = 8f;
    [Tooltip("Enemies this close to the player are treated as threats and targeted first.")]
    public float threatRadius = 3.5f;
    public float inaccuracy = 5f;

    [Header("Healing")]
    [Tooltip("Fixed HP restored per heal (not a percentage).")]
    public int healAmount = 3;
    public float healCooldown = 10f;
    [Tooltip("Heal when the player's health is below this fraction of max.")]
    [Range(0f, 1f)] public float healThresholdFraction = 0.5f;
    [Tooltip("Below this fraction healing takes priority over shooting.")]
    [Range(0f, 1f)] public float criticalHealthFraction = 0.3f;
    public float healRange = 1.6f;
    public float healCastTime = 0.6f;

    [Header("Survival")]
    public int maxHealth = 8;
    public float invulnerableTime = 0.6f;
    public float knockback = 4f;
    public KeyCode reviveKey = KeyCode.E;
    public float reviveRange = 1.5f;
    [Tooltip("Seconds the player must hold the revive key.")]
    public float reviveTime = 1.6f;
    [Range(0.1f, 1f)] public float reviveHealthFraction = 0.5f;
}
