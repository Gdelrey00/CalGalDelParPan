using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The player's health bar (bottom-left). Uses the HealthSlider for the live value and a
// trailing bar that drains a moment later so each hit reads clearly.
public class HealthBarUI : MonoBehaviour
{
    [Header("References")]
    public Slider healthSlider;
    public TMP_Text healthText;
    public Image trailFill;
    public Image fillImage;
    public Color healthyColor = new Color(0.92f, 0.25f, 0.28f);
    public Color lowColor = new Color(1f, 0.55f, 0.15f);

    float trailTarget = 1f;

    public void UpdateHealth(int current, int max)
    {
        if (healthSlider != null)
        {
            healthSlider.maxValue = max;
            healthSlider.value = current;
        }

        if (healthText != null)
        {
            healthText.text = current + " / " + max;
        }

        trailTarget = max > 0 ? (float)current / max : 0f;
        if (trailFill != null && trailTarget > trailFill.fillAmount) trailFill.fillAmount = trailTarget;
        if (fillImage != null) fillImage.color = trailTarget <= 0.3f ? lowColor : healthyColor;
    }

    void Update()
    {
        if (trailFill != null && trailFill.fillAmount > trailTarget)
            trailFill.fillAmount = Mathf.MoveTowards(trailFill.fillAmount, trailTarget, Time.unscaledDeltaTime * 0.6f);

        // low-health pulse
        if (fillImage != null && trailTarget <= 0.3f && trailTarget > 0f)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
            fillImage.color = Color.Lerp(lowColor, healthyColor, k);
        }
    }
}
