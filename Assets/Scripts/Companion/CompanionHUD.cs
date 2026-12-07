using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD for the support companion: portrait, health bar, heal-cooldown dial and status.
// The panel only shows while a companion is in the level; the toast announces arrivals,
// downs and revives.
public class CompanionHUD : MonoBehaviour
{
    [Header("Panel")]
    public GameObject panel;
    public Image portrait;
    public TMP_Text nameText;
    public Image healthFill;
    public TMP_Text healthText;
    public Image healIcon;
    public Image healCooldownFill;
    public TMP_Text healTimerText;
    public TMP_Text statusText;

    [Header("Toast")]
    public CanvasGroup toastGroup;
    public TMP_Text toastTitle;
    public TMP_Text toastSubtitle;
    public Image toastAccent;

    Coroutine toastRoutine;
    float shownHealth = 1f;
    bool wasActive;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);
        if (toastGroup != null) toastGroup.alpha = 0f;
    }

    void Update()
    {
        var manager = CompanionManager.Instance;
        var c = manager != null ? manager.Active : null;
        bool show = c != null && !c.IsLeaving;
        if (panel != null && panel.activeSelf != show) panel.SetActive(show);
        if (show && !wasActive)
        {
            shownHealth = 1f;
            if (portrait != null && manager.Data.portrait != null) portrait.sprite = manager.Data.portrait;
            if (nameText != null) nameText.text = manager.Data.displayName;
            StartCoroutine(Pop(panel.transform));
        }
        wasActive = show;
        if (!show) return;

        // health
        float frac = c.MaxHealth > 0 ? (float)c.Health / c.MaxHealth : 0f;
        shownHealth = Mathf.MoveTowards(shownHealth, frac, Time.unscaledDeltaTime * 2f);
        if (healthFill != null)
        {
            healthFill.fillAmount = shownHealth;
            healthFill.color = c.IsDowned ? new Color(0.45f, 0.45f, 0.5f) : Color.Lerp(new Color(1f, 0.45f, 0.3f), new Color(0.3f, 0.9f, 0.45f), frac * 1.4f);
        }
        if (healthText != null) healthText.text = c.Health + " / " + c.MaxHealth;

        // heal cooldown dial (fills back up as the cooldown runs out)
        float cd = c.HealCooldownRemaining;
        if (healCooldownFill != null) healCooldownFill.fillAmount = c.HealCooldownFraction;
        if (healIcon != null) healIcon.color = c.IsDowned ? new Color(0.5f, 0.5f, 0.5f) : (cd > 0f ? new Color(0.7f, 0.7f, 0.7f) : Color.white);
        if (healTimerText != null) healTimerText.text = c.IsDowned ? "" : (cd > 0f ? Mathf.CeilToInt(cd).ToString() : "");

        if (statusText != null)
        {
            if (c.IsDowned)
            {
                statusText.text = c.ReviveProgress > 0.01f ? "REVIVING " + Mathf.RoundToInt(c.ReviveProgress * 100f) + "%" : "DOWN  ·  HOLD " + manager.Data.reviveKey;
                statusText.color = new Color(1f, 0.45f, 0.4f);
            }
            else if (c.IsHealing)
            {
                statusText.text = "HEALING...";
                statusText.color = new Color(0.45f, 1f, 0.55f);
            }
            else
            {
                statusText.text = cd > 0f ? "HEAL READY IN " + Mathf.CeilToInt(cd) + "s" : "HEAL READY";
                statusText.color = cd > 0f ? new Color(1f, 1f, 1f, 0.7f) : new Color(0.45f, 1f, 0.55f);
            }
        }
    }

    public void ShowToast(string title, string subtitle, Color color)
    {
        if (toastGroup == null) return;
        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(Toast(title, subtitle, color));
    }

    IEnumerator Toast(string title, string subtitle, Color color)
    {
        toastTitle.text = title;
        toastTitle.color = color;
        toastSubtitle.text = subtitle;
        if (toastAccent != null) toastAccent.color = color;
        var rt = (RectTransform)toastGroup.transform;
        Vector2 home = rt.anchoredPosition;
        const float duration = 3f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float inK = Mathf.Clamp01(t / 0.25f);
            float outK = Mathf.Clamp01((duration - t) / 0.4f);
            toastGroup.alpha = Mathf.Min(inK, outK);
            rt.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, Mathf.SmoothStep(0f, 1f, inK));
            yield return null;
        }
        toastGroup.alpha = 0f;
        rt.anchoredPosition = home;
    }

    // Pops relative to the panel's current scale (the touch layout shrinks the panel).
    static IEnumerator Pop(Transform t)
    {
        Vector3 baseScale = t.localScale;
        float k = 0f;
        while (k < 1f)
        {
            k += Time.unscaledDeltaTime * 5f;
            t.localScale = baseScale * Mathf.Lerp(1.2f, 1f, Mathf.SmoothStep(0f, 1f, k));
            yield return null;
        }
        t.localScale = baseScale;
    }
}
