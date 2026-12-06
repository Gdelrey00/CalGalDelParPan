using UnityEngine;

// Anything bullets can hurt: enemies, bosses and the player.
public interface IDamageable
{
    void TakeDamage(int amount, Vector2 hitDirection);
}
