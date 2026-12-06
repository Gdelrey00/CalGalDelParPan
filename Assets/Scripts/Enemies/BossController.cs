using System.Collections;
using UnityEngine;

// Boss behaviour shared by the three bosses. A BossData asset decides stats and which attack
// patterns are used. The boss floats over the town (ignores buildings), keeps a preferred distance
// from the player, cycles through its patterns, and gets faster at each phase threshold.
[RequireComponent(typeof(Rigidbody2D))]
public class BossController : MonoBehaviour, IDamageable
{
    public BossData data;

    int health, maxHealth;
    int phase;
    bool active, dead;
    Transform player;
    PlayerHealth playerHealth;
    Rigidbody2D rb;
    CharacterAnimator anim;
    Bounds arena;
    float orbitSign = 1f;
    float nextContact;
    bool charging;
    Vector2 chargeVelocity;

    public float HealthFraction => maxHealth > 0 ? (float)health / maxHealth : 0f;
    public bool IsDead => dead;

    float CooldownScale => phase == 0 ? 1f : phase == 1 ? 0.78f : 0.6f;
    float SpeedScale => 1f + phase * 0.15f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<CharacterAnimator>();
    }

    public void Setup(BossData bossData, float healthMultiplier, Bounds arenaBounds)
    {
        data = bossData;
        maxHealth = Mathf.RoundToInt(data.maxHealth * healthMultiplier);
        health = maxHealth;
        arena = arenaBounds;
        if (anim != null && data.sprite != null)
        {
            anim.body.sprite = data.sprite;
            float h = data.sprite.bounds.size.y;
            anim.SetBaseScale(Vector3.one * (data.visualHeight / h));
            if (anim.shadow != null)
            {
                anim.shadow.transform.localPosition = new Vector3(0f, -data.visualHeight * 0.48f, 0f);
                float sw = anim.shadow.sprite != null ? anim.shadow.sprite.bounds.size.x : 1f;
                anim.shadow.transform.localScale = Vector3.one * (data.visualHeight * 0.7f / sw);
            }
        }
        var col = GetComponent<CircleCollider2D>();
        if (col != null) col.radius = data.contactRadius;
    }

    IEnumerator Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            playerHealth = p.GetComponent<PlayerHealth>();
        }
        // entrance: drop in, roar, shake
        anim.PlaySpawn(0.6f);
        FXManager.Explosion(transform.position, 1.6f);
        AudioManager.Play(Sfx.BossRoar, 1f, 0f);
        CameraController.Shake(0.4f, 0.8f);
        if (UIManager.Instance != null) UIManager.Instance.ShowBoss(data.bossName);
        yield return new WaitForSeconds(1.4f);
        active = true;
        StartCoroutine(AttackLoop());
    }

    bool Playing => GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;

    void FixedUpdate()
    {
        if (!active || dead || player == null || !Playing)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 pos = rb.position;
        Vector2 to = (Vector2)player.position - pos;
        float dist = to.magnitude;
        Vector2 v;
        if (charging)
        {
            v = chargeVelocity;
            if (Random.value < 0.6f) FXManager.Emit(pos, -chargeVelocity * 0.05f, new Color(1f, 0.5f, 0.3f, 0.7f), 0.5f, 0.35f, GameAssets.I.circle, 0.1f);
        }
        else
        {
            Vector2 dir = to / Mathf.Max(dist, 0.001f);
            Vector2 side = new Vector2(-dir.y, dir.x) * orbitSign;
            float radial = Mathf.Clamp((dist - data.preferredDistance) * 0.6f, -1f, 1f);
            v = (dir * radial + side * 0.55f) * data.moveSpeed * SpeedScale;
            if (Random.value < 0.004f) orbitSign = -orbitSign;
        }
        Vector2 next = pos + v * Time.fixedDeltaTime;
        // stay inside the map
        float m = data.visualHeight * 0.4f;
        next.x = Mathf.Clamp(next.x, arena.min.x + m, arena.max.x - m);
        next.y = Mathf.Clamp(next.y, arena.min.y + m, arena.max.y - m);
        rb.MovePosition(next);

        // contact damage
        if (dist < data.contactRadius + 0.35f && Time.time >= nextContact && playerHealth != null)
        {
            playerHealth.TakeDamage(data.contactDamage, to);
            nextContact = Time.time + 0.8f;
        }
    }

    IEnumerator AttackLoop()
    {
        int index = Random.Range(0, data.patterns.Length);
        while (!dead)
        {
            while (!Playing) yield return null;
            BossPattern pattern = data.patterns[index % data.patterns.Length];
            index += Random.value < 0.7f ? 1 : 2;
            yield return StartCoroutine(Execute(pattern));
            yield return new WaitForSeconds(data.attackCooldown * CooldownScale);
        }
    }

    IEnumerator Execute(BossPattern pattern)
    {
        switch (pattern)
        {
            case BossPattern.AimedSpread:
            {
                int volleys = 3;
                int count = 3 + phase * 2;
                for (int v = 0; v < volleys && !dead; v++)
                {
                    Vector2 aim = Aim();
                    float total = 34f + phase * 10f;
                    for (int i = 0; i < count; i++)
                    {
                        float a = count == 1 ? 0f : Mathf.Lerp(-total / 2, total / 2, i / (float)(count - 1));
                        Fire(Quaternion.Euler(0, 0, a) * aim, 1f);
                    }
                    AudioManager.Play(data.shotSound, 0.7f);
                    yield return Wait(0.38f);
                }
                break;
            }
            case BossPattern.RadialRing:
            {
                int rings = 2 + phase;
                int count = 12 + phase * 4;
                for (int r = 0; r < rings && !dead; r++)
                {
                    float offset = r * 180f / count;
                    for (int i = 0; i < count; i++)
                        Fire(Quaternion.Euler(0, 0, offset + i * 360f / count) * Vector2.right, 0.85f);
                    AudioManager.Play(data.shotSound, 0.8f);
                    CameraController.Shake(0.1f, 0.15f);
                    yield return Wait(0.5f);
                }
                break;
            }
            case BossPattern.Spiral:
            {
                int arms = 2 + (phase >= 2 ? 1 : 0);
                float angle = Random.Range(0f, 360f);
                float duration = 2.4f + phase * 0.4f;
                float t = 0f;
                float turn = Random.value < 0.5f ? 13f : -13f;
                while (t < duration && !dead)
                {
                    for (int a = 0; a < arms; a++)
                        Fire(Quaternion.Euler(0, 0, angle + a * 360f / arms) * Vector2.right, 0.75f);
                    angle += turn;
                    if (Mathf.FloorToInt(t / 0.24f) != Mathf.FloorToInt((t + 0.08f) / 0.24f)) AudioManager.Play(data.shotSound, 0.45f);
                    yield return Wait(0.08f);
                    t += 0.08f;
                }
                break;
            }
            case BossPattern.Burst:
            {
                int shots = 10 + phase * 4;
                for (int i = 0; i < shots && !dead; i++)
                {
                    Fire(Quaternion.Euler(0, 0, Random.Range(-8f, 8f)) * Aim(), 1.25f);
                    AudioManager.Play(data.shotSound, 0.5f);
                    yield return Wait(0.09f);
                }
                break;
            }
            case BossPattern.Charge:
            {
                int charges = 1 + (phase >= 1 ? 1 : 0);
                for (int c = 0; c < charges && !dead; c++)
                {
                    anim.Telegraph(0.7f);
                    AudioManager.Play(Sfx.DashWarn, 0.8f, 0f);
                    yield return Wait(0.7f);
                    chargeVelocity = Aim() * (11f + phase * 2f);
                    charging = true;
                    yield return Wait(0.55f);
                    charging = false;
                    CameraController.Shake(0.2f, 0.2f);
                    // shockwave ring where the charge ends
                    for (int i = 0; i < 8 + phase * 2; i++)
                        Fire(Quaternion.Euler(0, 0, i * 360f / (8 + phase * 2)) * Vector2.right, 0.7f);
                    yield return Wait(0.35f);
                }
                break;
            }
            case BossPattern.Summon:
            {
                if (data.summonType == null) break;
                var spawner = FindAnyObjectByType<EnemySpawner>();
                if (spawner == null || Enemy.Active.Count >= 8) break;
                anim.Telegraph(0.6f);
                AudioManager.Play(Sfx.BossRoar, 0.6f, 0.1f);
                yield return Wait(0.6f);
                int n = data.summonCount + phase;
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = (Vector2)transform.position + (Vector2)(Quaternion.Euler(0, 0, i * 360f / n) * Vector2.right) * 2.2f;
                    if (Pathfinder.Instance != null && !Pathfinder.Instance.IsWalkable(p)) continue;
                    spawner.SpawnAt(data.summonType, p, 1f);
                }
                yield return Wait(0.8f);
                break;
            }
        }
    }

    // pauses while the game is paused/cut away
    IEnumerator Wait(float seconds)
    {
        float t = 0f;
        while (t < seconds)
        {
            if (Playing) t += Time.deltaTime;
            yield return null;
        }
    }

    Vector2 Aim()
    {
        if (player == null) return Vector2.down;
        Vector2 d = player.position - transform.position;
        return d.sqrMagnitude > 0.001f ? d.normalized : Vector2.down;
    }

    void Fire(Vector2 dir, float speedScale)
    {
        if (dead) return;
        var a = GameAssets.I;
        var go = Instantiate(a.enemyBulletPrefab, transform.position, Quaternion.identity);
        var b = go.GetComponent<Bullet>();
        b.fromPlayer = false;
        b.lifeTime = 6f;
        Sprite s = data.projectileSprite != null ? data.projectileSprite : a.orbRed;
        b.Init(dir, data.projectileSpeed * speedScale * (1f + phase * 0.1f), data.projectileDamage, s, data.projectileScale, data.projectileFacesDirection, new Color(1f, 0.5f, 0.35f));
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (dead || !active || !Playing) return;
        health = Mathf.Max(0, health - amount);
        anim.Hurt(0.6f);
        FXManager.DamageNumber((Vector2)transform.position + Random.insideUnitCircle * 0.8f + Vector2.up, amount, new Color(1f, 0.95f, 0.6f));
        AudioManager.Play(Sfx.EnemyHit, 0.35f, 0.2f);
        if (UIManager.Instance != null) UIManager.Instance.SetBossHealth(HealthFraction);

        // phase changes
        if (data.phaseThresholds != null && phase < data.phaseThresholds.Length && HealthFraction <= data.phaseThresholds[phase])
        {
            phase++;
            anim.SetBaseColor(Color.Lerp(Color.white, data.enrageTint, phase / (float)data.phaseThresholds.Length));
            AudioManager.Play(Sfx.BossRoar, 0.9f, 0f);
            CameraController.Shake(0.35f, 0.6f);
            FXManager.Popup((Vector2)transform.position + Vector2.up * (data.visualHeight * 0.6f), phase == 1 ? "ENRAGED!" : "FURIOUS!", new Color(1f, 0.3f, 0.3f), 5f, 1.2f);
            // reward the player with a heal at each phase change
            if (player != null) PickUp.Spawn((Vector2)player.position + Random.insideUnitCircle.normalized * 2f, PickUp.PickUpType.Heal);
        }

        if (health <= 0) StartCoroutine(Die());
    }

    IEnumerator Die()
    {
        dead = true;
        active = false;
        charging = false;
        rb.linearVelocity = Vector2.zero;
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        Bullet.ClearEnemyProjectiles();
        // the fight is over: stop the adds and keep the player safe during the death sequence
        var spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner != null) spawner.StopSpawning();
        foreach (var e in Enemy.Active.ToArray()) e.Despawn();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(data.scoreValue);
            GameManager.Instance.SetState(GameState.Transition);
        }
        FXManager.Popup((Vector2)transform.position + Vector2.up * 1.5f, "+" + data.scoreValue, new Color(1f, 0.9f, 0.3f), 6f, 1.5f);
        AudioManager.Play(Sfx.BossRoar, 1f, 0f);
        for (int i = 0; i < 7; i++)
        {
            FXManager.Explosion((Vector2)transform.position + Random.insideUnitCircle * data.visualHeight * 0.45f, Random.Range(0.8f, 1.4f));
            AudioManager.Play(Sfx.Explosion, 0.7f, 0.2f);
            anim.Hurt();
            yield return new WaitForSeconds(0.2f);
        }
        FXManager.Explosion(transform.position, 2.5f);
        AudioManager.Play(Sfx.Explosion, 1f, 0f);
        if (UIManager.Instance != null) UIManager.Instance.HideBoss();
        bool done = false;
        anim.PlayDeath(() => done = true, 0.8f);
        while (!done) yield return null;
        if (LevelManager.Instance != null) LevelManager.Instance.NotifyBossDefeated();
        Destroy(gameObject);
    }
}
