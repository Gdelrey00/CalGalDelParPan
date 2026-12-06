using UnityEngine;

// Attach this to the Player GameObject.
// Click the mouse to shoot a bullet toward the mouse position.
public class PlayerShooting : MonoBehaviour
{
    public GameObject bulletPrefab;   // Assign the Bullet prefab in Inspector
    public Transform firePoint;       // Empty child object marking where bullets spawn
    public float fireRate = 0.3f;     // Seconds between shots

    private float nextFireTime = 0f;

    void Update()
    {
        if (Input.GetMouseButton(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    void Shoot()
    {
        // Direction from firePoint to mouse position
        Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;
        Vector2 direction = (mouseWorldPos - firePoint.position).normalized;

        GameObject bullet = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);
        Bullet bulletScript = bullet.GetComponent<Bullet>();
        bulletScript.SetDirection(direction);
    }
}
