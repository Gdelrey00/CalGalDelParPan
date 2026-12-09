using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD panel under the level panel: the player's current attack, defense and critical chance, and
// an icon for each upgrade owned (with its stack count). Berserker glows red while active,
// Second Chance greys out once used, Regeneration shows its timer.
// Refreshes when the owned upgrades change and whenever a shown value changes.
public class UpgradeHUD : MonoBehaviour
{
    public TMP_Text statsText;
    public Image[] icons;          // one slot per UpgradeType, in enum order
    public TMP_Text[] stackTexts;
    public Image[] timerFills;     // optional per-slot fill (used for Regeneration)
    public TMP_Text emptyText;

    PlayerStats stats;
    string shownStats;
    bool dirty = true;

    void OnEnable() => UpgradeRunState.Changed += MarkDirty;
    void OnDisable() => UpgradeRunState.Changed -= MarkDirty;
    void MarkDirty() => dirty = true;

    void Update()
    {
        if (stats == null) stats = PlayerStats.Instance;
        if (stats == null) return;

        string s = "ATK <color=#FFD84A>" + stats.Attack + "</color>   DEF <color=#FFD84A>" + stats.Defense + "</color>   CRIT <color=#FFD84A>" + Mathf.RoundToInt(stats.CritChance * 100f) + "%</color>";
        if (s != shownStats)
        {
            shownStats = s;
            statsText.text = s;
        }

        var db = UpgradeDatabase.I;
        if (dirty && db != null)
        {
            dirty = false;
            int shown = 0;
            for (int i = 0; i < icons.Length; i++)
            {
                var type = (UpgradeType)i;
                var data = db.Get(type);
                bool on = data != null && type != UpgradeType.Recovery && UpgradeRunState.Has(type); // Recovery is instant, not an active effect
                icons[i].gameObject.SetActive(on);
                if (!on) continue;
                shown++;
                icons[i].sprite = data.icon;
                int n = UpgradeRunState.Stacks(type);
                stackTexts[i].text = n > 1 ? "x" + n : "";
            }
            if (emptyText != null) emptyText.gameObject.SetActive(shown == 0);
        }

        // live states
        int berserk = (int)UpgradeType.Berserker;
        if (berserk < icons.Length && icons[berserk].gameObject.activeSelf)
        {
            bool active = stats.BerserkActive;
            float k = active ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f) : 0f;
            icons[berserk].color = active ? Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f), k) : new Color(1f, 1f, 1f, 0.75f);
        }
        int second = (int)UpgradeType.SecondChance;
        if (second < icons.Length && icons[second].gameObject.activeSelf)
            icons[second].color = UpgradeRunState.SecondChanceUsed ? new Color(0.45f, 0.45f, 0.5f, 0.6f) : Color.white;
        int regen = (int)UpgradeType.Regeneration;
        if (timerFills != null && regen < timerFills.Length && timerFills[regen] != null && UpgradeManager.Instance != null)
            timerFills[regen].fillAmount = UpgradeManager.Instance.RegenProgress;
    }
}
