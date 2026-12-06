using UnityEngine;

// Dropped by enemies. Bobs, is pulled toward the player when close, blinks and expires.
// Heal restores health; FireRateBoost (Rapid Fire), SpreadShot and Shield are timed power-ups.
// Requires a trigger Collider2D on the "Pickup" layer.
public class PickUp : MonoBehaviour
{
    public enum PickUpType { Heal, FireRateBoost, SpreadShot, Shield }

    public PickUpType type = PickUpType.Heal;
    public int healAmount = 3;
    public float powerUpDuration = 8f;
    public float lifetime = 12f;
    public float magnetRadius = 1.8f;
    public float magnetSpeed = 7f;

    SpriteRenderer sr;
    Transform visual;
    Transform player;
    float age;
    bool taken;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        visual = sr.transform;
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        ApplySprite();
    }

    public void Setup(PickUpType pickupType)
    {
        type = pickupType;
        ApplySprite();
    }

    // Weighted random choice used by enemy drops: heals are the most common.
    public static PickUpType RandomType()
    {
        float r = Random.value;
        if (r < 0.45f) return PickUpType.Heal;
        if (r < 0.65f) return PickUpType.FireRateBoost;
        if (r < 0.85f) return PickUpType.SpreadShot;
        return PickUpType.Shield;
    }

    void ApplySprite()
    {
        var a = GameAssets.I;
        if (a == null || sr == null) return;
        switch (type)
        {
            case PickUpType.Heal: sr.sprite = a.healSprite; break;
            case PickUpType.FireRateBoost: sr.sprite = a.rapidSprite; break;
            case PickUpType.SpreadShot: sr.sprite = a.spreadSprite; break;
            case PickUpType.Shield: sr.sprite = a.shieldSprite; break;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }
        visual.localPosition = new Vector3(0f, 0.12f + Mathf.Sin(age * 4f) * 0.08f, 0f);
        visual.localScale = Vector3.one * (age < 0.25f ? Mathf.SmoothStep(0f, 1f, age / 0.25f) : 1f);
        sr.enabled = age < lifetime - 3f || Mathf.Sin(age * 25f) > 0f;
        sr.sortingOrder = 50 - Mathf.RoundToInt(transform.position.y * 100f);

        if (player != null)
        {
            Vector2 to = player.position - transform.position;
            if (to.magnitude < magnetRadius)
                transform.position += (Vector3)(to.normalized * magnetSpeed * Time.deltaTime);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || !other.CompareTag("Player")) return;
        taken = true;

        PlayerHealth ph = other.GetComponent<PlayerHealth>();
        PlayerShooting shoot = other.GetComponent<PlayerShooting>();
        Vector2 pos = transform.position;
        switch (type)
        {
            case PickUpType.Heal:
                if (ph != null) ph.Heal(healAmount);
                FXManager.Popup(pos, "+" + healAmount + " HP", new Color(1f, 0.4f, 0.45f));
                AudioManager.Play(Sfx.Pickup);
                break;
            case PickUpType.FireRateBoost:
                if (shoot != null) shoot.ActivateRapidFire(powerUpDuration);
                FXManager.Popup(pos, "RAPID FIRE!", new Color(1f, 0.8f, 0.2f));
                AudioManager.Play(Sfx.PowerUp);
                break;
            case PickUpType.SpreadShot:
                if (shoot != null) shoot.ActivateSpreadShot(powerUpDuration);
                FXManager.Popup(pos, "SPREAD SHOT!", new Color(0.45f, 0.65f, 1f));
                AudioManager.Play(Sfx.PowerUp);
                break;
            case PickUpType.Shield:
                if (ph != null) ph.ActivateShield(powerUpDuration * 1.5f);
                FXManager.Popup(pos, "SHIELD!", new Color(0.35f, 0.95f, 0.6f));
                AudioManager.Play(Sfx.PowerUp);
                break;
        }
        FXManager.Burst(pos, Color.white, 10, 4f, 0.1f, 0.35f);
        Destroy(gameObject);
    }

    public static void Spawn(Vector2 position, PickUpType pickupType)
    {
        var a = GameAssets.I;
        if (a == null || a.pickupPrefab == null) return;
        var go = Instantiate(a.pickupPrefab, position, Quaternion.identity);
        go.GetComponent<PickUp>().Setup(pickupType);
    }
}
