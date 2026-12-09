using UnityEngine;

// What each upgrade does when it is picked, whether it can be offered, and the
// "current -> new" line on its card. Ongoing effects (attack, speed, fire rate, crits...) are not
// applied here: PlayerStats derives them from the stack counts. Only one-off effects happen in Apply.
public static class UpgradeEffects
{
    // Arrow used in "current -> new" texts. ASCII on purpose: the static game font has no arrow glyph.
    public static string Arrow = "->";

    public struct Preview
    {
        public string label;
        public string current;
        public string next;
    }

    // Can this upgrade appear on a card right now?
    public static bool IsEligible(UpgradeData u, PlayerHealth player)
    {
        if (u == null) return false;
        int stacks = UpgradeRunState.Stacks(u.type);
        if (!u.Unlimited && stacks >= u.maxStacks) return false;
        switch (u.type)
        {
            case UpgradeType.Recovery:
                // only when HP is missing
                return player != null && !player.IsDead && player.CurrentHealth < player.MaxHealth;
            case UpgradeType.SecondChance:
                // once per run, even after it has been used up
                return stacks == 0 && !UpgradeRunState.SecondChanceUsed;
        }
        return true;
    }

    // Record the pick and run its one-off effect. Called exactly once per selection.
    public static void Apply(UpgradeData u, PlayerHealth player)
    {
        if (u == null) return;
        int amount = Mathf.RoundToInt(u.value);
        UpgradeRunState.Add(u.type);
        switch (u.type)
        {
            case UpgradeType.Vitality:
                // the maximum went up with the stack; raise current HP by the same amount (capped by Heal)
                if (player != null) player.Heal(amount);
                break;
            case UpgradeType.Recovery:
                if (player != null) player.Heal(amount);
                break;
        }
        if (player != null) player.RefreshUI();
    }

    public static Preview GetPreview(UpgradeData u, PlayerStats stats, PlayerHealth player)
    {
        int s = UpgradeRunState.Stacks(u.type);
        var p = new Preview();
        switch (u.type)
        {
            case UpgradeType.Vitality:
                p.label = "Max HP";
                p.current = stats.MaxHealthAt(s).ToString();
                p.next = stats.MaxHealthAt(s + 1).ToString();
                break;
            case UpgradeType.Strength:
                p.label = "Attack";
                p.current = stats.AttackAt(s).ToString();
                p.next = stats.AttackAt(s + 1).ToString();
                break;
            case UpgradeType.Fortitude:
                p.label = "Defense";
                p.current = stats.DefenseAt(s).ToString();
                p.next = stats.DefenseAt(s + 1).ToString();
                break;
            case UpgradeType.Recovery:
            {
                int hp = player != null ? player.CurrentHealth : 0;
                int max = stats.MaxHealth;
                p.label = "HP";
                p.current = hp + "/" + max;
                p.next = Mathf.Min(max, hp + Mathf.RoundToInt(u.value)) + "/" + max;
                break;
            }
            case UpgradeType.Agility:
                p.label = "Move speed";
                p.current = stats.MoveSpeedAt(s).ToString("0.0");
                p.next = stats.MoveSpeedAt(s + 1).ToString("0.0");
                break;
            case UpgradeType.RapidFire:
                p.label = "Shots/sec";
                p.current = (1f / stats.FireIntervalAt(s)).ToString("0.0");
                p.next = (1f / stats.FireIntervalAt(s + 1)).ToString("0.0");
                break;
            case UpgradeType.Precision:
                p.label = "Crit chance";
                p.current = Mathf.RoundToInt(stats.CritChanceAt(s) * 100f) + "%";
                p.next = Mathf.RoundToInt(stats.CritChanceAt(s + 1) * 100f) + "%";
                break;
            case UpgradeType.Multishot:
                p.label = "Projectiles";
                p.current = (1 + stats.ExtraProjectilesAt(s)).ToString();
                p.next = (1 + stats.ExtraProjectilesAt(s + 1)).ToString();
                break;
            case UpgradeType.PiercingShot:
                p.label = "Pierce";
                p.current = stats.PierceAt(s).ToString();
                p.next = stats.PierceAt(s + 1).ToString();
                break;
            case UpgradeType.Regeneration:
                p.label = "Regen";
                p.current = s > 0 ? Regen(u) : "none";
                p.next = Regen(u);
                break;
            case UpgradeType.Berserker:
                p.label = "Low-HP damage";
                p.current = "+" + (s > 0 ? Mathf.RoundToInt(u.value) : 0) + "%";
                p.next = "+" + Mathf.RoundToInt(u.value) + "%";
                break;
            case UpgradeType.SecondChance:
                p.label = "Extra life";
                p.current = "0";
                p.next = "1";
                break;
        }
        return p;
    }

    static string Regen(UpgradeData u)
    {
        var db = UpgradeDatabase.I;
        float interval = db != null ? db.regenInterval : 30f;
        return Mathf.RoundToInt(u.value) + " HP/" + Mathf.RoundToInt(interval) + "s";
    }

    // Short "what it does for you now" line for the pause-menu upgrades list.
    public static string CurrentEffect(UpgradeData u, PlayerStats stats)
    {
        int s = UpgradeRunState.Stacks(u.type);
        switch (u.type)
        {
            case UpgradeType.Vitality: return "Max HP " + stats.BaseMaxHealth + " " + Arrow + " " + stats.MaxHealth;
            case UpgradeType.Strength: return "Attack " + stats.BaseAttack + " " + Arrow + " " + stats.Attack;
            case UpgradeType.Fortitude: return "Defense " + stats.Defense + " (each hit -" + stats.Defense + ", min " + stats.minimumDamageTaken + ")";
            case UpgradeType.Recovery: return "Restored " + Mathf.RoundToInt(u.value) + " HP x" + s;
            case UpgradeType.Agility: return "Move speed " + stats.BaseMoveSpeed.ToString("0.0") + " " + Arrow + " " + stats.MoveSpeed.ToString("0.0");
            case UpgradeType.RapidFire: return "Shots/sec " + (1f / stats.BaseFireInterval).ToString("0.0") + " " + Arrow + " " + (1f / stats.FireInterval).ToString("0.0");
            case UpgradeType.Precision: return Mathf.RoundToInt(stats.CritChance * 100f) + "% crit chance, x" + stats.CritMultiplier.ToString("0.##") + " damage";
            case UpgradeType.Multishot: return (1 + stats.ExtraProjectiles) + " projectiles per shot";
            case UpgradeType.PiercingShot: return "Shots pass through " + stats.Pierce + " extra " + (stats.Pierce == 1 ? "enemy" : "enemies");
            case UpgradeType.Regeneration: return Regen(u) + " during play";
            case UpgradeType.Berserker:
                return "+" + Mathf.RoundToInt(u.value) + "% damage below " + Mathf.RoundToInt((UpgradeDatabase.I != null ? UpgradeDatabase.I.berserkThreshold : 0.3f) * 100f) + "% HP" + (stats.BerserkActive ? "  <color=#FF5A4A>ACTIVE</color>" : "");
            case UpgradeType.SecondChance: return UpgradeRunState.SecondChanceUsed ? "<color=#9AA0AA>Used</color>" : "Ready: survive one fatal hit with 1 HP";
        }
        return u.Description;
    }
}
