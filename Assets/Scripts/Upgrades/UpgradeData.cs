using UnityEngine;

// Tunable definition of one upgrade (name, card text, rarity, value per stack, stack limit, icon).
// Create more via Assets > Create > CalGalDelParPan > Upgrade Data and add them to the UpgradeDatabase.
[CreateAssetMenu(menuName = "CalGalDelParPan/Upgrade Data", fileName = "Upgrade")]
public class UpgradeData : ScriptableObject
{
    public UpgradeType type;
    public string displayName = "Upgrade";
    [Tooltip("Card text. {0} is replaced by the value below.")]
    [TextArea] public string description = "";
    public UpgradeRarity rarity = UpgradeRarity.Common;
    [Tooltip("Amount added per stack (HP, attack, defense, percent, projectiles... depending on the type).")]
    public float value = 1f;
    [Tooltip("Maximum times this upgrade can be taken in one run. 0 = no limit (Recovery).")]
    public int maxStacks = 1;
    public Sprite icon;

    public bool Unlimited => maxStacks <= 0;
    public string Description => description.Replace("{0}", FormatValue(value));

    static string FormatValue(float v) => Mathf.Approximately(v, Mathf.Round(v)) ? Mathf.RoundToInt(v).ToString() : v.ToString("0.##");
}
