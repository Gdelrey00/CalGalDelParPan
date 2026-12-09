using System.Collections.Generic;
using UnityEngine;

// Shared by player bullets and enemy/boss projectiles.
// Bullets are pooled per prefab (Spawn / Release) so heavy boss patterns don't allocate and
// destroy dozens of objects per second, which matters on phones.
// Moves in a straight line with a circle-cast each frame (no tunnelling through walls),
// damages the first valid target it touches, and disappears on walls or after lifeTime.
// Player bullets with Piercing Shot (pierce > 0) carry on through that many extra enemies,
// never hitting the same enemy twice; walls still stop them.
public class Bullet : MonoBehaviour
{
    public float speed = 18f;
    public float lifeTime = 1.6f;   // destroy itself after this many seconds
    public int damage = 1;
    public bool fromPlayer = true;
    public float radius = 0.08f;
    public bool faceDirection = true;
    public float spinSpeed = 0f;
    public Color hitColor = new Color(1f, 0.85f, 0.3f);
    [System.NonSerialized] public int pierce;       // extra enemies this bullet may pass through (Piercing Shot)
    [System.NonSerialized] public bool critical;    // a critical hit (Precision): shows a CRIT! pop-up on impact

    Vector2 direction = Vector2.right;
    float age;
    int mask;
    SpriteRenderer sr;
    bool insideWall;
    bool started;

    // prefab defaults, restored every time a pooled bullet is reused
    float baseSpeed, baseLife, baseRadius, baseSpin;
    int baseDamage;
    bool baseFace;
    Color baseHit, baseSpriteColor;
    Sprite baseSprite;
    Vector3 baseScale;
    GameObject sourcePrefab;
    readonly HashSet<IDamageable> alreadyHit = new HashSet<IDamageable>();
    static readonly RaycastHit2D[] castHits = new RaycastHit2D[16];

    static readonly Dictionary<GameObject, Stack<Bullet>> pools = new Dictionary<GameObject, Stack<Bullet>>();

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        baseSpeed = speed; baseLife = lifeTime; baseRadius = radius; baseSpin = spinSpeed;
        baseDamage = damage; baseFace = faceDirection; baseHit = hitColor;
        baseScale = transform.localScale;
        if (sr != null) { baseSprite = sr.sprite; baseSpriteColor = sr.color; }
    }

    // Get a bullet from the pool (or create one) at the given position.
    public static Bullet Spawn(GameObject prefab, Vector3 position)
    {
        if (!pools.TryGetValue(prefab, out var stack)) pools[prefab] = stack = new Stack<Bullet>();
        Bullet b = null;
        while (stack.Count > 0 && b == null) b = stack.Pop(); // skip bullets destroyed with an old scene
        if (b == null)
        {
            b = Instantiate(prefab, position, Quaternion.identity).GetComponent<Bullet>();
            b.sourcePrefab = prefab;
        }
        else
        {
            b.ResetToDefaults();
            b.transform.SetPositionAndRotation(position, Quaternion.identity);
            b.gameObject.SetActive(true);
        }
        return b;
    }

    void ResetToDefaults()
    {
        speed = baseSpeed; lifeTime = baseLife; radius = baseRadius; spinSpeed = baseSpin;
        damage = baseDamage; faceDirection = baseFace; hitColor = baseHit;
        transform.localScale = baseScale;
        if (sr != null) { sr.sprite = baseSprite; sr.color = baseSpriteColor; }
        direction = Vector2.right;
        age = 0f;
        started = false;
        pierce = 0;
        critical = false;
        alreadyHit.Clear();
    }

    // Return to the pool (or destroy if it wasn't spawned through the pool).
    public void Release()
    {
        if (sourcePrefab == null) { Destroy(gameObject); return; }
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        pools[sourcePrefab].Push(this);
    }

    void Begin()
    {
        started = true;
        mask = fromPlayer ? Layers.PlayerBulletMask : Layers.EnemyBulletMask;
        // a projectile fired from inside a building (e.g. a hovering boss) ignores walls until it is clear
        insideWall = !fromPlayer && Physics2D.OverlapCircle(transform.position, radius, Layers.WallMask) != null;
    }

    public void SetDirection(Vector2 dir)
    {
        direction = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
        if (faceDirection)
        {
            // Rotate bullet sprite to face movement direction
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }

    // Used for enemy and boss projectiles that share this prefab.
    public void Init(Vector2 dir, float projectileSpeed, int projectileDamage, Sprite sprite, float scale, bool face, Color tint)
    {
        speed = projectileSpeed;
        damage = projectileDamage;
        faceDirection = face;
        if (sprite != null && sr != null) sr.sprite = sprite;
        transform.localScale = Vector3.one * scale;
        radius *= scale;
        hitColor = tint;
        SetDirection(dir);
        if (!face) spinSpeed = 0f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (!started) Begin();
        age += dt;
        if (age >= lifeTime)
        {
            Release();
            return;
        }

        float step = speed * dt;
        int activeMask = mask;
        if (insideWall)
        {
            activeMask &= ~Layers.WallMask;
            insideWall = Physics2D.OverlapCircle(transform.position, radius, Layers.WallMask) != null;
        }
        if (fromPlayer && (pierce > 0 || alreadyHit.Count > 0))
        {
            if (PiercingStep(step, activeMask)) return;
        }
        else
        {
            RaycastHit2D hit = Physics2D.CircleCast(transform.position, radius, direction, step, activeMask);
            if (hit.collider != null)
            {
                OnHit(hit);
                return;
            }
        }
        transform.position += (Vector3)(direction * step);
        if (spinSpeed != 0f) transform.Rotate(0, 0, spinSpeed * dt);
    }

    // Piercing bullets: look at everything along this frame's path, nearest first. Damages each new
    // enemy once; stops at a wall or when it has no pierce left. Returns true if the bullet is gone.
    bool PiercingStep(float step, int activeMask)
    {
        var filter = new ContactFilter2D();
        filter.SetLayerMask(activeMask);
        filter.useTriggers = Physics2D.queriesHitTriggers;
        int n = Physics2D.CircleCast(transform.position, radius, direction, filter, castHits, step);
        // nearest first
        for (int i = 1; i < n; i++)
        {
            var h = castHits[i];
            int j = i - 1;
            while (j >= 0 && castHits[j].distance > h.distance) { castHits[j + 1] = castHits[j]; j--; }
            castHits[j + 1] = h;
        }
        for (int i = 0; i < n; i++)
        {
            var hit = castHits[i];
            var target = hit.collider.GetComponentInParent<IDamageable>();
            if (target == null)
            {
                OnHit(hit); // wall
                return true;
            }
            if (alreadyHit.Contains(target)) continue;
            alreadyHit.Add(target);
            Damage(target, hit.point);
            if (pierce <= 0)
            {
                Release();
                return true;
            }
            pierce--;
        }
        return false;
    }

    void Damage(IDamageable target, Vector2 point)
    {
        target.TakeDamage(damage, direction);
        FXManager.HitSpark(point, direction, hitColor);
        if (critical) FXManager.Popup(point + Vector2.up * 0.5f, "CRIT!", new Color(1f, 0.85f, 0.25f), 2.6f, 0.5f);
    }

    void OnHit(RaycastHit2D hit)
    {
        var target = hit.collider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            Damage(target, hit.point);
        }
        else
        {
            // wall
            FXManager.HitSpark(hit.point, direction, new Color(0.85f, 0.85f, 0.85f));
        }
        Release();
    }

    // Called when a level ends so stray enemy shots don't hit the player during transitions.
    public static void ClearEnemyProjectiles()
    {
        foreach (var b in FindObjectsByType<Bullet>())
        {
            if (!b.fromPlayer)
            {
                FXManager.Burst(b.transform.position, b.hitColor, 3, 2f, 0.08f, 0.25f);
                b.Release();
            }
        }
    }
}
