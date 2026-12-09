using UnityEngine;

// Player preferences that survive between sessions (volume, screen shake, high score, checkpoint).
public static class GameSettings
{
    const string MusicKey = "cg_music_volume";
    const string SfxKey = "cg_sfx_volume";
    const string ShakeKey = "cg_screen_shake";
    const string HighScoreKey = "cg_high_score";
    const string CheckpointKey = "cg_checkpoint_level";

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.55f);
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, 0.8f);
        set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static bool ScreenShake
    {
        get => PlayerPrefs.GetInt(ShakeKey, 1) == 1;
        set { PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static int HighScore
    {
        get => PlayerPrefs.GetInt(HighScoreKey, 0);
        set { PlayerPrefs.SetInt(HighScoreKey, value); PlayerPrefs.Save(); }
    }

    // Index (0-based) of the first level of the furthest map the player has reached.
    public static int Checkpoint
    {
        get => PlayerPrefs.GetInt(CheckpointKey, 0);
        set { PlayerPrefs.SetInt(CheckpointKey, value); PlayerPrefs.Save(); }
    }

    // Auto (switch to whatever the player touches or presses), Touch, or Keyboard & Mouse.
    public static ControlMode Controls
    {
        get => (ControlMode)Mathf.Clamp(PlayerPrefs.GetInt("cg_control_mode", 0), 0, 2);
        set { PlayerPrefs.SetInt("cg_control_mode", (int)value); PlayerPrefs.Save(); }
    }

    // 0 Low, 1 Medium, 2 High. Defaults to Medium on phones/tablets and High elsewhere.
    // Only affects visual effects and frame-rate cap, never gameplay or difficulty.
    public static int GraphicsQuality
    {
        get
        {
            int q = PlayerPrefs.GetInt("cg_graphics_quality", -1);
            return q < 0 ? (Application.isMobilePlatform ? 1 : 2) : Mathf.Clamp(q, 0, 2);
        }
        set { PlayerPrefs.SetInt("cg_graphics_quality", Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
    }

    public static readonly string[] GraphicsNames = { "LOW", "MEDIUM", "HIGH" };
}

public enum ControlMode { Auto, Touch, KeyboardMouse }

// Values carried across a scene reload (Retry / Continue / Restart).
public static class GameSession
{
    public static int StartLevelIndex = 0;
    public static int CarryScore = 0;
    public static bool SkipStory = false;
    // Support reinforcements used this run (limited by CompanionData.maxSummonsPerRun).
    public static int ReinforcementsUsed = 0;
    public static int ReinforcementsAtLevelStart = 0;

    public static void NewRun(int startLevel = 0)
    {
        StartLevelIndex = startLevel;
        CarryScore = 0;
        SkipStory = false;
        ReinforcementsUsed = 0;
        ReinforcementsAtLevelStart = 0;
        UpgradeRunState.Reset(); // a new game starts with no upgrades
    }
}

// Physics layer names used across the project (created by the builder).
public static class Layers
{
    public const string Player = "Player";
    public const string Enemy = "Enemy";
    public const string Wall = "Wall";
    public const string Pickup = "Pickup";
    public const string Boss = "Boss";
    public const string Companion = "Companion";

    public static int WallMask => LayerMask.GetMask(Wall);
    public static int PlayerBulletMask => LayerMask.GetMask(Wall, Enemy, Boss);
    public static int EnemyBulletMask => LayerMask.GetMask(Wall, Player, Companion);
}
