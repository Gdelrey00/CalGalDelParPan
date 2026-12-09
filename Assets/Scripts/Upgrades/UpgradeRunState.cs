using System;
using UnityEngine;

// The upgrades owned in the current run. Static, so it survives scene reloads (Retry Level,
// Continue) and the player object being recreated; the player's stats read from it.
//  - New game / Restart: Reset().
//  - Retry Level: RestoreLevelStart() puts back the upgrades owned when that level started.
//  - Continue (main menu): LoadCheckpoint() restores the upgrades owned when the checkpoint
//    map was reached. They are kept in PlayerPrefs next to the checkpoint itself, and cleared
//    with it on victory or a new game. Nothing carries over into a new run.
public static class UpgradeRunState
{
    const string CheckpointKey = "cg_checkpoint_upgrades";
    static readonly int Count = Enum.GetValues(typeof(UpgradeType)).Length;

    static int[] stacks = new int[Count];
    static bool secondChanceUsed;
    static int[] levelStartStacks = new int[Count];
    static bool levelStartSecondChanceUsed;

    // Raised whenever the owned upgrades change (pick, reset, restore, Second Chance used).
    public static event Action Changed;

    public static int Stacks(UpgradeType t) => stacks[(int)t];
    public static bool Has(UpgradeType t) => stacks[(int)t] > 0;
    public static bool SecondChanceReady => Has(UpgradeType.SecondChance) && !secondChanceUsed;
    public static bool SecondChanceUsed => secondChanceUsed;

    public static int TotalPicks
    {
        get
        {
            int n = 0;
            foreach (int s in stacks) n += s;
            return n;
        }
    }

    public static void Add(UpgradeType t)
    {
        stacks[(int)t]++;
        Changed?.Invoke();
    }

    public static void ConsumeSecondChance()
    {
        secondChanceUsed = true;
        Changed?.Invoke();
    }

    public static void Reset()
    {
        Array.Clear(stacks, 0, Count);
        secondChanceUsed = false;
        SnapshotLevelStart();
        Changed?.Invoke();
    }

    public static void SnapshotLevelStart()
    {
        Array.Copy(stacks, levelStartStacks, Count);
        levelStartSecondChanceUsed = secondChanceUsed;
    }

    public static void RestoreLevelStart()
    {
        Array.Copy(levelStartStacks, stacks, Count);
        secondChanceUsed = levelStartSecondChanceUsed;
        Changed?.Invoke();
    }

    // ---- checkpoint (Continue from the main menu)
    public static void SaveCheckpoint()
    {
        PlayerPrefs.SetString(CheckpointKey, Serialize());
        PlayerPrefs.Save();
    }

    public static void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey(CheckpointKey);
        PlayerPrefs.Save();
    }

    public static void LoadCheckpoint()
    {
        Array.Clear(stacks, 0, Count);
        secondChanceUsed = false;
        Deserialize(PlayerPrefs.GetString(CheckpointKey, ""));
        SnapshotLevelStart();
        Changed?.Invoke();
    }

    // "1|stack,stack,...|secondChanceUsed"
    static string Serialize()
    {
        return "1|" + string.Join(",", stacks) + "|" + (secondChanceUsed ? 1 : 0);
    }

    static void Deserialize(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        string[] parts = s.Split('|');
        if (parts.Length != 3 || parts[0] != "1") return;
        string[] values = parts[1].Split(',');
        for (int i = 0; i < values.Length && i < Count; i++)
            if (int.TryParse(values[i], out int v)) stacks[i] = Mathf.Max(0, v);
        secondChanceUsed = parts[2] == "1";
    }
}
