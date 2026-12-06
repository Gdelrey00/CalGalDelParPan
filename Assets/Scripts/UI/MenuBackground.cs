using UnityEngine;

// Slowly pans the camera over the town map behind the main menu.
public class MenuBackground : MonoBehaviour
{
    public float rangeX = 6f;
    public float rangeY = 3f;
    public float speed = 0.06f;

    void Update()
    {
        float t = Time.unscaledTime * speed;
        transform.position = new Vector3(Mathf.Sin(t * 2f * Mathf.PI) * rangeX, Mathf.Sin(t * 1.3f * Mathf.PI) * rangeY, -10f);
    }
}
