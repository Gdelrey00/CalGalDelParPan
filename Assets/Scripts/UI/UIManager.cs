using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Drives every in-game HUD element and the end-of-run panels.
// All references are wired by the scene builder and can be re-assigned in the Inspector.
public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("HUD")]
    public CanvasGroup hudGroup;
    public HealthBarUI healthBar;
    public TMP_Text scoreText;
    public TMP_Text highScoreText;
    public TMP_Text levelText;
    public TMP_Text mapText;
    public TMP_Text objectiveText;
    public TMP_Text ammoText;
    public Image reloadFill;
    public GameObject reloadGroup;
    public Image rapidIcon, spreadIcon, shieldIcon;
    public Image rapidFill, spreadFill, shieldFill;

    [Header("Boss")]
    public GameObject bossGroup;
    public TMP_Text bossNameText;
    public Image bossFill;
    public Image bossTrail;

    [Header("Banner")]
    public CanvasGroup bannerGroup;
    public TMP_Text bannerTitle;
    public TMP_Text bannerSubtitle;

    [Header("Feedback")]
    public Image damageFlash;
    public RectTransform crosshair;

    [Header("Panels")]
    public GameObject pausePanel;
    public GameObject settingsPanel;
    public UpgradesPanelUI upgradesPanel;
    public GameObject gameOverPanel;
    public TMP_Text gameOverScore;
    public TMP_Text gameOverDetail;
    public GameObject victoryPanel;
    public TMP_Text victoryScore;
    public TMP_Text victoryDetail;

    PlayerShooting shooting;
    PlayerHealth playerHealth;
    int shownScore, targetScore;
    float bossTarget = 1f;
    Coroutine bannerRoutine;
    Canvas canvas;

    void Awake()
    {
        Instance = this;
        canvas = GetComponentInParent<Canvas>();
        if (bossGroup != null) bossGroup.SetActive(false);
        if (bannerGroup != null) bannerGroup.alpha = 0f;
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (damageFlash != null) damageFlash.color = new Color(0.9f, 0.08f, 0.1f, 0f);
    }

    void Start()
    {
        PlatformUI.HideQuitButtonsOnWeb(transform.root);
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            shooting = p.GetComponent<PlayerShooting>();
            playerHealth = p.GetComponent<PlayerHealth>();
        }
        if (highScoreText != null) highScoreText.text = "BEST " + GameSettings.HighScore.ToString("N0");
    }

    void Update()
    {
        // score counts up
        if (shownScore != targetScore)
        {
            int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(targetScore - shownScore) * 10f * Time.unscaledDeltaTime));
            shownScore = shownScore < targetScore ? Mathf.Min(targetScore, shownScore + step) : targetScore;
            scoreText.text = shownScore.ToString("N0");
        }

        // power-up timers
        if (shooting != null)
        {
            SetPower(rapidIcon, rapidFill, shooting.RapidFireRemaining);
            SetPower(spreadIcon, spreadFill, shooting.SpreadShotRemaining);
        }
        if (playerHealth != null) SetPower(shieldIcon, shieldFill, playerHealth.ShieldRemaining);

        // boss bar trail
        if (bossGroup != null && bossGroup.activeSelf && bossTrail != null)
            bossTrail.fillAmount = Mathf.MoveTowards(bossTrail.fillAmount, bossTarget, Time.unscaledDeltaTime * 0.35f);

        if (damageFlash != null && damageFlash.color.a > 0f)
        {
            var c = damageFlash.color;
            c.a = Mathf.MoveTowards(c.a, 0f, Time.unscaledDeltaTime * 2.5f);
            damageFlash.color = c;
        }

        RefreshCrosshair();
        if (crosshair != null && crosshair.gameObject.activeSelf)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, Input.mousePosition, null, out Vector2 local);
            crosshair.anchoredPosition = local;
        }
    }

    static void SetPower(Image icon, Image fill, float remaining)
    {
        if (icon == null) return;
        bool on = remaining > 0f;
        if (icon.gameObject.activeSelf != on) icon.gameObject.SetActive(on);
        if (on && fill != null) fill.fillAmount = remaining;
    }

    // ------------------------------------------------------------------ HUD setters
    public void SetScore(int score, bool animate)
    {
        targetScore = score;
        if (!animate)
        {
            shownScore = score;
            scoreText.text = score.ToString("N0");
        }
        else
        {
            StartCoroutine(Punch(scoreText.transform, 1.25f));
        }
    }

    public void SetHealth(int current, int max)
    {
        if (healthBar != null) healthBar.UpdateHealth(current, max);
    }

    public void SetAmmo(int ammo, int magazine, bool reloading, float progress)
    {
        if (ammoText != null)
        {
            ammoText.text = reloading ? "<size=70%>RELOADING</size>" : ammo + "<size=60%> / " + magazine + "</size>";
            ammoText.color = !reloading && ammo <= magazine / 4 ? new Color(1f, 0.45f, 0.4f) : Color.white;
        }
        if (reloadGroup != null) reloadGroup.SetActive(reloading);
        if (reloadFill != null) reloadFill.fillAmount = progress;
    }

    public void SetLevel(int level, string mapName)
    {
        if (levelText != null) levelText.text = "LEVEL " + level + "<size=60%> / 10</size>";
        if (mapText != null) mapText.text = mapName.ToUpperInvariant();
    }

    public void SetObjective(string text)
    {
        if (objectiveText != null) objectiveText.text = text;
    }

    public void ShowBoss(string bossName)
    {
        if (bossGroup == null) return;
        bossGroup.SetActive(true);
        bossNameText.text = bossName;
        bossTarget = 1f;
        bossFill.fillAmount = 1f;
        if (bossTrail != null) bossTrail.fillAmount = 1f;
        StartCoroutine(Punch(bossGroup.transform, 1.15f));
    }

    public void SetBossHealth(float fraction)
    {
        bossTarget = fraction;
        if (bossFill != null) bossFill.fillAmount = fraction;
    }

    public void HideBoss()
    {
        if (bossGroup != null) bossGroup.SetActive(false);
    }

    public void FlashDamage()
    {
        if (damageFlash != null) damageFlash.color = new Color(0.9f, 0.08f, 0.1f, 0.85f);
    }

    bool crosshairWanted;

    // The mouse crosshair is only shown in keyboard & mouse mode (touch play aims with the right stick).
    public void SetCrosshairVisible(bool on)
    {
        crosshairWanted = on;
        RefreshCrosshair();
    }

    void RefreshCrosshair()
    {
        bool show = crosshairWanted && !GameInput.TouchMode;
        if (crosshair != null && crosshair.gameObject.activeSelf != show) crosshair.gameObject.SetActive(show);
    }

    public void ShowBanner(string title, string subtitle, float duration)
    {
        if (bannerRoutine != null) StopCoroutine(bannerRoutine);
        bannerRoutine = StartCoroutine(Banner(title, subtitle, duration));
    }

    IEnumerator Banner(string title, string subtitle, float duration)
    {
        bannerTitle.text = title;
        bannerSubtitle.text = subtitle;
        var rt = (RectTransform)bannerGroup.transform;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float inK = Mathf.Clamp01(t / 0.25f);
            float outK = Mathf.Clamp01((duration - t) / 0.3f);
            bannerGroup.alpha = Mathf.Min(inK, outK);
            rt.localScale = new Vector3(1f, Mathf.SmoothStep(0.2f, 1f, inK), 1f);
            bannerTitle.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, Mathf.SmoothStep(0, 1, inK));
            yield return null;
        }
        bannerGroup.alpha = 0f;
    }

    static IEnumerator Punch(Transform t, float amount)
    {
        float k = 0f;
        while (k < 1f)
        {
            k += Time.unscaledDeltaTime * 6f;
            t.localScale = Vector3.one * Mathf.Lerp(amount, 1f, Mathf.SmoothStep(0, 1, k));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    // ------------------------------------------------------------------ panels
    public void OpenSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
    }

    public void OpenUpgrades()
    {
        if (upgradesPanel != null) upgradesPanel.Open();
    }

    public void CloseUpgrades()
    {
        if (upgradesPanel != null) upgradesPanel.Close();
    }

    public void ShowGameOver(int score, int best, int level, bool record)
    {
        if (hudGroup != null) hudGroup.alpha = 0.35f;
        HideBoss();
        gameOverScore.text = "FINAL SCORE  <color=#FFD84A>" + score.ToString("N0") + "</color>";
        gameOverDetail.text = (record ? "<color=#FFD84A>NEW HIGH SCORE!</color>\n" : "BEST  " + best.ToString("N0") + "\n") + "Fell on Level " + level + " of 10";
        gameOverPanel.SetActive(true);
        StartCoroutine(Punch(gameOverPanel.transform.GetChild(gameOverPanel.transform.childCount - 1), 1.2f));
    }

    public void ShowVictory(int score, int best, bool record)
    {
        if (hudGroup != null) hudGroup.alpha = 0.35f;
        HideBoss();
        victoryScore.text = "FINAL SCORE  <color=#FFD84A>" + score.ToString("N0") + "</color>";
        victoryDetail.text = record ? "<color=#FFD84A>NEW HIGH SCORE!</color>" : "BEST  " + best.ToString("N0");
        victoryPanel.SetActive(true);
        StartCoroutine(Punch(victoryPanel.transform.GetChild(victoryPanel.transform.childCount - 1), 1.2f));
    }
}
