using UnityEngine;

// Follows the player inside the map bounds during normal levels and pulls back to show
// the whole map during boss fights (per the storyboard). Also owns screen shake.
[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    public static CameraController Instance;

    public Transform target;
    [Tooltip("Orthographic size while following the player.")]
    public float followSize = 4.6f;
    public float smoothTime = 0.12f;
    public float zoomSpeed = 2.5f;
    [Tooltip("How far the camera leans toward the mouse cursor (world units).")]
    public float lookAhead = 1.2f;

    Camera cam;
    Bounds bounds = new Bounds(Vector3.zero, new Vector3(28f, 17.92f, 1f));
    bool fullView;
    Vector3 velocity;
    float shakeTime, shakeDuration, shakeMagnitude;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        cam.orthographic = true;
    }

    public void SetBounds(Bounds b) => bounds = b;

    public void SetFullView(bool on) => fullView = on;

    float FullMapSize => Mathf.Max(bounds.extents.y, bounds.extents.x / Mathf.Max(0.1f, cam.aspect));

    public void Snap()
    {
        cam.orthographicSize = fullView ? FullMapSize : followSize;
        transform.position = Desired();
        velocity = Vector3.zero;
    }

    public static void Shake(float magnitude, float duration)
    {
        if (Instance == null || !GameSettings.ScreenShake) return;
        if (magnitude >= Instance.shakeMagnitude * (Instance.shakeTime / Mathf.Max(0.001f, Instance.shakeDuration)))
        {
            Instance.shakeMagnitude = magnitude;
            Instance.shakeDuration = duration;
            Instance.shakeTime = duration;
        }
    }

    Vector3 Desired()
    {
        Vector3 p;
        if (fullView || target == null)
        {
            p = bounds.center;
        }
        else
        {
            p = target.position;
            if (Time.timeScale > 0f && lookAhead > 0f)
            {
                Vector3 mouse = cam.ScreenToWorldPoint(Input.mousePosition);
                Vector3 lean = Vector3.ClampMagnitude((mouse - target.position) * 0.2f, lookAhead);
                p += lean;
            }
        }
        float halfH = cam.orthographicSize;
        float halfW = halfH * cam.aspect;
        p.x = bounds.extents.x > halfW ? Mathf.Clamp(p.x, bounds.min.x + halfW, bounds.max.x - halfW) : bounds.center.x;
        p.y = bounds.extents.y > halfH ? Mathf.Clamp(p.y, bounds.min.y + halfH, bounds.max.y - halfH) : bounds.center.y;
        p.z = -10f;
        return p;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        float targetSize = fullView ? FullMapSize : followSize;
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, 1f - Mathf.Exp(-zoomSpeed * dt));

        Vector3 pos = Vector3.SmoothDamp(transform.position - ShakeOffsetLast, Desired(), ref velocity, smoothTime);
        Vector3 shake = Vector3.zero;
        if (shakeTime > 0f)
        {
            shakeTime -= dt;
            float k = Mathf.Clamp01(shakeTime / shakeDuration);
            shake = (Vector3)(Random.insideUnitCircle * shakeMagnitude * k);
        }
        ShakeOffsetLast = shake;
        transform.position = pos + shake;
    }

    Vector3 ShakeOffsetLast;
}
