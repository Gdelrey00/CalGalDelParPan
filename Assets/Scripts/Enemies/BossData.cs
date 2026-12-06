using UnityEngine;

public enum BossPattern { AimedSpread, RadialRing, Spiral, Charge, Summon, Burst }

// Tunable boss definition: stats, projectile look and the attack patterns it cycles through.
[CreateAssetMenu(menuName = "CalGalDelParPan/Boss Data", fileName = "BossData")]
public class BossData : ScriptableObject
{
    [Header("Look")]
    public string bossName = "PKK BOSS";
    public Sprite sprite;
    public float visualHeight = 3f;
    public Color enrageTint = new Color(1f, 0.6f, 0.6f);

    [Header("Stats")]
    public int maxHealth = 150;
    public float moveSpeed = 1.6f;
    [Tooltip("The boss tries to hover around this distance from the player.")]
    public float preferredDistance = 4.5f;
    public int contactDamage = 2;
    public float contactRadius = 1.0f;
    public int scoreValue = 500;

    [Header("Projectiles")]
    public Sprite projectileSprite;
    public float projectileScale = 1f;
    public bool projectileFacesDirection = true;
    public float projectileSpeed = 6f;
    public int projectileDamage = 1;
    public Sfx shotSound = Sfx.EnemyShot;

    [Header("Attacks")]
    public BossPattern[] patterns = { BossPattern.AimedSpread, BossPattern.RadialRing, BossPattern.Charge };
    [Tooltip("Pause between attack patterns (shrinks as the boss gets angrier).")]
    public float attackCooldown = 1.4f;
    [Tooltip("Health fractions at which the boss enters a new, faster phase.")]
    public float[] phaseThresholds = { 0.6f, 0.3f };
    public EnemyData summonType;
    public int summonCount = 3;
}
