using UnityEngine;

// Attach this to the Enemy prefab.
// Requires: Rigidbody2D, Collider2D, Tag = "Enemy".
public class Enemy : MonoBehaviour
{
    public float moveSpeed = 2f;
    public int maxHealth = 3;
    public int contactDamage = 1;

    private int currentHealth;
    private Transform player;
    private Rigidbody2D rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        currentHealth = maxHealth;
    }

    void Start()
    {
        // Find the player once at start (Player GameObject must be tagged "Player")
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            player = playerObj.transform;
    }

    void FixedUpdate()
    {
        if (player == null) return;

        // Simple "walk toward the player" AI
        Vector2 direction = (player.position - transform.position).normalized;
        rb.MovePosition(rb.position + direction * moveSpeed * Time.fixedDeltaTime);
    }

    public void TakeDamage(int amount)
    {
        currentHealth -= amount;
        if (currentHealth <= 0)
        {
            // Notify GameManager to add score before destroying
            if (GameManager.Instance != null)
                GameManager.Instance.AddScore(10);

            Destroy(gameObject);
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            PlayerHealth ph = collision.gameObject.GetComponent<PlayerHealth>();
            if (ph != null)
                ph.TakeDamage(contactDamage);
        }
    }
}
