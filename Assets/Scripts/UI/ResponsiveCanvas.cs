using UnityEngine;
using UnityEngine.UI;

// Keeps menus and the HUD readable and comfortable to tap on small touch screens.
// Desktop: scale with the screen against 1920x1080 (half width, half height, as before).
// Short touch screens (phones in landscape): scale by height against a slightly smaller
// reference, so the UI is drawn larger but tall layouts (menu buttons, settings, panels)
// still fit between the top and bottom edges whatever the phone's aspect ratio.
// The game world (camera) is not affected.
[RequireComponent(typeof(CanvasScaler))]
public class ResponsiveCanvas : MonoBehaviour
{
    public Vector2 desktopReference = new Vector2(1920, 1080);
    [Range(0f, 1f)] public float desktopMatch = 0.5f;
    [Tooltip("Used in touch mode when the screen's short side is below smallScreenHeight pixels.")]
    public Vector2 smallTouchReference = new Vector2(1700, 960);
    [Range(0f, 1f)] public float smallTouchMatch = 1f;
    public int smallScreenHeight = 900;

    CanvasScaler scaler;

    void Awake()
    {
        scaler = GetComponent<CanvasScaler>();
        Apply();
    }

    void Update() => Apply();

    void Apply()
    {
        bool small = GameInput.TouchMode && Mathf.Min(Screen.width, Screen.height) < smallScreenHeight;
        Vector2 want = small ? smallTouchReference : desktopReference;
        float match = small ? smallTouchMatch : desktopMatch;
        if (scaler.referenceResolution != want) scaler.referenceResolution = want;
        if (!Mathf.Approximately(scaler.matchWidthOrHeight, match)) scaler.matchWidthOrHeight = match;
    }
}
