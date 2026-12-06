using System;
using System.Collections;
using UnityEngine;

// Procedural animation for the collage-style characters: idle breathing, walk bob and sway,
// hurt flash with squash, attack telegraph shake, blink (i-frames), spawn pop and death spin.
// Also keeps top-down depth sorting (lower on screen = drawn in front).
public class CharacterAnimator : MonoBehaviour
{
    public SpriteRenderer body;
    public SpriteRenderer shadow;
    public Rigidbody2D rb;

    [Header("Motion")]
    public float bobHeight = 0.07f;
    public float bobSpeed = 13f;
    public float swayAngle = 7f;
    public float breathAmount = 0.025f;
    public int sortingOffset = 0;

    [Header("Colours")]
    public Color hurtColor = new Color(1f, 0.35f, 0.35f, 1f);
    public Color telegraphColor = new Color(1f, 0.55f, 0.15f, 1f);

    Transform visual;
    Vector3 baseScale;
    Vector3 basePos;
    Color baseColor = Color.white;
    float phase;
    float hurt;
    float squash;
    float telegraphUntil;
    float sway;
    bool blinking;
    bool busy; // spawn / death animation owns the transform
    float seed;

    void Awake()
    {
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        visual = body.transform;
        baseScale = visual.localScale;
        basePos = visual.localPosition;
        baseColor = body.color;
        seed = UnityEngine.Random.value * 10f;
    }

    public void SetBaseScale(Vector3 s) { baseScale = s; if (!busy) visual.localScale = s; }
    public void SetBaseColor(Color c) { baseColor = c; }

    public bool FacingLeft
    {
        set { body.flipX = value; }
    }

    public void Hurt(float strength = 1f)
    {
        hurt = Mathf.Max(hurt, strength);
        squash = 0.18f * strength;
    }

    public void Telegraph(float duration) => telegraphUntil = Time.time + duration;

    public void SetBlink(bool on)
    {
        blinking = on;
        if (!on) SetAlpha(1f);
    }

    public void Punch(float amount) => squash = Mathf.Max(squash, amount);

    void SetAlpha(float a)
    {
        var c = body.color;
        c.a = a;
        body.color = c;
    }

    void LateUpdate()
    {
        int order = sortingOffset - Mathf.RoundToInt(transform.position.y * 100f);
        body.sortingOrder = order;
        if (shadow != null) shadow.sortingOrder = order - 1;
        if (busy) return;

        float dt = Time.deltaTime;
        float speed = rb != null ? rb.linearVelocity.magnitude : 0f;
        bool moving = speed > 0.25f;
        phase += dt * bobSpeed * (moving ? Mathf.Clamp(speed / 3f, 0.6f, 1.6f) : 0f);
        float t = Time.time + seed;

        Vector3 pos = basePos;
        float targetSway = 0f;
        if (moving)
        {
            pos.y += Mathf.Abs(Mathf.Sin(phase)) * bobHeight;
            targetSway = Mathf.Sin(phase) * swayAngle;
        }
        sway = Mathf.Lerp(sway, targetSway, 1f - Mathf.Exp(-14f * dt));

        float breath = moving ? 0f : Mathf.Sin(t * 2.4f) * breathAmount;
        squash = Mathf.MoveTowards(squash, 0f, dt * 1.2f);
        Vector3 scale = new Vector3(baseScale.x * (1f + squash - breath * 0.5f), baseScale.y * (1f - squash + breath), baseScale.z);

        Color c = baseColor;
        if (Time.time < telegraphUntil)
        {
            pos += (Vector3)(UnityEngine.Random.insideUnitCircle * 0.05f);
            c = Color.Lerp(baseColor, telegraphColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 40f));
        }
        hurt = Mathf.MoveTowards(hurt, 0f, dt * 5f);
        c = Color.Lerp(c, hurtColor, hurt);
        if (blinking) c.a = Mathf.Sin(Time.time * 40f) > 0f ? 0.35f : 1f;
        else c.a = baseColor.a;

        visual.localPosition = pos;
        visual.localRotation = Quaternion.Euler(0f, 0f, sway);
        visual.localScale = scale;
        body.color = c;
    }

    public void PlaySpawn(float duration = 0.35f) => StartCoroutine(SpawnRoutine(duration));

    IEnumerator SpawnRoutine(float duration)
    {
        busy = true;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = t / duration;
            // overshoot ease
            float s = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);
            visual.localScale = baseScale * Mathf.Max(0f, s);
            yield return null;
        }
        visual.localScale = baseScale;
        busy = false;
    }

    public void PlayDeath(Action onDone, float duration = 0.45f, bool spin = true)
    {
        StopAllCoroutines();
        StartCoroutine(DeathRoutine(onDone, duration, spin));
    }

    IEnumerator DeathRoutine(Action onDone, float duration, bool spin)
    {
        busy = true;
        float t = 0f;
        Vector3 startScale = visual.localScale;
        Color c0 = body.color;
        if (shadow != null) shadow.enabled = false;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            if (spin) visual.localRotation = Quaternion.Euler(0, 0, k * 540f);
            visual.localScale = startScale * (1f + 0.3f * Mathf.Sin(k * Mathf.PI)) * (1f - k * 0.85f);
            var c = Color.Lerp(hurtColor, c0, 0.3f);
            c.a = 1f - k;
            body.color = c;
            yield return null;
        }
        onDone?.Invoke();
    }
}
