using UnityEngine;

public enum EnemyAbility { None, Lunge, Shooter }

// Tunable stats for one enemy type. Create more via Assets > Create > CalGalDelParPan > Enemy Data.
[CreateAssetMenu(menuName = "CalGalDelParPan/Enemy Data", fileName = "EnemyData")]
public class EnemyData : ScriptableObject
{
    [Header("Look")]
    public string displayName = "Underling";
    public Sprite sprite;
    [Tooltip("Height of the sprite in world units.")]
    public float visualHeight = 1.0f;
    public float colliderRadius = 0.36f;

    [Header("Stats")]
    public int maxHealth = 3;
    public float moveSpeed = 2.2f;
    public int contactDamage = 1;
    [Tooltip("Seconds between contact hits on the player.")]
    public float attackCooldown = 0.8f;
    [Tooltip("Beyond this distance the enemy wanders instead of chasing.")]
    public float detectionRange = 60f;
    public int scoreValue = 10;
    [Range(0f, 1f)] public float knockbackResistance = 0f;
    [Tooltip("Side-to-side sway while chasing, so groups don't move in single file.")]
    public float weaveAmount = 0.25f;

    [Header("Special ability")]
    public EnemyAbility ability = EnemyAbility.None;
    [Tooltip("Distance at which the ability is used (the enemy's attack range).")]
    public float attackRange = 3.5f;
    public float abilityCooldown = 3f;
    public float windUpTime = 0.45f;
    public float lungeSpeed = 9f;
    public float lungeDuration = 0.35f;
    public Sprite projectileSprite;
    public float projectileSpeed = 6f;
    public int projectileDamage = 1;
}
