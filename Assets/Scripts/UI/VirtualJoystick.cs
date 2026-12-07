using UnityEngine;
using UnityEngine.EventSystems;

// On-screen joystick for touch play. Put it on a transparent full "zone" (e.g. the left half of
// the screen): a touch anywhere in the zone grabs the stick, and with `floating` on the base jumps
// to where the thumb landed. Each joystick follows only the finger that grabbed it, so two thumbs
// (move + aim) work at the same time. Released, or interrupted (touch cancelled, focus lost),
// it snaps back to its home position with a zero value.
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [Header("Parts")]
    public RectTransform stickBase;
    public RectTransform knob;
    public CanvasGroup group;

    [Header("Behaviour")]
    [Tooltip("Travel of the knob from the centre, in canvas units.")]
    public float radius = 120f;
    [Tooltip("Ignore tiny movements near the centre (fraction of radius). Prevents jitter.")]
    [Range(0f, 0.9f)] public float deadZone = 0.15f;
    [Tooltip("Output multiplier; values above 1 reach full strength before the edge.")]
    [Range(0.5f, 2f)] public float sensitivity = 1.15f;
    [Tooltip("Move the base to where the thumb first touches inside the zone.")]
    public bool floating = true;

    [Header("Look")]
    [Range(0f, 1f)] public float idleOpacity = 0.45f;
    [Range(0f, 1f)] public float activeOpacity = 0.9f;

    public Vector2 Value { get; private set; }
    public float Magnitude => Value.magnitude;
    public bool IsHeld => pointerId != NoPointer;

    const int NoPointer = int.MinValue;
    int pointerId = NoPointer;
    Vector2 homePosition;
    RectTransform zone;

    void Awake()
    {
        zone = (RectTransform)transform;
        if (stickBase != null) homePosition = stickBase.anchoredPosition;
        SetOpacity(idleOpacity);
    }

    void OnDisable() => Release();

    public void OnPointerDown(PointerEventData e)
    {
        if (pointerId != NoPointer) return; // already following another finger
        pointerId = e.pointerId;
        if (floating && stickBase != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)stickBase.parent, e.position, e.pressEventCamera, out Vector2 local))
        {
            // keep the whole base on screen inside the zone
            Rect r = zone.rect;
            local.x = Mathf.Clamp(local.x, r.xMin + radius, r.xMax - radius);
            local.y = Mathf.Clamp(local.y, r.yMin + radius, r.yMax - radius);
            stickBase.localPosition = new Vector3(local.x, local.y, 0f); // stickBase is a child of the zone
        }
        SetOpacity(activeOpacity);
        UpdateStick(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId == pointerId) UpdateStick(e);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId == pointerId) Release();
    }

    void UpdateStick(PointerEventData e)
    {
        if (stickBase == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(stickBase, e.position, e.pressEventCamera, out Vector2 local)) return;
        Vector2 offset = Vector2.ClampMagnitude(local, radius);
        if (knob != null) knob.anchoredPosition = offset;

        float raw = offset.magnitude / radius;
        if (raw < deadZone) { Value = Vector2.zero; return; }
        // rescale so output starts at 0 just outside the dead zone (smooth, no jump)
        float strength = Mathf.Clamp01((raw - deadZone) / (1f - deadZone) * sensitivity);
        Value = offset.normalized * strength;
    }

    // Snap back to the centre and stop all output.
    public void Release()
    {
        pointerId = NoPointer;
        Value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
        if (stickBase != null) stickBase.anchoredPosition = homePosition;
        SetOpacity(idleOpacity);
    }

    void Update()
    {
        // safety net against stuck input: if no finger is on the screen any more, let go
        if (pointerId != NoPointer && Input.touchCount == 0 && !Input.GetMouseButton(0)) Release();
    }

    void SetOpacity(float a)
    {
        if (group != null) group.alpha = a;
    }
}
