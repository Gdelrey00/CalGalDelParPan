using TMPro;
using UnityEngine;

// Reusable AI for an allied character, driven entirely by a CompanionData asset.
// - Follows the player in a band behind/beside them (out of the line of fire; it never collides
//   with the player), pathfinding around buildings with the shared flow field.
// - Picks targets near the player (threats first), fires weaker shots than the player.
// - Heals the player a fixed amount when they drop below the threshold, on a cooldown,
//   after moving into range; at critical health it stops shooting and rushes to heal.
// - Has its own health. At 0 HP it is downed (no shooting or healing) until the player holds
//   the revive key next to it.
[RequireComponent(typeof(Rigidbody2D))]
public class CompanionController : MonoBehaviour, IDamageable
{
    public CompanionData data;

    [Header("Parts (wired by the builder)")]
    public CharacterAnimator anim;
    public Transform aimPivot;
    public SpriteRenderer gunRenderer;
    public Transform firePoint;
    public GameObject muzzleFlash;
    public SpriteRenderer teamRing;
    public SpriteRenderer healAura;
    public TextMeshPro label;
    public Transform reviveBar;
    public SpriteRenderer reviveFill;
    public GameObject bulletPrefab;
    public Sprite plusSprite;

    enum State { Follow, Healing, Downed, Leaving }
    State state = State.Follow;

    Rigidbody2D rb;
    CircleCollider2D circle;
    PlayerHealth player;
    PlayerShooting playerShooting;
    Transform playerT;

    int health;
    float invulnerableUntil;
    float nextShotTime;
    float nextHealTime;
    float healCastEnd;
    float reviveProgress;
    float retargetTimer;
    float bossSearchTimer;
    float flashUntil;
    float side = 1f; // which side of the player to stand on
    Vector2 velocity, knock;
    Transform target;
    BossController boss;
    Vector2 aimDir = Vector2.right;

    public int Health => health;
    public int MaxHealth => data != null ? data.maxHealth : 1;
    public bool IsDowned => state == State.Downed;
    public bool IsHealing => state == State.Healing;
    public bool IsLeaving => state == State.Leaving;
    public float ReviveProgress => reviveProgress;
    public float HealCooldownRemaining => Mathf.Max(0f, nextHealTime - Time.time);
    public float HealCooldownFraction => data != null && data.healCooldown > 0f ? Mathf.Clamp01(HealCooldownRemaining / data.healCooldown) : 0f;

    static bool Playing => GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        circle = GetComponent<CircleCollider2D>();
        if (anim == null) anim = GetComponent<CharacterAnimator>();
    }

    public void Setup(CompanionData companionData, PlayerHealth playerHealth)
    {
        data = companionData;
        player = playerHealth;
        playerT = player.transform;
        playerShooting = player.GetComponent<PlayerShooting>();
        health = data.maxHealth;
        nextHealTime = Time.time + 1.5f; // short settle-in before the first heal
        invulnerableUntil = Time.time + 1.5f;
        side = Random.value < 0.5f ? -1f : 1f;

        if (anim != null && anim.body != null && data.sprite != null)
        {
            anim.body.sprite = data.sprite;
            anim.SetBaseScale(Vector3.one * (data.visualHeight / Mathf.Max(0.01f, data.sprite.bounds.size.y)));
            anim.PlaySpawn(0.45f);
        }
        if (circle != null) circle.radius = data.colliderRadius;
        if (label != null)
        {
            label.text = data.displayName;
            label.color = new Color(0.55f, 1f, 0.65f);
        }
        if (reviveBar != null) reviveBar.gameObject.SetActive(false);
        if (healAura != null) healAura.enabled = false;
        if (muzzleFlash != null) muzzleFlash.SetActive(false);
    }

    // ------------------------------------------------------------------ frame logic
    void Update()
    {
        if (data == null || player == null) return;
        UpdateVisuals();
        if (!Playing || state == State.Leaving) return;

        if (state == State.Downed)
        {
            UpdateRevive();
            return;
        }

        if (Vector2.Distance(transform.position, playerT.position) > data.teleportDistance)
            WarpNearPlayer();

        bool playerHurt = !player.IsDead && player.CurrentHealth < player.maxHealth;
        bool needsHeal = playerHurt && player.CurrentHealth < player.maxHealth * data.healThresholdFraction;
        bool critical = needsHeal && player.CurrentHealth <= player.maxHealth * data.criticalHealthFraction;
        bool healReady = Time.time >= nextHealTime;

        if (state == State.Healing)
        {
            UpdateHealCast();
            return;
        }

        // start a heal once in range
        if (needsHeal && healReady && Vector2.Distance(transform.position, playerT.position) <= data.healRange)
        {
            BeginHeal();
            return;
        }

        // targeting and shooting (not while rushing to heal a critical player)
        retargetTimer -= Time.deltaTime;
        if (retargetTimer <= 0f || !ValidTarget(target))
        {
            retargetTimer = 0.2f;
            target = PickTarget();
        }
        if (target != null)
        {
            aimDir = ((Vector2)target.position + Vector2.up * 0.3f - (Vector2)firePoint.position).normalized;
            if (!(critical && healReady) && Time.time >= nextShotTime) Shoot();
        }
        else if (velocity.sqrMagnitude > 0.2f)
        {
            aimDir = velocity.normalized;
        }
    }

    void FixedUpdate()
    {
        if (data == null || player == null) return;
        float dt = Time.fixedDeltaTime;
        Vector2 desired = Vector2.zero;

        if (Playing && state == State.Follow)
        {
            bool healPending = !player.IsDead && Time.time >= nextHealTime &&
                               player.CurrentHealth < player.maxHealth * data.healThresholdFraction;
            desired = healPending ? MoveToward(playerT.position, data.healRange * 0.7f, 1.15f) : FollowVelocity();
        }

        velocity = Vector2.MoveTowards(velocity, desired, data.acceleration * dt);
        knock = Vector2.Lerp(knock, Vector2.zero, 1f - Mathf.Exp(-9f * dt));
        rb.linearVelocity = (state == State.Downed || state == State.Leaving || !Playing) ? Vector2.zero : velocity + knock;
    }

    // Stand behind and to one side of the player relative to where they aim, so the companion
    // never blocks their shots; loosen the band during fights.
    Vector2 FollowVelocity()
    {
        Vector2 p = playerT.position;
        Vector2 aim = playerShooting != null ? playerShooting.AimDirection : Vector2.right;
        float dist = Vector2.Distance(transform.position, p);
        bool fighting = target != null;
        float maxBand = fighting ? data.combatMaxDistance : data.followMaxDistance;

        Vector2 back = Quaternion.Euler(0, 0, side * 125f) * aim;
        Vector2 spot = p + back.normalized * Mathf.Lerp(data.followMinDistance, data.followMaxDistance, 0.5f);

        // in front of the player's gun? step aside
        Vector2 fromPlayer = (Vector2)transform.position - p;
        bool inLineOfFire = dist < 6f && Vector2.Dot(fromPlayer.normalized, aim) > 0.85f;

        if (dist > maxBand || dist < data.followMinDistance * 0.6f || inLineOfFire || (!fighting && Vector2.Distance(transform.position, spot) > 0.6f))
        {
            // fall back to the player if the side spot is inside a wall
            if (Physics2D.OverlapCircle(spot, data.colliderRadius, Layers.WallMask) != null) spot = p;
            float speedMul = dist > maxBand + 2f ? 1.2f : (fighting ? 0.75f : 0.9f);
            return MoveToward(spot, 0.3f, speedMul);
        }
        return Vector2.zero;
    }

    Vector2 MoveToward(Vector2 goal, float stopDistance, float speedMul)
    {
        Vector2 pos = rb.position;
        Vector2 to = goal - pos;
        if (to.magnitude <= stopDistance) return Vector2.zero;
        Vector2 dir;
        float r = data.colliderRadius;
        if (Physics2D.CircleCast(pos, r * 0.9f, to.normalized, to.magnitude, Layers.WallMask).collider == null)
            dir = to.normalized;
        else if (Pathfinder.Instance != null)
            dir = Pathfinder.Instance.GetDirection(pos, playerT.position, r); // flow field leads to the player
        else
            dir = to.normalized;
        float slow = Mathf.Clamp01(to.magnitude / 1.2f);
        return dir * data.moveSpeed * speedMul * Mathf.Max(0.35f, slow);
    }

    // ------------------------------------------------------------------ combat
    bool ValidTarget(Transform t)
    {
        if (t == null) return false;
        var e = t.GetComponent<Enemy>();
        if (e != null && e.IsDead) return false;
        var b = t.GetComponent<BossController>();
        if (b != null && b.IsDead) return false;
        return Vector2.Distance(transform.position, t.position) <= data.attackRange * 1.15f;
    }

    bool HasLineOfSight(Vector2 to) =>
        Physics2D.Linecast(firePoint.position, to, Layers.WallMask).collider == null;

    Transform PickTarget()
    {
        Vector2 me = transform.position;
        Vector2 p = playerT.position;
        Transform best = null;
        float bestScore = float.MaxValue;
        foreach (var e in Enemy.Active)
        {
            if (e == null || e.IsDead) continue;
            Vector2 ep = e.transform.position;
            float dPlayer = Vector2.Distance(ep, p);
            float dMe = Vector2.Distance(ep, me);
            if (dMe > data.attackRange || dPlayer > data.leashRange) continue;
            if (!HasLineOfSight(ep)) continue;
            // enemies closing in on the player matter most, then whatever is nearest to us
            float score = dPlayer + dMe * 0.35f;
            if (dPlayer < data.threatRadius) score -= 10f;
            if (score < bestScore) { bestScore = score; best = e.transform; }
        }
        if (best != null) return best;

        bossSearchTimer -= 0.2f;
        if (boss == null && bossSearchTimer <= 0f)
        {
            bossSearchTimer = 1f;
            boss = FindAnyObjectByType<BossController>();
        }
        if (boss != null && !boss.IsDead && Vector2.Distance(boss.transform.position, me) <= data.attackRange * 1.3f)
            return boss.transform;
        return null;
    }

    void Shoot()
    {
        bool vsBoss = target != null && target.GetComponent<BossController>() != null;
        nextShotTime = Time.time + (vsBoss ? data.bossFireInterval : data.fireInterval) * Random.Range(0.9f, 1.15f);
        Vector2 dir = Quaternion.Euler(0, 0, Random.Range(-data.inaccuracy, data.inaccuracy)) * aimDir;
        var go = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
        var b = go.GetComponent<Bullet>();
        b.fromPlayer = true; // player-side mask: never hits the player or the companion
        b.Init(dir, data.bulletSpeed, data.attackDamage, null, 0.85f, true, data.bulletTint);
        var sr = go.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.color = data.bulletTint;
        if (muzzleFlash != null) { muzzleFlash.SetActive(true); flashUntil = Time.time + 0.05f; }
        if (aimPivot != null) aimPivot.localPosition -= (Vector3)(dir * 0.05f);
        AudioManager.Play(Sfx.Shoot, 0.35f, 0.1f);
    }

    // ------------------------------------------------------------------ healing
    void BeginHeal()
    {
        state = State.Healing;
        healCastEnd = Time.time + data.healCastTime;
        if (anim != null) { anim.Glow(new Color(0.4f, 1f, 0.5f), data.healCastTime); anim.Punch(0.12f); }
        if (healAura != null) healAura.enabled = true;
        target = null;
    }

    void UpdateHealCast()
    {
        Vector2 me = transform.position;
        Vector2 p = playerT.position;
        float k = 1f - Mathf.Clamp01((healCastEnd - Time.time) / data.healCastTime);
        if (healAura != null)
        {
            healAura.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.6f, k);
            var c = healAura.color; c.a = 0.85f * (1f - k * 0.6f); healAura.color = c;
        }
        // green motes stream from the companion to the player
        if (Random.value < 0.6f)
        {
            Vector2 from = me + Random.insideUnitCircle * 0.3f + Vector2.up * 0.4f;
            FXManager.Emit(from, (p - from) * 2.2f + Vector2.up, new Color(0.45f, 1f, 0.55f), 0.22f, 0.45f, plusSprite, 0.05f, 1.5f);
        }

        if (player.IsDead || Vector2.Distance(me, p) > data.healRange * 2.2f)
        {
            EndHealCast(); // player moved away: cancel, cooldown not spent
            return;
        }
        if (Time.time < healCastEnd) return;

        int missing = player.maxHealth - player.CurrentHealth;
        int amount = Mathf.Min(data.healAmount, missing);
        if (amount > 0)
        {
            player.Heal(amount);
            nextHealTime = Time.time + data.healCooldown;
            Vector2 head = p + Vector2.up * 0.7f;
            FXManager.Popup(head, "+" + amount + " HP", new Color(0.35f, 1f, 0.45f), 4.4f, 1.6f);
            for (int i = 0; i < 14; i++)
                FXManager.Emit(p + Random.insideUnitCircle * 0.5f, new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(1.2f, 2.6f)),
                    new Color(0.45f, 1f, 0.55f), Random.Range(0.18f, 0.3f), Random.Range(0.6f, 0.9f), plusSprite, 0.05f, 1.2f);
            FXManager.Burst(p, new Color(0.5f, 1f, 0.6f), 10, 3f, 0.12f, 0.45f);
            AudioManager.Play(Sfx.Heal, 0.8f, 0f);
        }
        EndHealCast();
    }

    void EndHealCast()
    {
        state = State.Follow;
        if (healAura != null) healAura.enabled = false;
    }

    // ------------------------------------------------------------------ damage, downed, revive
    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (state == State.Downed || state == State.Leaving || !Playing || Time.time < invulnerableUntil) return;
        health = Mathf.Max(0, health - amount);
        invulnerableUntil = Time.time + data.invulnerableTime;
        if (anim != null) anim.Hurt();
        if (hitDirection.sqrMagnitude > 0.001f) knock += hitDirection.normalized * data.knockback;
        FXManager.DamageNumber((Vector2)transform.position + Vector2.up * 0.9f, amount, new Color(1f, 0.55f, 0.4f));
        FXManager.Burst(transform.position, new Color(1f, 0.4f, 0.35f), 6, 3f, 0.1f, 0.35f);
        AudioManager.Play(Sfx.EnemyHit, 0.5f, 0.1f);
        if (health <= 0) GoDown();
    }

    void GoDown()
    {
        if (state == State.Healing) EndHealCast();
        state = State.Downed;
        target = null;
        reviveProgress = 0f;
        velocity = knock = Vector2.zero;
        rb.linearVelocity = Vector2.zero;
        if (circle != null) circle.enabled = false; // enemies and shots pass over a downed ally
        if (aimPivot != null) aimPivot.gameObject.SetActive(false);
        if (anim != null) anim.SetDowned(true);
        FXManager.Burst((Vector2)transform.position + Vector2.up * 0.3f, new Color(0.8f, 0.85f, 0.9f), 16, 4.5f, 0.14f, 0.5f);
        AudioManager.Play(Sfx.CompanionDown, 0.9f, 0f);
        if (CompanionManager.Instance != null) CompanionManager.Instance.NotifyDowned(this);
    }

    void UpdateRevive()
    {
        bool near = !player.IsDead && Vector2.Distance(transform.position, playerT.position) <= data.reviveRange;
        if (near && Input.GetKey(data.reviveKey))
        {
            reviveProgress += Time.deltaTime / data.reviveTime;
            if (Random.value < 0.4f)
                FXManager.Emit((Vector2)transform.position + Random.insideUnitCircle * 0.4f, Vector2.up * 1.5f, new Color(0.45f, 1f, 0.55f), 0.2f, 0.5f, plusSprite, 0.05f, 1.5f);
            if (reviveProgress >= 1f) Revive();
        }
        else
        {
            reviveProgress = Mathf.MoveTowards(reviveProgress, 0f, Time.deltaTime * 0.8f);
        }
    }

    void Revive()
    {
        state = State.Follow;
        reviveProgress = 0f;
        health = Mathf.Max(1, Mathf.CeilToInt(data.maxHealth * data.reviveHealthFraction));
        invulnerableUntil = Time.time + 1.5f;
        if (circle != null) circle.enabled = true;
        if (aimPivot != null) aimPivot.gameObject.SetActive(true);
        if (anim != null) { anim.SetDowned(false); anim.PlaySpawn(0.3f); }
        FXManager.Burst(transform.position, new Color(0.45f, 1f, 0.55f), 18, 4f, 0.14f, 0.5f);
        FXManager.Popup((Vector2)transform.position + Vector2.up * 1.1f, "REVIVED!", new Color(0.45f, 1f, 0.55f), 3.6f, 1f);
        AudioManager.Play(Sfx.Revive, 0.9f, 0f);
        if (CompanionManager.Instance != null) CompanionManager.Instance.NotifyRevived(this);
    }

    // Level cleared: beam out.
    public void Leave()
    {
        if (state == State.Leaving) return;
        if (state == State.Healing) EndHealCast();
        state = State.Leaving;
        if (circle != null) circle.enabled = false;
        if (aimPivot != null) aimPivot.gameObject.SetActive(false);
        if (reviveBar != null) reviveBar.gameObject.SetActive(false);
        if (teamRing != null) teamRing.enabled = false;
        if (label != null) label.text = "";
        Vector2 pos = transform.position;
        for (int i = 0; i < 18; i++)
            FXManager.Emit(pos + new Vector2(Random.Range(-0.35f, 0.35f), Random.Range(-0.5f, 0.6f)), Vector2.up * Random.Range(2f, 5f),
                new Color(0.6f, 1f, 0.7f), Random.Range(0.12f, 0.22f), Random.Range(0.4f, 0.7f), null, 0f, 0.5f);
        if (anim != null) anim.PlayBeamOut(() => Destroy(gameObject), 0.5f);
        else Destroy(gameObject);
    }

    void WarpNearPlayer()
    {
        if (CompanionManager.Instance == null) return;
        if (!CompanionManager.Instance.TryFindSafeSpot(playerT.position, out Vector2 spot)) return;
        FXManager.Burst(transform.position, new Color(0.5f, 1f, 0.6f), 10, 3f, 0.12f, 0.4f);
        rb.position = spot;
        transform.position = spot;
        velocity = Vector2.zero;
        FXManager.Burst(spot, new Color(0.5f, 1f, 0.6f), 14, 3.5f, 0.14f, 0.45f);
    }

    // ------------------------------------------------------------------ visuals
    void UpdateVisuals()
    {
        int baseOrder = -Mathf.RoundToInt(transform.position.y * 100f);
        bool alive = state != State.Downed && state != State.Leaving;

        if (aimPivot != null && alive)
        {
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            aimPivot.rotation = Quaternion.Euler(0, 0, angle);
            aimPivot.localPosition = Vector3.Lerp(aimPivot.localPosition, new Vector3(0, -0.1f, 0), Time.deltaTime * 18f);
            if (gunRenderer != null)
            {
                gunRenderer.flipY = aimDir.x < 0f;
                gunRenderer.sortingOrder = baseOrder + (aimDir.y > 0.35f ? -2 : 2);
            }
            if (anim != null) anim.FacingLeft = aimDir.x < 0f;
        }
        if (muzzleFlash != null && muzzleFlash.activeSelf && Time.time > flashUntil) muzzleFlash.SetActive(false);
        if (anim != null) anim.SetBlink(alive && Time.time < invulnerableUntil && state != State.Healing);

        if (teamRing != null && state != State.Leaving)
        {
            teamRing.sortingOrder = baseOrder - 2;
            var c = teamRing.color;
            c.a = state == State.Downed ? 0.35f + 0.25f * Mathf.Sin(Time.time * 6f) : 0.55f + 0.15f * Mathf.Sin(Time.time * 3f);
            teamRing.color = c;
        }
        if (healAura != null) healAura.sortingOrder = baseOrder + 5;

        if (label != null && state != State.Leaving)
        {
            label.sortingOrder = 3000;
            float labelY = data.visualHeight * (state == State.Downed ? 0.18f : 0.62f);
            label.transform.localPosition = new Vector3(0f, labelY, 0f);
            if (state == State.Downed)
            {
                bool near = Vector2.Distance(transform.position, playerT.position) <= data.reviveRange;
                label.text = near ? "HOLD <color=#FFD84A>" + data.reviveKey + "</color> TO REVIVE" : "DOWN";
                label.color = near ? Color.white : new Color(1f, 0.45f, 0.4f);
            }
            else
            {
                label.text = data.displayName;
                label.color = new Color(0.55f, 1f, 0.65f);
            }
        }
        if (reviveBar != null)
        {
            bool show = state == State.Downed && reviveProgress > 0.01f;
            if (reviveBar.gameObject.activeSelf != show) reviveBar.gameObject.SetActive(show);
            if (show) reviveBar.localPosition = new Vector3(0f, data.visualHeight * 0.18f + 0.32f, 0f);
            if (show && reviveFill != null)
            {
                reviveFill.transform.localScale = new Vector3(reviveProgress, 1f, 1f);
                reviveFill.transform.localPosition = new Vector3(-0.5f + reviveProgress * 0.5f, 0f, 0f);
            }
        }
    }
}
