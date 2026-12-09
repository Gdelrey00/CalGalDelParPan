using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pause menu > UPGRADES: the player's current attributes and every upgrade taken this run,
// with its stack count and what it is doing now.
public class UpgradesPanelUI : MonoBehaviour
{
    public GameObject root;
    public RectTransform box;
    public TMP_Text statsText;
    public GameObject[] rows;      // prebuilt rows, filled in order
    public Image[] rowIcons;
    public TMP_Text[] rowNames;
    public TMP_Text[] rowEffects;
    public TMP_Text emptyText;

    public bool IsOpen => root != null && root.activeSelf;

    public void Open()
    {
        root.SetActive(true);
        Refresh();
    }

    public void Close()
    {
        if (root != null) root.SetActive(false);
    }

    void Update()
    {
        if (!IsOpen) return;
        if (Input.GetKeyDown(KeyCode.Backspace)) Close();
        if (box != null)
        {
            // keep the panel on screen on narrow displays
            var canvas = box.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                var r = ((RectTransform)canvas.transform).rect;
                float s = Mathf.Min(1f, (r.width - 60f) / box.rect.width, (r.height - 40f) / box.rect.height);
                box.localScale = Vector3.one * s;
            }
        }
    }

    public void Refresh()
    {
        var stats = PlayerStats.Instance;
        var db = UpgradeDatabase.I;
        if (stats == null || db == null) return;
        var health = stats.GetComponent<PlayerHealth>();

        statsText.text =
            Line("HP", (health != null ? health.CurrentHealth : 0) + " / " + stats.MaxHealth) +
            Line("ATTACK", stats.Attack + (stats.BerserkActive ? "  <color=#FF5A4A>+" + Mathf.RoundToInt(stats.BerserkBonus * 100f) + "%</color>" : "")) +
            Line("DEFENSE", stats.Defense.ToString()) +
            Line("MOVE SPEED", stats.MoveSpeed.ToString("0.0")) +
            Line("SHOTS / SEC", (1f / stats.FireInterval).ToString("0.0")) +
            Line("CRIT CHANCE", Mathf.RoundToInt(stats.CritChance * 100f) + "%  (x" + stats.CritMultiplier.ToString("0.##") + ")") +
            Line("PROJECTILES", (1 + stats.ExtraProjectiles).ToString()) +
            Line("PIERCE", stats.Pierce.ToString()) +
            Line("UPGRADES TAKEN", UpgradeRunState.TotalPicks.ToString());

        int row = 0;
        foreach (var u in db.upgrades)
        {
            if (u == null || !UpgradeRunState.Has(u.type) || row >= rows.Length) continue;
            rows[row].SetActive(true);
            rowIcons[row].sprite = u.icon;
            int n = UpgradeRunState.Stacks(u.type);
            string rarity = ColorUtility.ToHtmlStringRGB(db.RarityColor(u.rarity));
            rowNames[row].text = u.displayName.ToUpperInvariant() + "  <size=70%><color=#" + rarity + ">" + UpgradeDatabase.RarityName(u.rarity) + "</color>  " + (u.Unlimited ? "x" + n : n + " / " + u.maxStacks) + "</size>";
            rowEffects[row].text = UpgradeEffects.CurrentEffect(u, stats);
            row++;
        }
        for (int i = row; i < rows.Length; i++) rows[i].SetActive(false);
        if (emptyText != null) emptyText.gameObject.SetActive(row == 0);
    }

    static string Line(string label, string value) => "<color=#B8BCC8>" + label + "</color><pos=62%><color=#FFD84A>" + value + "</color>\n";
}
