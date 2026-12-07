using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Lightweight pooled sprite effects: hit sparks, death bursts, explosions, spawn warnings,
// floating damage numbers and pick-up pop-ups. No particle materials needed.
public class FXManager : MonoBehaviour
{
    public static FXManager Instance;

    const int FxSortingOrder = 3000;
    readonly Stack<SimpleParticle> pool = new Stack<SimpleParticle>();
    readonly Stack<TextMeshPro> textPool = new Stack<TextMeshPro>();
    GameAssets assets;

    void Awake()
    {
        Instance = this;
        assets = GameAssets.I;
    }

    // ------------------------------------------------------------------ particles
    SimpleParticle Get()
    {
        SimpleParticle p;
        if (pool.Count > 0)
        {
            p = pool.Pop();
            p.gameObject.SetActive(true);
        }
        else
        {
            var go = new GameObject("FX");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = FxSortingOrder;
            p = go.AddComponent<SimpleParticle>();
            p.sr = sr;
            p.owner = this;
        }
        return p;
    }

    internal void Release(SimpleParticle p)
    {
        p.gameObject.SetActive(false);
        pool.Push(p);
    }

    public static void Emit(Vector2 pos, Vector2 velocity, Color color, float size, float life,
        Sprite sprite = null, float endSize = 0f, float drag = 3f, float spin = 0f, int order = 0, float fadeStart = 0.5f)
    {
        if (Instance == null) return;
        var p = Instance.Get();
        p.sr.sprite = sprite != null ? sprite : Instance.assets.square;
        p.sr.sortingOrder = FxSortingOrder + order;
        p.Play(pos, velocity, color, size, endSize, life, drag, spin, fadeStart);
    }

    // Fewer particles on the Low / Medium graphics settings (visual only).
    static int Scaled(int count) => Mathf.Max(1, Mathf.RoundToInt(count * WebBridge.EffectsDensity));

    public static void Burst(Vector2 pos, Color color, int count, float speed, float size = 0.12f, float life = 0.45f, Sprite sprite = null)
    {
        count = Scaled(count);
        for (int i = 0; i < count; i++)
        {
            Vector2 v = Random.insideUnitCircle.normalized * speed * Random.Range(0.35f, 1f);
            Emit(pos, v, color, size * Random.Range(0.7f, 1.3f), life * Random.Range(0.7f, 1.2f), sprite, 0f, 4f, Random.Range(-360f, 360f));
        }
    }

    public static void HitSpark(Vector2 pos, Vector2 direction, Color color)
    {
        if (Instance == null) return;
        for (int i = 0, n = Scaled(6); i < n; i++)
        {
            Vector2 v = (Quaternion.Euler(0, 0, Random.Range(-55f, 55f)) * (-direction.normalized)) * Random.Range(2f, 6f);
            Emit(pos, v, color, 0.09f, 0.22f, Instance.assets.square, 0f, 6f);
        }
        Emit(pos, Vector2.zero, Color.white, 0.35f, 0.08f, Instance.assets.spark, 0.1f, 0f);
    }

    public static void Explosion(Vector2 pos, float scale = 1f, bool shake = true)
    {
        if (Instance == null) return;
        var a = Instance.assets;
        Emit(pos, Vector2.zero, new Color(1f, 0.95f, 0.7f), 0.6f * scale, 0.14f, a.circle, 1.8f * scale, 0f, 0f, 3);
        Emit(pos, Vector2.zero, new Color(1f, 0.55f, 0.2f, 0.9f), 0.4f * scale, 0.35f, a.ring, 2.6f * scale, 0f, 0f, 2);
        for (int i = 0, n = Scaled(14); i < n; i++)
        {
            Vector2 v = Random.insideUnitCircle.normalized * Random.Range(2f, 7f) * scale;
            var col = Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.95f, 0.25f, 0.1f), Random.value);
            Emit(pos, v, col, Random.Range(0.12f, 0.24f) * scale, Random.Range(0.3f, 0.6f), a.square, 0f, 3.5f, Random.Range(-500f, 500f), 1);
        }
        for (int i = 0, n = Scaled(6); i < n; i++)
        {
            Vector2 v = Random.insideUnitCircle * 1.2f * scale + Vector2.up * 0.5f;
            Emit(pos + Random.insideUnitCircle * 0.3f * scale, v, new Color(0.25f, 0.22f, 0.25f, 0.7f),
                0.35f * scale, Random.Range(0.6f, 0.9f), a.circle, 0.9f * scale, 1.5f, 0f, -1, 0.2f);
        }
        if (shake) CameraController.Shake(0.25f * scale, 0.3f);
    }

    public static void SpawnWarning(Vector2 pos, float duration, float radius = 0.6f)
    {
        if (Instance == null) return;
        Instance.StartCoroutine(Instance.WarningRoutine(pos, duration, radius));
    }

    IEnumerator WarningRoutine(Vector2 pos, float duration, float radius)
    {
        float t = 0f;
        while (t < duration)
        {
            t += 0.12f;
            Emit(pos, Vector2.zero, new Color(1f, 0.2f, 0.25f, 0.9f), radius * 2.2f, 0.18f, assets.ring, radius * 0.6f, 0f, 0f, -2000);
            yield return new WaitForSeconds(0.12f);
        }
        Burst(pos, new Color(0.85f, 0.85f, 0.9f), 8, 3f, 0.12f, 0.35f);
    }

    // ------------------------------------------------------------------ text
    public static void DamageNumber(Vector2 pos, int amount, Color color, float size = 3.2f)
    {
        Popup(pos + Random.insideUnitCircle * 0.2f, amount.ToString(), color, size, 0.6f);
    }

    public static void Popup(Vector2 pos, string text, Color color, float size = 3.6f, float life = 0.9f)
    {
        if (Instance == null) return;
        Instance.StartCoroutine(Instance.TextRoutine(pos, text, color, size, life));
    }

    IEnumerator TextRoutine(Vector2 pos, string text, Color color, float size, float life)
    {
        TextMeshPro tmp;
        if (textPool.Count > 0)
        {
            tmp = textPool.Pop();
            tmp.gameObject.SetActive(true);
        }
        else
        {
            var go = new GameObject("FXText");
            go.transform.SetParent(transform, false);
            tmp = go.AddComponent<TextMeshPro>();
            if (assets.font != null) tmp.font = assets.font;
            if (assets.fontOutlineMaterial != null) tmp.fontSharedMaterial = assets.fontOutlineMaterial;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.sortingOrder = FxSortingOrder + 100;
            tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);
        }
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        float t = 0f;
        Vector3 start = pos;
        while (t < life)
        {
            t += Time.deltaTime;
            float k = t / life;
            tmp.transform.position = start + Vector3.up * (0.9f * (1f - (1f - k) * (1f - k)));
            float pop = k < 0.15f ? Mathf.Lerp(1.6f, 1f, k / 0.15f) : 1f;
            tmp.transform.localScale = Vector3.one * pop;
            var c = color;
            c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            tmp.color = c;
            yield return null;
        }
        tmp.gameObject.SetActive(false);
        textPool.Push(tmp);
    }
}
