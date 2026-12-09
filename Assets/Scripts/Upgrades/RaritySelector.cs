using System;
using System.Collections.Generic;
using UnityEngine;

// Rolls the upgrade cards shown after a level.
// For each card: pick a rarity by weight among the rarities that still have an eligible upgrade
// (so the odds are renormalised when a rarity runs out), then pick an upgrade of that rarity
// uniformly. Upgrades already on the screen, at their stack limit, or otherwise unavailable are
// never offered, so the cards are always different. Returns fewer cards when fewer are eligible.
public static class RaritySelector
{
    public static List<UpgradeData> Roll(UpgradeDatabase db, int count, Func<UpgradeData, bool> eligible, Func<float> random01 = null)
    {
        random01 = random01 ?? (() => UnityEngine.Random.value);
        var result = new List<UpgradeData>();
        if (db == null || db.upgrades == null) return result;

        var pool = new List<UpgradeData>();
        foreach (var u in db.upgrades)
            if (u != null && eligible(u)) pool.Add(u);

        int rarityCount = Enum.GetValues(typeof(UpgradeRarity)).Length;
        var weights = new float[rarityCount];
        while (result.Count < count && pool.Count > 0)
        {
            // weights of the rarities that still have something to offer
            float total = 0f;
            for (int r = 0; r < rarityCount; r++)
            {
                bool any = pool.Exists(u => (int)u.rarity == r);
                float w = db.rarityWeights != null && r < db.rarityWeights.Length ? Mathf.Max(0f, db.rarityWeights[r]) : 0f;
                weights[r] = any ? w : 0f;
                total += weights[r];
            }

            UpgradeRarity rarity;
            if (total <= 0f)
            {
                rarity = pool[0].rarity; // every remaining rarity has weight 0: fall back to whatever is left
            }
            else
            {
                float pick = random01() * total;
                int r = 0;
                for (; r < rarityCount - 1; r++)
                {
                    if (pick < weights[r]) break;
                    pick -= weights[r];
                }
                while (weights[r] <= 0f) r--; // guard against float edge cases landing on an empty rarity
                rarity = (UpgradeRarity)r;
            }

            var ofRarity = pool.FindAll(u => u.rarity == rarity);
            int index = Mathf.Min(ofRarity.Count - 1, Mathf.FloorToInt(random01() * ofRarity.Count));
            var chosen = ofRarity[index];
            result.Add(chosen);
            pool.Remove(chosen);
        }
        return result;
    }

    // Probability of each rarity for the next card, after renormalisation (for documentation/tests).
    public static float[] EffectiveOdds(UpgradeDatabase db, Func<UpgradeData, bool> eligible)
    {
        int rarityCount = Enum.GetValues(typeof(UpgradeRarity)).Length;
        var odds = new float[rarityCount];
        float total = 0f;
        for (int r = 0; r < rarityCount; r++)
        {
            bool any = false;
            foreach (var u in db.upgrades)
                if (u != null && (int)u.rarity == r && eligible(u)) { any = true; break; }
            odds[r] = any && r < db.rarityWeights.Length ? db.rarityWeights[r] : 0f;
            total += odds[r];
        }
        for (int r = 0; r < rarityCount; r++) odds[r] = total > 0f ? odds[r] / total : 0f;
        return odds;
    }
}
