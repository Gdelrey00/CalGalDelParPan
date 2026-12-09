using UnityEngine;

// Decides when the support companion is sent in, finds a safe place for it to arrive,
// and removes it when the level ends. Hooked into LevelManager's level loop.
//
// Summon conditions (all configurable on the CompanionData asset):
//   - the player's health drops to the low-health threshold (30%)
//   - the player is surrounded by several enemies
//   - a level flagged "Difficult Level" ramps up (part of its kill quota reached)
//   - a boss fight starts on a level flagged "Difficult Level"
// Only one companion at a time, at most N per level and N per run.
public class CompanionManager : MonoBehaviour
{
    public static CompanionManager Instance;

    public CompanionData data;
    public GameObject companionPrefab;
    public PlayerHealth player;
    public CompanionHUD hud;

    CompanionController active;
    LevelData level;
    bool levelRunning;
    int summonsThisLevel;
    float surroundedTimer;
    float bossTimer;

    public CompanionController Active => active;
    public CompanionData Data => data;
    public int SummonsLeft => data != null ? Mathf.Max(0, data.maxSummonsPerRun - GameSession.ReinforcementsUsed) : 0;

    void Awake() => Instance = this;

    // ------------------------------------------------------------------ level hooks
    public void OnLevelStarted(LevelData startedLevel)
    {
        level = startedLevel;
        levelRunning = true;
        summonsThisLevel = 0;
        surroundedTimer = 0f;
        bossTimer = 0f;
        GameSession.ReinforcementsAtLevelStart = GameSession.ReinforcementsUsed;
    }

    public void OnLevelCleared()
    {
        levelRunning = false;
        if (active != null)
        {
            if (!active.IsDowned && hud != null) hud.ShowToast("LEVEL SECURED", "Support is pulling out", new Color(0.55f, 1f, 0.65f));
            active.Leave();
        }
        active = null;
    }

    // ------------------------------------------------------------------ trigger evaluation
    void Update()
    {
        if (!levelRunning || data == null || player == null || level == null) return;
        var gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;
        if (active != null || player.IsDead) return;
        if (summonsThisLevel >= data.maxSummonsPerLevel || SummonsLeft <= 0) return;
        if (level.levelNumber < data.earliestLevel) return;

        string reason = EvaluateTriggers();
        if (reason != null) Summon(reason);
    }

    string EvaluateTriggers()
    {
        // 1. low health
        if (data.summonOnLowHealth && player.CurrentHealth > 0 &&
            player.CurrentHealth <= player.MaxHealth * data.lowHealthFraction)
            return "Your health is critical";

        // 2. surrounded
        if (data.summonWhenSurrounded)
        {
            int near = 0;
            Vector2 p = player.transform.position;
            float r2 = data.surroundedRadius * data.surroundedRadius;
            foreach (var e in Enemy.Active)
                if (e != null && !e.IsDead && ((Vector2)e.transform.position - p).sqrMagnitude <= r2) near++;
            surroundedTimer = near >= data.surroundedEnemyCount ? surroundedTimer + Time.deltaTime : 0f;
            if (surroundedTimer >= data.surroundedTime) return "You're surrounded";
        }

        if (!level.difficultLevel) return null;

        // 3. difficult boss battle
        if (level.IsBossLevel)
        {
            if (data.summonOnDifficultBoss)
            {
                bossTimer += Time.deltaTime;
                if (bossTimer >= data.bossSummonDelay) return "Boss engagement";
            }
            return null;
        }

        // 4. difficult wave: the level has ramped past part of its quota
        if (data.summonOnDifficultWave && LevelManager.Instance != null && level.killsRequired > 0 &&
            LevelManager.Instance.Kills >= Mathf.CeilToInt(level.killsRequired * data.difficultWaveProgress))
            return "Heavy resistance ahead";

        return null;
    }

    // ------------------------------------------------------------------ summoning
    public CompanionController Summon(string reason)
    {
        if (active != null || companionPrefab == null || player == null) return active;
        Vector2 p = player.transform.position;
        if (!TryFindSafeSpot(p, out Vector2 spot)) spot = p;

        var go = Instantiate(companionPrefab, spot, Quaternion.identity);
        active = go.GetComponent<CompanionController>();
        active.Setup(data, player);
        summonsThisLevel++;
        GameSession.ReinforcementsUsed++;

        // arrival: light beam, ring and sparks
        for (int i = 0; i < 22; i++)
            FXManager.Emit(spot + new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 2.6f)), Vector2.down * Random.Range(2f, 5f),
                new Color(0.6f, 1f, 0.7f), Random.Range(0.12f, 0.24f), Random.Range(0.3f, 0.55f), null, 0f, 1f);
        FXManager.Emit(spot, Vector2.zero, new Color(0.45f, 1f, 0.6f, 0.9f), 0.4f, 0.5f, GameAssets.I.ring, 2.6f, 0f);
        FXManager.Burst(spot, new Color(0.5f, 1f, 0.6f), 18, 4.5f, 0.14f, 0.5f);
        CameraController.Shake(0.15f, 0.2f);
        AudioManager.Play(Sfx.Reinforce, 0.9f, 0f);

        if (hud != null)
            hud.ShowToast("SUPPORT REINFORCEMENT ARRIVED!", reason + "  ·  " + SummonsLeft + " reinforcement" + (SummonsLeft == 1 ? "" : "s") + " left", new Color(0.45f, 1f, 0.55f));
        return active;
    }

    // A walkable point near `around`, clear of walls and enemies, with a clear line to it.
    public bool TryFindSafeSpot(Vector2 around, out Vector2 spot)
    {
        spot = around;
        float minD = data != null ? data.spawnMinDistance : 1.5f;
        float maxD = data != null ? data.spawnMaxDistance : 3f;
        int blockMask = LayerMask.GetMask(Layers.Wall, Layers.Enemy, Layers.Boss);
        Vector2 aim = player != null && player.GetComponent<PlayerShooting>() != null ? player.GetComponent<PlayerShooting>().AimDirection : Vector2.right;
        float bestScore = float.MinValue;
        bool found = false;

        for (int i = 0; i < 48; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            Vector2 p = around + dir * Random.Range(minD, maxD);
            if (Pathfinder.Instance != null && !Pathfinder.Instance.IsWalkable(p)) continue;
            if (Physics2D.OverlapCircle(p, 0.45f, blockMask) != null) continue;
            if (Physics2D.Linecast(around, p, Layers.WallMask).collider != null) continue;
            float nearest = float.MaxValue;
            foreach (var e in Enemy.Active)
                if (e != null && !e.IsDead) nearest = Mathf.Min(nearest, Vector2.Distance(e.transform.position, p));
            if (nearest < 1.6f) continue;
            // prefer behind the player and away from enemies
            float score = -Vector2.Dot(dir, aim) + Mathf.Min(nearest, 6f) * 0.3f;
            if (score > bestScore) { bestScore = score; spot = p; found = true; }
        }
        return found;
    }

    // ------------------------------------------------------------------ notifications from the companion
    public void NotifyDowned(CompanionController c)
    {
        if (hud != null) hud.ShowToast("SUPPORT IS DOWN!", "Stand close and hold " + data.reviveKey + " to revive", new Color(1f, 0.45f, 0.4f));
    }

    public void NotifyRevived(CompanionController c)
    {
        if (hud != null) hud.ShowToast("SUPPORT REVIVED", "Back in the fight", new Color(0.45f, 1f, 0.55f));
    }
}
