using UnityEngine;

// Attach this to the Player GameObject.
// The player's attributes after upgrades. Base values stay where they always were
// (PlayerHealth.maxHealth, PlayerShooting.bulletDamage / fireRate, PlayerController.moveSpeed)
// and are never modified at runtime; every upgraded value is recalculated from the base value
// and the stack counts in UpgradeRunState, so nothing can be applied twice or multiply up.
// All bonuses are additive on the base value; only Berserker and critical hits are multipliers.
[DisallowMultipleComponent]
public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Tooltip("Damage taken is reduced by Defense but never below this.")]
    public int minimumDamageTaken = 1;

    PlayerHealth health;
    PlayerShooting shooting;
    PlayerController controller;

    void Awake()
    {
        Instance = this;
        Cache();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Cache()
    {
        if (health == null) health = GetComponent<PlayerHealth>();
        if (shooting == null) shooting = GetComponent<PlayerShooting>();
        if (controller == null) controller = GetComponent<PlayerController>();
    }

    static UpgradeDatabase Db => UpgradeDatabase.I;
    static float V(UpgradeType t) => Db != null ? Db.Value(t) : 0f;
    static int S(UpgradeType t) => UpgradeRunState.Stacks(t);

    // ------------------------------------------------------------------ base values
    public int BaseMaxHealth { get { Cache(); return health != null ? health.maxHealth : 10; } }
    public int BaseAttack { get { Cache(); return shooting != null ? shooting.bulletDamage : 10; } }
    public int BaseDefense => 0;
    public float BaseMoveSpeed { get { Cache(); return controller != null ? controller.moveSpeed : 5f; } }
    public float BaseFireInterval { get { Cache(); return shooting != null ? shooting.fireRate : 0.16f; } }

    // ------------------------------------------------------------------ values for a given number of stacks
    // (used for the live stats and for the "current -> new" preview on the upgrade cards)
    public int MaxHealthAt(int stacks) => BaseMaxHealth + Mathf.RoundToInt(V(UpgradeType.Vitality) * stacks);
    public int AttackAt(int stacks) => BaseAttack + Mathf.RoundToInt(V(UpgradeType.Strength) * stacks);
    public int DefenseAt(int stacks) => BaseDefense + Mathf.RoundToInt(V(UpgradeType.Fortitude) * stacks);
    public float MoveSpeedAt(int stacks) => BaseMoveSpeed * (1f + V(UpgradeType.Agility) / 100f * stacks);
    // +X% fire rate = shots per second x (1 + X%), so the cooldown between shots is divided by it
    public float FireIntervalAt(int stacks) => BaseFireInterval / (1f + V(UpgradeType.RapidFire) / 100f * stacks);
    public float CritChanceAt(int stacks) => Mathf.Clamp01((Db != null ? Db.baseCritChance : 0f) + V(UpgradeType.Precision) / 100f * stacks);
    public int ExtraProjectilesAt(int stacks) => Mathf.RoundToInt(V(UpgradeType.Multishot) * stacks);
    public int PierceAt(int stacks) => Mathf.RoundToInt(V(UpgradeType.PiercingShot) * stacks);

    // ------------------------------------------------------------------ live values
    public int MaxHealth => MaxHealthAt(S(UpgradeType.Vitality));
    public int Attack => AttackAt(S(UpgradeType.Strength));
    public int Defense => DefenseAt(S(UpgradeType.Fortitude));
    public float MoveSpeed => MoveSpeedAt(S(UpgradeType.Agility));
    public float FireInterval => FireIntervalAt(S(UpgradeType.RapidFire));
    public float CritChance => CritChanceAt(S(UpgradeType.Precision));
    public float CritMultiplier => Db != null ? Db.critMultiplier : 1.5f;
    public int ExtraProjectiles => ExtraProjectilesAt(S(UpgradeType.Multishot));
    public int Pierce => PierceAt(S(UpgradeType.PiercingShot));
    public float BerserkBonus => V(UpgradeType.Berserker) / 100f;
    public int RegenAmount => Mathf.RoundToInt(V(UpgradeType.Regeneration));

    // Berserker is a condition, not a stored bonus: it is true while HP is below the threshold
    // and false again as soon as HP reaches it, and it is read when a shot is fired.
    public bool BerserkActive
    {
        get
        {
            Cache();
            if (!UpgradeRunState.Has(UpgradeType.Berserker) || health == null || health.IsDead) return false;
            float threshold = Db != null ? Db.berserkThreshold : 0.3f;
            return health.CurrentHealth < MaxHealth * threshold;
        }
    }

    // Damage of one player projectile: attack, x Berserker bonus while active, x critical multiplier on a crit.
    public int RollShotDamage(out bool critical)
    {
        float damage = Attack;
        if (BerserkActive) damage *= 1f + BerserkBonus;
        critical = Random.value < CritChance;
        if (critical) damage *= CritMultiplier;
        return Mathf.Max(1, Mathf.FloorToInt(damage + 0.5f)); // halves round up (12.5 -> 13), unlike Mathf.RoundToInt
    }

    // Damage the player actually takes from a hit of the given strength.
    public int DamageAfterDefense(int amount)
    {
        if (amount <= 0) return 0;
        return Mathf.Max(minimumDamageTaken, amount - Defense);
    }
}
