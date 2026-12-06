using UnityEngine;

// Attach this to the Player GameObject.
// Moves the player with WASD or Arrow Keys.
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;

    private Rigidbody2D rb;
    private Vector2 moveInput;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f; // top-down game, no gravity
    }

    void Update()
    {
        // Read input every frame
        moveInput.x = Input.GetAxisRaw("Horizontal"); // A/D or Left/Right
        moveInput.y = Input.GetAxisRaw("Vertical");   // W/S or Up/Down
        moveInput.Normalize();
    }

    void FixedUpdate()
    {
        // Move using physics for smooth collision handling
        rb.MovePosition(rb.position + moveInput * moveSpeed * Time.fixedDeltaTime);
    }
}
