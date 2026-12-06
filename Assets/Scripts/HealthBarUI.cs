using UnityEngine;
using UnityEngine.UI;


public class HealthBarUI : MonoBehaviour
{
    [Header("References")]
    public Slider healthSlider;          
    public Text healthText;              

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
    }
}