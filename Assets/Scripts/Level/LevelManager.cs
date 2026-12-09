using System.Collections;
using UnityEngine;

// Runs the ten levels in order across the three maps:
// Levels 1-5 School (5 = mini boss), 6-7 Hospital (7 = boss), 8-10 Police Station (10 = main boss).
// Shows each map's story scene when it is first reached, then a level banner, then the fight.
// After every cleared level except the last, the UpgradeManager offers an upgrade.
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;

    public LevelData[] levels;
    public MapRuntime[] maps;
    public PlayerController player;
    public EnemySpawner spawner;
    public Pathfinder pathfinder;
    public CameraController cameraController;
    public StoryDialogUI story;
    public float bannerTime = 1.8f;
    public float levelClearDelay = 2.4f;

    int kills;
    bool bossDefeated;
    MapRuntime activeMap;

    public int CurrentIndex { get; private set; }
    public int Kills => kills;
    public LevelData Current => levels[CurrentIndex];
    public MapRuntime ActiveMap => activeMap;

    void Awake()
    {
        Instance = this;
    }

    IEnumerator Start()
    {
        foreach (var m in maps) m.gameObject.SetActive(false);
        yield return null; // let everything initialise
        int start = Mathf.Clamp(GameSession.StartLevelIndex, 0, levels.Length - 1);
        yield return StartCoroutine(Run(start));
    }

    bool IsFirstLevelOfMap(int index) => index == 0 || levels[index - 1].mapIndex != levels[index].mapIndex;

    IEnumerator Run(int start)
    {
        var gm = GameManager.Instance;
        var ui = UIManager.Instance;
        for (int i = start; i < levels.Length; i++)
        {
            CurrentIndex = i;
            LevelData level = levels[i];
            kills = 0;
            bossDefeated = false;
            gm.ScoreAtLevelStart = gm.Score;
            UpgradeRunState.SnapshotLevelStart(); // Retry Level restores the upgrades owned here

            MapRuntime map = maps[level.mapIndex];
            bool newMap = map != activeMap;
            if (newMap)
            {
                ActivateMap(map);
                if (IsFirstLevelOfMap(i) && i > 0 && i >= GameSettings.Checkpoint)
                {
                    GameSettings.Checkpoint = i;
                    UpgradeRunState.SaveCheckpoint(); // Continue resumes with these upgrades
                }
            }
            ui.SetLevel(level.levelNumber, map.definition.displayName);
            ui.SetObjective(level.IsBossLevel ? "DEFEAT THE BOSS" : "DEFEAT 0 / " + level.killsRequired);

            if (newMap && IsFirstLevelOfMap(i) && !GameSession.SkipStory && story != null && map.definition.story != null && map.definition.story.Length > 0)
            {
                gm.SetState(GameState.Cutscene);
                bool done = false;
                story.Play(map.definition, () => done = true);
                while (!done) yield return null;
            }
            GameSession.SkipStory = false;

            // banner
            gm.SetState(GameState.Transition);
            AudioManager.PlayMusic(level.IsBossLevel ? AudioManager.Instance?.bossMusic : map.definition.music);
            string sub = level.IsBossLevel ? "BOSS FIGHT  ·  " + level.boss.bossName : (string.IsNullOrEmpty(level.subtitle) ? map.definition.displayName : level.subtitle);
            ui.ShowBanner("LEVEL " + level.levelNumber, sub, bannerTime);
            AudioManager.Play(Sfx.LevelStart, 0.8f, 0f);
            if (level.IsBossLevel) cameraController.SetFullView(true);
            yield return new WaitForSeconds(bannerTime);

            gm.SetState(GameState.Playing);
            if (CompanionManager.Instance != null) CompanionManager.Instance.OnLevelStarted(level);
            if (level.IsBossLevel)
            {
                SpawnBoss(level, map);
                spawner.Configure(level, true);
                while (!bossDefeated) yield return null;
            }
            else
            {
                spawner.Configure(level, false);
                while (kills < level.killsRequired) yield return null;
            }

            // level clear
            spawner.StopSpawning();
            gm.SetState(GameState.Transition);
            if (CompanionManager.Instance != null) CompanionManager.Instance.OnLevelCleared();
            Bullet.ClearEnemyProjectiles();
            foreach (var e in Enemy.Active.ToArray()) e.Despawn();
            int bonus = 100 * level.levelNumber;
            gm.AddScore(bonus);
            bool last = i == levels.Length - 1;
            if (!last)
            {
                ui.ShowBanner("LEVEL CLEAR!", "+" + bonus + " BONUS", levelClearDelay);
                AudioManager.Play(Sfx.LevelClear, 0.9f, 0f);
                yield return new WaitForSeconds(levelClearDelay);
                if (UpgradeManager.Instance != null)
                    yield return StartCoroutine(UpgradeManager.Instance.OfferUpgrades(level.levelNumber));
                cameraController.SetFullView(false);
            }
        }
        gm.Victory();
    }

    void ActivateMap(MapRuntime map)
    {
        foreach (var m in maps) m.gameObject.SetActive(m == map);
        activeMap = map;
        Physics2D.SyncTransforms();
        player.Teleport(map.PlayerSpawn);
        pathfinder.Build(map.WorldBounds, player.transform);
        cameraController.SetBounds(map.WorldBounds);
        cameraController.SetFullView(false);
        cameraController.Snap();
        Camera.main.backgroundColor = map.definition.backgroundColor;
        foreach (var p in FindObjectsByType<PickUp>()) Destroy(p.gameObject);
    }

    void SpawnBoss(LevelData level, MapRuntime map)
    {
        var prefab = GameAssets.I.bossPrefab;
        Vector2 pos = map.BossSpawn;
        // don't drop the boss right on top of the player
        if (Vector2.Distance(pos, player.transform.position) < 5f)
            pos = (Vector2)map.WorldBounds.center + ((Vector2)map.WorldBounds.center - (Vector2)player.transform.position).normalized * 5f;
        var go = Instantiate(prefab, pos, Quaternion.identity);
        go.GetComponent<BossController>().Setup(level.boss, level.bossHealthMultiplier, map.WorldBounds);
    }

    public void NotifyEnemyKilled(Enemy enemy)
    {
        kills++;
        var level = Current;
        if (!level.IsBossLevel && UIManager.Instance != null)
            UIManager.Instance.SetObjective("DEFEAT " + Mathf.Min(kills, level.killsRequired) + " / " + level.killsRequired);
    }

    public void NotifyBossDefeated()
    {
        bossDefeated = true;
    }
}
