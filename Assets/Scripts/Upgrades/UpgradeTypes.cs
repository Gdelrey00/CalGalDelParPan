// Every upgrade the level-based upgrade system knows about. The numeric values, rarity and stack
// limit of each one live in its UpgradeData asset (Assets/Data/Upgrades), not in code.
// Append new entries at the end: the saved checkpoint stores stacks by this order.
public enum UpgradeType
{
    Vitality,
    Strength,
    Fortitude,
    Recovery,
    Agility,
    RapidFire,
    Precision,
    Multishot,
    PiercingShot,
    Regeneration,
    Berserker,
    SecondChance,
}

public enum UpgradeRarity { Common, Rare, Epic, Legendary }
