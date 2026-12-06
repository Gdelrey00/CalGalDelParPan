using UnityEngine;

// One pooled sprite particle, driven by FXManager.
public class SimpleParticle : MonoBehaviour
{
    [HideInInspector] public SpriteRenderer sr;
    [HideInInspector] public FXManager owner;

    Vector2 velocity;
    Color color;
    float size0, size1, life, age, drag, spin, fadeStart;

    public void Play(Vector2 pos, Vector2 vel, Color c, float startSize, float endSize, float lifetime, float dragAmount, float spinSpeed, float fadeFrom)
    {
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        velocity = vel;
        color = c;
        size0 = startSize;
        size1 = endSize;
        life = Mathf.Max(0.01f, lifetime);
        age = 0f;
        drag = dragAmount;
        spin = spinSpeed;
        fadeStart = fadeFrom;
        Apply(0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= life)
        {
            owner.Release(this);
            return;
        }
        velocity *= Mathf.Exp(-drag * dt);
        transform.position += (Vector3)(velocity * dt);
        transform.Rotate(0, 0, spin * dt);
        Apply(age / life);
    }

    void Apply(float k)
    {
        float s = Mathf.Lerp(size0, size1, k);
        // sprites are imported so that 1 unit = full sprite width
        float w = sr.sprite != null ? sr.sprite.bounds.size.x : 1f;
        transform.localScale = Vector3.one * (s / Mathf.Max(0.0001f, w));
        var c = color;
        c.a *= k < fadeStart ? 1f : 1f - (k - fadeStart) / (1f - fadeStart);
        sr.color = c;
    }
}
