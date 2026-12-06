using System.Collections.Generic;
using UnityEngine;

// Attach this to the Enemy prefab.
// Requires: Rigidbody2D, Collider2D, Tag = "Enemy".
// Chases the player around buildings (flow field, in FixedUpdate), deals contact damage,
// flashes and is knocked back when shot, and adds to the score when defeated.
// Stats come from an EnemyData asset; Underling B also lunges at the player.
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour, IDamageable
{
    public static readonly List<Enemy> Active = new List<Enemy>();

    public EnemyData data;
    public float moveSpeed = 2f;
    public int maxHealth = 3;
    public int contactDamage = 1;
    public float knockbackStrength = 5f;

    private int currentHealth;
    private Transform player;
    private Rigidbody2D rb;
    private CharacterAnimator anim;
    private CircleCollider2D circle;
    private float nextContactTime;
    private Vector2 knockVelocity;
    private bool dead;
    private float seed;
    private float pickupChance;

    private enum Mode { Chase, WindUp, Lunge, Recover }
    private Mode mode = Mode.Chase;
    private float modeTimer;
    private float nextAbilityTime;
    private Vector2 lungeDir;
    private Vector2 wanderDir;
    private float wanderTimer;

    public bool IsDead => dead;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        anim = GetComponent<CharacterAnimator>();
        circle = GetComponent<CircleCollider2D>();
        currentHealth = maxHealth;
        seed = Random.value * 100f;
    }

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    // Called by the spawner right after instantiating.
    public void Setup(EnemyData enemyData, float healthMultiplier, float speedMultiplier, float dropChance)
    {
        data = enemyData;
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(data.maxHealth * healthMultiplier));
        currentHealth = maxHealth;
        moveSpeed = data.moveSpeed * speedMultiplier;
        contactDamage = data.contactDamage;
        pickupChance = dropChance;
        nextAbilityTime = Time.time + Random.Range(1f, data.abilityCooldown);

        if (anim != null && anim.body != null && data.sprite != null)
        {
            anim.body.sprite = data.sprite;
            float h = data.sprite.bounds.size.y;
            anim.SetBaseScale(Vector3.one * (data.visualHeight / Mathf.Max(0.01f, h)));
            if (anim.shadow != null)
            {
                anim.shadow.transform.localPosition = new Vector3(0f, -data.visualHeight * 0.46f, 0f);
                float sw = anim.shadow.sprite != null ? anim.shadow.sprite.bounds.size.x : 1f;
                anim.shadow.transform.localScale = Vector3.one * (data.visualHeight * 0.75f / sw);
            }
            anim.PlaySpawn();
        }
        if (circle != null)
        {
            circle.radius = data.colliderRadius;
            circle.offset = Vector2.zero;
        }
    }

    void Start()
    {
        // Find the player once at start (Player GameObject must be tagged "Player")
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
    }

    bool Playing => GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;

    void FixedUpdate()
    {
        if (dead || player == null || !Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 pos = rb.position;
        Vector2 toPlayer = (Vector2)player.position - pos;
        float dist = toPlayer.magnitude;
        Vector2 desired = Vector2.zero;
        float dt = Time.fixedDeltaTime;

        switch (mode)
        {
            case Mode.Chase:
                if (data != null && dist > data.detectionRange)
                {
                    // out of range: wander
                    wanderTimer -= dt;
                    if (wanderTimer <= 0f) { wanderDir = Random.insideUnitCircle.normalized; wanderTimer = Random.Range(1f, 2.5f); }
                    desired = wanderDir * moveSpeed * 0.4f;
                    break;
                }
                Vector2 dir = Pathfinder.Instance != null
                    ? Pathfinder.Instance.GetDirection(pos, player.position, circle != null ? circle.radius : 0.3f)
                    : toPlayer.normalized;
                // weave so groups spread out instead of marching in a line
                Vector2 side = new Vector2(-dir.y, dir.x);
                float weave = data != null ? data.weaveAmount : 0.2f;
                dir = (dir + side * Mathf.Sin(Time.time * 2.3f + seed) * weave).normalized;
                desired = dir * moveSpeed;
                TryAbility(dist, toPlayer);
                break;

            case Mode.WindUp:
                modeTimer -= dt;
                desired = -toPlayer.normalized * 0.6f; // lean back before the lunge
                if (modeTimer <= 0f)
                {
                    mode = Mode.Lunge;
                    modeTimer = data.lungeDuration;
                    lungeDir = toPlayer.normalized;
                }
                break;

            case Mode.Lunge:
                modeTimer -= dt;
                desired = lungeDir * data.lungeSpeed;
                if (Random.value < 0.5f) FXManager.Emit(pos + Vector2.up * 0.3f, -lungeDir * 0.5f, new Color(0.8f, 0.8f, 0.85f, 0.6f), 0.18f, 0.25f, GameAssets.I.circle, 0.05f);
                if (modeTimer <= 0f) { mode = Mode.Recover; modeTimer = 0.45f; }
                break;

            case Mode.Recover:
                modeTimer -= dt;
                desired = toPlayer.normalized * moveSpeed * 0.3f;
                if (modeTimer <= 0f) mode = Mode.Chase;
                break;
        }

        knockVelocity = Vector2.Lerp(knockVelocity, Vector2.zero, 1f - Mathf.Exp(-9f * dt));
        rb.linearVelocity = desired + knockVelocity;
    }

    void TryAbility(float dist, Vector2 toPlayer)
    {
        if (data == null || data.ability == EnemyAbility.None || Time.time < nextAbilityTime) return;
        if (dist > data.attackRange) return;
        // needs a clear line to the player
        if (Physics2D.Linecast(rb.position, player.position, Layers.WallMask).collider != null) return;
        nextAbilityTime = Time.time + data.abilityCooldown;

        if (data.ability == EnemyAbility.Lunge)
        {
            mode = Mode.WindUp;
            modeTimer = data.windUpTime;
            if (anim != null) anim.Telegraph(data.windUpTime);
            AudioManager.Play(Sfx.DashWarn, 0.35f);
        }
        else if (data.ability == EnemyAbility.Shooter)
        {
            var a = GameAssets.I;
            var go = Instantiate(a.enemyBulletPrefab, rb.position + Vector2.up * 0.4f, Quaternion.identity);
            var b = go.GetComponent<Bullet>();
            b.fromPlayer = false;
            b.Init(toPlayer.normalized, data.projectileSpeed, data.projectileDamage, data.projectileSprite != null ? data.projectileSprite : a.orbRed, 1f, false, new Color(1f, 0.4f, 0.4f));
            AudioManager.Play(Sfx.EnemyShot, 0.5f);
        }
    }

    // Kept for compatibility with the original Bullet API.
    public void TakeDamage(int amount)
    {
        TakeDamage(amount, Vector2.zero);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (dead) return;
        currentHealth -= amount;
        if (anim != null) anim.Hurt();
        float resist = data != null ? data.knockbackResistance : 0f;
        if (mode != Mode.Lunge) knockVelocity += hitDirection.normalized * knockbackStrength * (1f - resist);
        FXManager.DamageNumber((Vector2)transform.position + Vector2.up * 0.9f, amount, Color.white);
        AudioManager.Play(Sfx.EnemyHit, 0.45f, 0.15f);

        if (currentHealth <= 0)
            Die(true);
    }

    void Die(bool awardScore)
    {
        dead = true;
        if (circle != null) circle.enabled = false;
        rb.linearVelocity = Vector2.zero;

        if (awardScore)
        {
            int score = data != null ? data.scoreValue : 10;
            // Notify GameManager to add score before destroying
            if (GameManager.Instance != null)
                GameManager.Instance.AddScore(score);
            FXManager.Popup((Vector2)transform.position + Vector2.up * 1.1f, "+" + score, new Color(1f, 0.9f, 0.3f), 2.8f, 0.7f);
            if (LevelManager.Instance != null) LevelManager.Instance.NotifyEnemyKilled(this);
            if (Random.value < pickupChance)
                PickUp.Spawn(transform.position, PickUp.RandomType());
            AudioManager.Play(Sfx.EnemyDie, 0.7f);
        }
        FXManager.Burst((Vector2)transform.position + Vector2.up * 0.4f, new Color(0.82f, 0.84f, 0.9f), 14, 5f, 0.14f, 0.5f);
        FXManager.Burst((Vector2)transform.position + Vector2.up * 0.4f, new Color(1f, 0.35f, 0.3f), 6, 3f, 0.1f, 0.4f);
        if (anim != null) anim.PlayDeath(() => Destroy(gameObject), 0.4f);
        else Destroy(gameObject);
    }

    // Removes the enemy without score (used when a level is cleared).
    public void Despawn()
    {
        if (!dead) Die(false);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        if (dead || Time.time < nextContactTime) return;
        // enemies that bump into the support companion hurt it too
        var ally = collision.gameObject.GetComponent<CompanionController>();
        if (ally != null)
        {
            Vector2 d = collision.transform.position - transform.position;
            ally.TakeDamage(contactDamage, d);
            nextContactTime = Time.time + (data != null ? data.attackCooldown : 0.8f);
            knockVelocity -= d.normalized * 3f;
            return;
        }
        if (!collision.gameObject.CompareTag("Player")) return;
        PlayerHealth ph = collision.gameObject.GetComponent<PlayerHealth>();
        if (ph != null)
        {
            Vector2 dir = collision.transform.position - transform.position;
            ph.TakeDamage(contactDamage, dir);
            nextContactTime = Time.time + (data != null ? data.attackCooldown : 0.8f);
            knockVelocity -= dir.normalized * 3f; // bounce off
            if (mode == Mode.Lunge) { mode = Mode.Recover; modeTimer = 0.5f; }
        }
    }

    void OnCollisionEnter2D(Collision2D collision) => OnCollisionStay2D(collision);
}
