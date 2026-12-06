using UnityEngine;

// Attach this to an empty GameObject called "Spawner".
// Spawns enemies at random points around the player, in waves that get
// slightly harder over time — this is the "roguelike" difficulty curve.
public class EnemySpawner : MonoBehaviour
{
    public GameObject enemyPrefab;
    public float spawnRadius = 8f;       // distance from player to spawn enemies
    public float timeBetweenSpawns = 2f; // starting spawn rate
    public float minSpawnTime = 0.4f;    // fastest the spawn rate can get
    public float difficultyRampTime = 15f; // every X seconds, spawns get faster

    private float timer;
    private float rampTimer;
    private Transform player;

    void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
    }

    void Update()
    {
        timer += Time.deltaTime;
        rampTimer += Time.deltaTime;

        // Every difficultyRampTime seconds, spawn faster (harder run)
        if (rampTimer >= difficultyRampTime)
        {
            rampTimer = 0f;
            timeBetweenSpawns = Mathf.Max(minSpawnTime, timeBetweenSpawns - 0.2f);
        }

        if (timer >= timeBetweenSpawns)
        {
            timer = 0f;
            SpawnEnemy();
        }
    }

    void SpawnEnemy()
    {
        if (player == null || enemyPrefab == null) return;

        // Pick a random point on a circle around the player
        Vector2 randomDirection = Random.insideUnitCircle.normalized;
        Vector2 spawnPos = (Vector2)player.position + randomDirection * spawnRadius;

        Instantiate(enemyPrefab, spawnPos, Quaternion.identity);
    }
}
