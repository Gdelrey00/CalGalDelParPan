using UnityEngine;

// Attach this to a PickUp prefab (small circle sprite works fine).
// Requires Collider2D set as "Is Trigger". Randomly grants one of two
// simple roguelike bonuses when the player touches it.
public class PickUp : MonoBehaviour
{
    public enum PickUpType { Heal, FireRateBoost }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        // Randomly choose a bonus each time — keeps runs varied
        PickUpType type = (Random.value > 0.5f) ? PickUpType.Heal : PickUpType.FireRateBoost;

        if (type == PickUpType.Heal)
        {
            PlayerHealth ph = other.GetComponent<PlayerHealth>();
            if (ph != null) ph.Heal(2);
        }
        else
        {
            PlayerShooting shoot = other.GetComponent<PlayerShooting>();
            if (shoot != null) shoot.fireRate = Mathf.Max(0.1f, shoot.fireRate - 0.05f);
        }

        Destroy(gameObject);
    }
}
