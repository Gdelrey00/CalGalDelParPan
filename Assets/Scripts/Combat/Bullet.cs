using UnityEngine;

// Shared by player bullets and enemy/boss projectiles.
// Moves in a straight line with a circle-cast each frame (no tunnelling through walls),
// damages the first valid target it touches, and disappears on walls or after lifeTime.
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

    Vector2 direction = Vector2.right;
    float age;
    int mask;
    SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
    }

    bool insideWall;

    void Start()
    {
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
        age += dt;
        if (age >= lifeTime)
        {
            Destroy(gameObject);
            return;
        }

        float step = speed * dt;
        int activeMask = mask;
        if (insideWall)
        {
            activeMask &= ~Layers.WallMask;
            insideWall = Physics2D.OverlapCircle(transform.position, radius, Layers.WallMask) != null;
        }
        RaycastHit2D hit = Physics2D.CircleCast(transform.position, radius, direction, step, activeMask);
        if (hit.collider != null)
        {
            OnHit(hit);
            return;
        }
        transform.position += (Vector3)(direction * step);
        if (spinSpeed != 0f) transform.Rotate(0, 0, spinSpeed * dt);
    }

    void OnHit(RaycastHit2D hit)
    {
        var target = hit.collider.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(damage, direction);
            FXManager.HitSpark(hit.point, direction, hitColor);
        }
        else
        {
            // wall
            FXManager.HitSpark(hit.point, direction, new Color(0.85f, 0.85f, 0.85f));
        }
        Destroy(gameObject);
    }

    // Called when a level ends so stray enemy shots don't hit the player during transitions.
    public static void ClearEnemyProjectiles()
    {
        foreach (var b in FindObjectsByType<Bullet>())
        {
            if (!b.fromPlayer)
            {
                FXManager.Burst(b.transform.position, b.hitColor, 3, 2f, 0.08f, 0.25f);
                Destroy(b.gameObject);
            }
        }
    }
}
