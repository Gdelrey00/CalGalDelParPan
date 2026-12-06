using System.Collections;
using UnityEngine;

// Attach this to the Player GameObject.
// Tracks HP, brief invulnerability after each hit, the Shield power-up, and death.
public class PlayerHealth : MonoBehaviour, IDamageable
{
    public int maxHealth = 10;
    [Tooltip("Seconds of invulnerability after taking a hit.")]
    public float invulnerableTime = 0.8f;
    public float knockbackForce = 6f;
    public GameObject shieldVisual;

    private int currentHealth;
    private float invulnerableUntil;
    private float shieldUntil, shieldDuration = 1f;
    private CharacterAnimator anim;
    private PlayerController controller;

    public int CurrentHealth => currentHealth;
    public bool IsDead { get; private set; }
    public float ShieldRemaining => Mathf.Clamp01((shieldUntil - Time.time) / shieldDuration);

    void Awake()
    {
        currentHealth = maxHealth;
        anim = GetComponent<CharacterAnimator>();
        controller = GetComponent<PlayerController>();
        if (shieldVisual != null) shieldVisual.SetActive(false);
    }

    void Start()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.UpdateHealthUI(currentHealth, maxHealth);
    }

    void Update()
    {
        bool invuln = Time.time < invulnerableUntil;
        if (anim != null) anim.SetBlink(invuln && !IsDead);
        bool shield = Time.time < shieldUntil;
        if (shieldVisual != null && shieldVisual.activeSelf != shield) shieldVisual.SetActive(shield);
        if (shieldVisual != null && shield)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.05f;
            shieldVisual.transform.localScale = Vector3.one * pulse * (ShieldRemaining < 0.25f && Mathf.Sin(Time.time * 30f) > 0 ? 0.92f : 1f);
        }
    }

    public void TakeDamage(int amount)
    {
        TakeDamage(amount, Vector2.zero);
    }

    public void TakeDamage(int amount, Vector2 hitDirection)
    {
        if (IsDead || Time.time < invulnerableUntil) return;
        var gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.Playing) return;

        if (Time.time < shieldUntil)
        {
            // the shield absorbs one hit and breaks
            shieldUntil = 0f;
            invulnerableUntil = Time.time + invulnerableTime;
            FXManager.Burst(transform.position, new Color(0.35f, 0.95f, 0.6f), 16, 6f, 0.12f, 0.4f);
            FXManager.Popup(transform.position, "BLOCKED", new Color(0.35f, 0.95f, 0.6f), 3f);
            AudioManager.Play(Sfx.EnemyHit, 0.8f);
            return;
        }

        currentHealth = Mathf.Max(0, currentHealth - amount);
        invulnerableUntil = Time.time + invulnerableTime;
        if (anim != null) anim.Hurt();
        if (controller != null && hitDirection.sqrMagnitude > 0.001f) controller.ApplyKnockback(hitDirection.normalized * knockbackForce);
        CameraController.Shake(0.22f, 0.25f);
        FXManager.Burst(transform.position, new Color(1f, 0.3f, 0.3f), 10, 4f, 0.12f, 0.4f);
        FXManager.DamageNumber((Vector2)transform.position + Vector2.up * 0.6f, amount, new Color(1f, 0.35f, 0.35f));
        AudioManager.Play(Sfx.PlayerHurt);
        if (UIManager.Instance != null) UIManager.Instance.FlashDamage();

        if (GameManager.Instance != null)
            GameManager.Instance.UpdateHealthUI(currentHealth, maxHealth);

        if (currentHealth <= 0)
            StartCoroutine(Die());
    }

    IEnumerator Die()
    {
        IsDead = true;
        if (controller != null) controller.CanMove = false;
        if (anim != null)
        {
            anim.SetBlink(false);
            anim.PlayDeath(null, 1.0f);
        }
        var aim = GetComponent<PlayerShooting>();
        if (aim != null && aim.aimPivot != null) aim.aimPivot.gameObject.SetActive(false);
        FXManager.Explosion(transform.position, 1.2f);
        AudioManager.Play(Sfx.Explosion);
        if (GameManager.Instance != null) GameManager.Instance.OnPlayerDying();
        yield return new WaitForSeconds(1.3f);
        if (GameManager.Instance != null)
            GameManager.Instance.GameOver();
    }

    public void Heal(int amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        if (GameManager.Instance != null)
            GameManager.Instance.UpdateHealthUI(currentHealth, maxHealth);
    }

    public void ActivateShield(float duration)
    {
        shieldDuration = duration;
        shieldUntil = Time.time + duration;
    }

    public void ResetForRun()
    {
        currentHealth = maxHealth;
        shieldUntil = 0f;
        if (GameManager.Instance != null)
            GameManager.Instance.UpdateHealthUI(currentHealth, maxHealth);
    }
}
