using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Large on-screen button for touch play. Reports a press (tap) and whether it is being held,
// tracks only the finger that pressed it, and gives visual feedback.
public class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public CanvasGroup group;
    [Range(0f, 1f)] public float idleOpacity = 0.7f;
    [Range(0f, 1f)] public float pressedOpacity = 1f;

    public event Action Pressed;
    public bool IsHeld => pointerId != NoPointer;

    const int NoPointer = int.MinValue;
    int pointerId = NoPointer;

    void Awake() => Visual(false);
    void OnDisable() { pointerId = NoPointer; Visual(false); }

    public void OnPointerDown(PointerEventData e)
    {
        if (pointerId != NoPointer) return;
        pointerId = e.pointerId;
        Visual(true);
        Pressed?.Invoke();
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != pointerId) return;
        pointerId = NoPointer;
        Visual(false);
    }

    void Update()
    {
        if (pointerId != NoPointer && Input.touchCount == 0 && !Input.GetMouseButton(0))
        {
            pointerId = NoPointer;
            Visual(false);
        }
    }

    void Visual(bool down)
    {
        if (group != null) group.alpha = down ? pressedOpacity : idleOpacity;
        transform.localScale = Vector3.one * (down ? 0.92f : 1f);
    }
}
