using System.Collections;
using UnityEngine;

// Attach this to the Player GameObject.
// Aims at the mouse cursor and fires bullets from the FirePoint with Left-click or Ctrl.
// Has a magazine with reloading (R, or automatically when empty) and timed power-ups.
// bulletDamage and fireRate are base values; PlayerStats adds the upgrades (attack, fire rate,
// critical hits, Berserker, Multishot, Piercing Shot) when each shot is fired.
public class PlayerShooting : MonoBehaviour
{
    public GameObject bulletPrefab;   // Assign the Bullet prefab in Inspector
    public Transform firePoint;       // Empty child object marking where bullets spawn
    public float fireRate = 0.16f;    // Seconds between shots (base, before Rapid Fire upgrades)

    [Header("Weapon")]
    public Transform aimPivot;        // rotates toward the mouse; holds the gun
    public SpriteRenderer gunRenderer;
    public GameObject muzzleFlash;
    public int bulletDamage = 10;     // base attack damage per bullet
    public float bulletSpeed = 18f;
    public int magazineSize = 12;
    public float reloadTime = 1.1f;
    [Tooltip("Random spread in degrees for each shot.")]
    public float inaccuracy = 2f;
    [Tooltip("Angle between the three bullets of Spread Shot.")]
    public float spreadAngle = 14f;

    private float nextFireTime = 0f;
    private int ammo;
    private bool reloading;
    private float reloadStart;
    private float rapidUntil, rapidDuration = 1f;
    private float spreadUntil, spreadDuration = 1f;
    private Vector3 gunBasePos;
    private PlayerHealth health;
    private PlayerStats stats;
    private Camera cam;

    public Vector2 AimDirection { get; private set; } = Vector2.right;
    public int Ammo => ammo;
    public int MagazineSize => magazineSize;
    public bool IsReloading => reloading;
    public float ReloadProgress => reloading ? Mathf.Clamp01((Time.time - reloadStart) / reloadTime) : 1f;
    public float RapidFireRemaining => Mathf.Clamp01((rapidUntil - Time.time) / rapidDuration);
    public float SpreadShotRemaining => Mathf.Clamp01((spreadUntil - Time.time) / spreadDuration);

    void Awake()
    {
        ammo = magazineSize;
        health = GetComponent<PlayerHealth>();
        stats = GetComponent<PlayerStats>();
        if (gunRenderer != null) gunBasePos = gunRenderer.transform.localPosition;
        if (muzzleFlash != null) muzzleFlash.SetActive(false);
    }

    void Start()
    {
        cam = Camera.main;
        PushUI();
    }

    bool CanShoot
    {
        get
        {
            if (health != null && health.IsDead) return false;
            var gm = GameManager.Instance;
            return gm == null || gm.State == GameState.Playing || gm.State == GameState.Transition;
        }
    }

    void Update()
    {
        if (Time.timeScale <= 0f || cam == null) return;
        if (health != null && health.IsDead) return;

        Aim();

        if (reloading)
        {
            if (Time.time - reloadStart >= reloadTime)
            {
                reloading = false;
                ammo = magazineSize;
            }
            PushUI();
        }

        if (gunRenderer != null)
            gunRenderer.transform.localPosition = Vector3.Lerp(gunRenderer.transform.localPosition, gunBasePos, 1f - Mathf.Exp(-20f * Time.deltaTime));

        if (!CanShoot) return;

        if (GameInput.ReloadPressed && !reloading && ammo < magazineSize)
            StartReload();

        // left click / Ctrl, or the right joystick pushed past its fire dead zone
        bool fireHeld = GameInput.FireHeld;
        if (fireHeld && Time.time >= nextFireTime)
        {
            if (reloading) return;
            if (ammo <= 0)
            {
                AudioManager.Play(Sfx.Empty, 0.6f);
                StartReload();
                return;
            }
            Shoot();
            float interval = stats != null ? stats.FireInterval : fireRate;
            float rate = Time.time < rapidUntil ? interval * 0.5f : interval;
            nextFireTime = Time.time + rate;
        }
    }

    void Aim()
    {
        if (GameInput.TouchMode)
        {
            // right stick aims; with it released, face the direction of movement
            if (GameInput.TouchAimActive) AimDirection = GameInput.TouchAim.normalized;
            else if (GameInput.TouchMove.sqrMagnitude > 0.04f) AimDirection = GameInput.TouchMove.normalized;
        }
        else
        {
            Vector3 mouseWorldPos = cam.ScreenToWorldPoint(Input.mousePosition);
            mouseWorldPos.z = 0f;
            Vector2 dir = mouseWorldPos - transform.position;
            if (dir.sqrMagnitude > 0.01f) AimDirection = dir.normalized;
        }

        if (aimPivot != null)
        {
            float angle = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
            aimPivot.rotation = Quaternion.Euler(0, 0, angle);
            if (gunRenderer != null)
            {
                gunRenderer.flipY = AimDirection.x < 0f;
                // draw the gun behind the head when aiming up
                gunRenderer.sortingOrder = (AimDirection.y > 0.35f ? -2 : 2) - Mathf.RoundToInt(transform.position.y * 100f);
            }
        }
    }

    void Shoot()
    {
        // Direction from firePoint to mouse position (falls back to aim direction when the cursor is on top of the gun)
        Vector2 direction = AimDirection;
        if (!GameInput.TouchMode)
        {
            Vector3 mouseWorldPos = cam.ScreenToWorldPoint(Input.mousePosition);
            mouseWorldPos.z = 0f;
            direction = mouseWorldPos - firePoint.position;
            if (direction.magnitude < 0.6f || Vector2.Dot(direction, AimDirection) < 0f) direction = AimDirection;
        }
        direction.Normalize();

        // Spread Shot power-up: 3 bullets 14 degrees apart. Multishot upgrade: one more bullet per stack,
        // fanned out evenly around the aim direction (narrower fan when Spread Shot is not active).
        bool spread = Time.time < spreadUntil;
        int extra = stats != null ? stats.ExtraProjectiles : 0;
        int count = (spread ? 3 : 1) + extra;
        var db = UpgradeDatabase.I;
        float step = spread ? spreadAngle : (db != null ? db.multishotAngle : 8f);
        int pierce = stats != null ? stats.Pierce : 0;
        for (int i = 0; i < count; i++)
        {
            float offset = (i - (count - 1) * 0.5f) * step;
            float angle = offset + Random.Range(-inaccuracy, inaccuracy);
            Vector2 d = Quaternion.Euler(0, 0, angle) * direction;
            Bullet bulletScript = Bullet.Spawn(bulletPrefab, firePoint.position);
            bulletScript.fromPlayer = true;
            bool critical = false;
            bulletScript.damage = stats != null ? stats.RollShotDamage(out critical) : bulletDamage;
            bulletScript.critical = critical;
            bulletScript.pierce = pierce;
            bulletScript.speed = bulletSpeed;
            bulletScript.SetDirection(d);
        }

        ammo--;
        if (ammo <= 0) StartReload();

        if (gunRenderer != null) gunRenderer.transform.localPosition = gunBasePos - Vector3.right * 0.12f;
        if (muzzleFlash != null) StartCoroutine(Flash());
        FXManager.Emit(firePoint.position, direction * 1.5f + Random.insideUnitCircle * 0.5f, new Color(1f, 0.9f, 0.5f, 0.8f), 0.08f, 0.15f);
        CameraController.Shake(0.04f, 0.06f);
        AudioManager.Play(Sfx.Shoot, 0.55f, 0.1f);
        PushUI();
    }

    IEnumerator Flash()
    {
        muzzleFlash.SetActive(true);
        muzzleFlash.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(-15f, 15f));
        yield return new WaitForSeconds(0.05f);
        muzzleFlash.SetActive(false);
    }

    public void StartReload()
    {
        if (reloading) return;
        reloading = true;
        reloadStart = Time.time;
        AudioManager.Play(Sfx.Reload, 0.7f, 0f);
        PushUI();
    }

    public void RefillAmmo()
    {
        reloading = false;
        ammo = magazineSize;
        PushUI();
    }

    public void ActivateRapidFire(float duration)
    {
        rapidDuration = duration;
        rapidUntil = Time.time + duration;
        RefillAmmo();
    }

    public void ActivateSpreadShot(float duration)
    {
        spreadDuration = duration;
        spreadUntil = Time.time + duration;
    }

    public void ClearPowerUps()
    {
        rapidUntil = spreadUntil = 0f;
    }

    void PushUI()
    {
        if (UIManager.Instance != null) UIManager.Instance.SetAmmo(ammo, magazineSize, reloading, ReloadProgress);
    }
}
