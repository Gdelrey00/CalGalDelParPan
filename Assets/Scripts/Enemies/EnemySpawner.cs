using System.Collections;
using UnityEngine;

// Attach this to an empty GameObject called "Spawner".
// Spawns enemies at reachable points around (and preferably off-screen from) the player.
// The LevelManager configures it per level; spawns speed up over time within a level.
public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public float spawnRadius = 7f;          // minimum distance from player to spawn enemies
    public float maxSpawnRadius = 14f;
    public float timeBetweenSpawns = 2f;    // current spawn rate
    public float minSpawnTime = 0.4f;       // fastest the spawn rate can get
    public float difficultyRampTime = 15f;  // every X seconds, spawns get faster
    public int maxAlive = 8;
    public float warningTime = 0.7f;

    private float timer;
    private float rampTimer;
    private Transform player;
    private bool active;
    private int pending;
    private EnemyData[] types;
    private float[] weights;
    private float healthMul = 1f, speedMul = 1f, dropChance = 0.1f;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
    }

    public void Configure(LevelData level, bool bossAdds)
    {
        types = level.enemyTypes;
        weights = level.enemyWeights;
        healthMul = level.healthMultiplier;
        speedMul = level.speedMultiplier;
        dropChance = level.pickupDropChance;
        timeBetweenSpawns = bossAdds ? level.bossAddsInterval : level.spawnInterval;
        minSpawnTime = bossAdds ? level.bossAddsInterval * 0.7f : level.minSpawnInterval;
        maxAlive = bossAdds ? level.bossAddsMaxAlive : level.maxAlive;
        timer = bossAdds ? 0f : timeBetweenSpawns * 0.6f;
        rampTimer = 0f;
        active = types != null && types.Length > 0;
    }

    public void StopSpawning()
    {
        active = false;
        StopAllCoroutines();
        pending = 0;
    }

    void Update()
    {
        if (!active || player == null) return;
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;

        timer += Time.deltaTime;
        rampTimer += Time.deltaTime;

        // Every difficultyRampTime seconds, spawn faster
        if (rampTimer >= difficultyRampTime)
        {
            rampTimer = 0f;
            timeBetweenSpawns = Mathf.Max(minSpawnTime, timeBetweenSpawns - 0.15f);
        }

        if (timer >= timeBetweenSpawns && Enemy.Active.Count + pending < maxAlive)
        {
            timer = 0f;
            SpawnEnemy();
        }
    }

    EnemyData PickType()
    {
        if (types.Length == 1 || weights == null || weights.Length != types.Length) return types[Random.Range(0, types.Length)];
        float total = 0f;
        foreach (var w in weights) total += w;
        float r = Random.value * total;
        for (int i = 0; i < types.Length; i++)
        {
            r -= weights[i];
            if (r <= 0f) return types[i];
        }
        return types[types.Length - 1];
    }

    void SpawnEnemy()
    {
        if (player == null || enemyPrefab == null) return;
        Vector2 spawnPos;
        if (Pathfinder.Instance == null || !Pathfinder.Instance.TryGetSpawnPoint(player.position, spawnRadius, maxSpawnRadius, out spawnPos))
        {
            // Pick a random point on a circle around the player
            Vector2 randomDirection = Random.insideUnitCircle.normalized;
            spawnPos = (Vector2)player.position + randomDirection * spawnRadius;
        }
        StartCoroutine(SpawnAfterWarning(PickType(), spawnPos));
    }

    // Used by bosses to summon minions at a specific spot.
    public void SpawnAt(EnemyData type, Vector2 position, float healthMultiplier)
    {
        StartCoroutine(SpawnAfterWarning(type, position, healthMultiplier));
    }

    IEnumerator SpawnAfterWarning(EnemyData type, Vector2 pos, float hpMulOverride = -1f)
    {
        pending++;
        FXManager.SpawnWarning(pos, warningTime);
        yield return new WaitForSeconds(warningTime);
        pending = Mathf.Max(0, pending - 1);
        if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) yield break;
        var go = Instantiate(enemyPrefab, pos, Quaternion.identity);
        go.GetComponent<Enemy>().Setup(type, hpMulOverride > 0f ? hpMulOverride : healthMul, speedMul, dropChance);
    }
}
