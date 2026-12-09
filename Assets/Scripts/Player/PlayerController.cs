using UnityEngine;

// Attach this to the Player GameObject.
// Moves the player with WASD or Arrow Keys using Rigidbody2D, and faces the mouse cursor.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5f;     // base speed; Agility upgrades are added by PlayerStats
    [Tooltip("How quickly the player reaches full speed / stops (higher = snappier).")]
    public float acceleration = 18f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Vector2 knockback;
    private PlayerShooting shooting;
    private CharacterAnimator anim;
    private PlayerStats stats;

    public bool CanMove { get; set; } = true;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f; // top-down game, no gravity
        rb.freezeRotation = true;
        shooting = GetComponent<PlayerShooting>();
        anim = GetComponent<CharacterAnimator>();
        stats = GetComponent<PlayerStats>();
    }

    bool InputAllowed
    {
        get
        {
            if (!CanMove) return false;
            var gm = GameManager.Instance;
            return gm == null || gm.State == GameState.Playing || gm.State == GameState.Transition;
        }
    }

    void Update()
    {
        // Read input every frame
        if (InputAllowed)
        {
            // WASD / arrow keys, or the left virtual joystick on touch screens
            moveInput = GameInput.Move;
        }
        else
        {
            moveInput = Vector2.zero;
        }

        if (anim != null && shooting != null && Time.timeScale > 0f)
            anim.FacingLeft = shooting.AimDirection.x < 0f;
    }

    void FixedUpdate()
    {
        // Move using physics for smooth collision handling
        Vector2 target = moveInput * (stats != null ? stats.MoveSpeed : moveSpeed);
        Vector2 v = Vector2.Lerp(rb.linearVelocity - knockback, target, 1f - Mathf.Exp(-acceleration * Time.fixedDeltaTime));
        knockback = Vector2.Lerp(knockback, Vector2.zero, 1f - Mathf.Exp(-10f * Time.fixedDeltaTime));
        rb.linearVelocity = v + knockback;
    }

    public void ApplyKnockback(Vector2 force)
    {
        knockback += force;
    }

    public void Teleport(Vector2 position)
    {
        rb.position = position;
        transform.position = position;
        rb.linearVelocity = Vector2.zero;
        knockback = Vector2.zero;
    }
}
