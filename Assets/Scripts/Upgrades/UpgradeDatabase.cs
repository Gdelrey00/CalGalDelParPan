using UnityEngine;

// The upgrade configuration: the list of upgrades, rarity odds and colours, and the shared
// combat values used by the upgrade effects (critical hits, Berserker, Regeneration, Multishot).
[CreateAssetMenu(menuName = "CalGalDelParPan/Upgrade Database", fileName = "UpgradeDatabase")]
public class UpgradeDatabase : ScriptableObject
{
    public UpgradeData[] upgrades;

    [Header("Rarity (Common, Rare, Epic, Legendary)")]
    [Tooltip("Relative chance of each rarity when a card is rolled. Rarities with no eligible upgrade are skipped and the rest renormalised.")]
    public float[] rarityWeights = { 60f, 25f, 12f, 3f };
    public Color[] rarityColors =
    {
        new Color(0.62f, 0.64f, 0.68f), // Common: gray
        new Color(0.27f, 0.55f, 1f),    // Rare: blue
        new Color(0.68f, 0.36f, 0.95f), // Epic: purple
        new Color(1f, 0.8f, 0.2f),      // Legendary: gold
    };

    [Header("Selection")]
    [Tooltip("Cards offered after each cleared level.")]
    public int choicesPerLevel = 3;
    [Tooltip("Clicks and taps are ignored for this long after the screen opens (stops a held fire button from picking a card).")]
    public float inputDelay = 0.6f;

    [Header("Critical hits (Precision)")]
    [Tooltip("Critical hit chance before any Precision stacks (0..1).")]
    [Range(0f, 1f)] public float baseCritChance = 0f;
    [Tooltip("Damage multiplier of a critical hit.")]
    public float critMultiplier = 1.5f;

    [Header("Multishot")]
    [Tooltip("Degrees between neighbouring projectiles of a Multishot volley.")]
    public float multishotAngle = 8f;

    [Header("Berserker")]
    [Tooltip("Active while current HP is below this fraction of maximum HP.")]
    [Range(0f, 1f)] public float berserkThreshold = 0.3f;

    [Header("Regeneration")]
    [Tooltip("Seconds of active gameplay between regeneration ticks.")]
    public float regenInterval = 30f;

    [Header("Second Chance")]
    [Tooltip("Invulnerability after Second Chance saves the player.")]
    public float secondChanceInvulnerability = 1.5f;

    public UpgradeData Get(UpgradeType type)
    {
        if (upgrades == null) return null;
        foreach (var u in upgrades)
            if (u != null && u.type == type) return u;
        return null;
    }

    public float Value(UpgradeType type) => Get(type) is UpgradeData u ? u.value : 0f;

    public Color RarityColor(UpgradeRarity r)
    {
        int i = (int)r;
        return rarityColors != null && i < rarityColors.Length ? rarityColors[i] : Color.white;
    }

    public static string RarityName(UpgradeRarity r) => r.ToString().ToUpperInvariant();

    // Loaded from Resources so scripts and the run state can reach it without a scene reference.
    static UpgradeDatabase instance;
    public static UpgradeDatabase I
    {
        get
        {
            if (instance == null) instance = Resources.Load<UpgradeDatabase>("UpgradeDatabase");
            return instance;
        }
    }
}
