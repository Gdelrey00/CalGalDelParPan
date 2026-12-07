using System;
using UnityEngine;

// One place every gameplay script reads input from, so the same game works with
// keyboard & mouse and with the on-screen touch controls.
//
// Desktop mode returns exactly the original controls (WASD/arrows, mouse aim, left click / Ctrl,
// R, ESC / P, E). Touch mode reads the virtual joysticks and buttons written by TouchControls.
// In Auto mode the last input the player used wins: a touch switches to touch mode, a key press
// or real mouse movement switches back (handy on laptops with touchscreens and tablets with keyboards).
public static class GameInput
{
    public static bool TouchMode { get; private set; }
    public static event Action<bool> TouchModeChanged;

    // ---- written by TouchControls
    public static Vector2 TouchMove;
    public static Vector2 TouchAim;        // direction and strength of the right stick (0..1)
    public static bool TouchAimActive;     // right stick pushed past its aim dead zone
    public static bool TouchFire;          // right stick pushed past its fire dead zone
    public static bool TouchInteract;      // revive button held
    static bool reloadQueued, pauseQueued;

    static float lastTouchTime = -10f;
    static Vector3 lastMousePos;
    static bool initialised;

    public static void Init()
    {
        if (initialised) return;
        initialised = true;
        // touches must not also act as mouse clicks (a joystick touch would fire at the touch point)
        Input.simulateMouseWithTouches = false;
        lastMousePos = Input.mousePosition;
        SetTouchMode(Wanted(GameSettings.Controls == ControlMode.Auto && Application.isMobilePlatform));
    }

    static bool Wanted(bool autoValue)
    {
        switch (GameSettings.Controls)
        {
            case ControlMode.Touch: return true;
            case ControlMode.KeyboardMouse: return false;
            default: return autoValue;
        }
    }

    // Called every frame by WebBridge.
    public static void UpdateMode()
    {
        bool want = TouchMode;
        if (Input.touchCount > 0)
        {
            lastTouchTime = Time.unscaledTime;
            want = true;
        }
        else if (Time.unscaledTime - lastTouchTime > 1f)
        {
            // ignore the compatibility mouse events browsers send right after a tap
            bool mouseMoved = (Input.mousePosition - lastMousePos).sqrMagnitude > 16f;
            if (Input.anyKeyDown || mouseMoved) want = false;
        }
        lastMousePos = Input.mousePosition;
        SetTouchMode(Wanted(want));
    }

    public static void RefreshFromSettings() => SetTouchMode(Wanted(TouchMode));

    static void SetTouchMode(bool on)
    {
        if (on == TouchMode) return;
        TouchMode = on;
        ResetTouch();
        TouchModeChanged?.Invoke(on);
    }

    public static void ResetTouch()
    {
        TouchMove = TouchAim = Vector2.zero;
        TouchAimActive = TouchFire = TouchInteract = false;
        reloadQueued = pauseQueued = false;
    }

    // Clears every held input (focus lost, tab hidden, touch cancelled) so nothing stays stuck.
    public static void ResetAll()
    {
        ResetTouch();
        Input.ResetInputAxes();
    }

    public static void QueueReload() => reloadQueued = true;
    public static void QueuePause() => pauseQueued = true;

    // ---- read by gameplay scripts
    public static Vector2 Move
    {
        get
        {
            var k = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (TouchMode) k += TouchMove;
            return Vector2.ClampMagnitude(k, 1f);
        }
    }

    public static bool FireHeld =>
        (TouchMode ? TouchFire : Input.GetMouseButton(0)) ||
        Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);

    public static bool ReloadPressed
    {
        get
        {
            bool r = reloadQueued;
            reloadQueued = false;
            return r || Input.GetKeyDown(KeyCode.R);
        }
    }

    public static bool PausePressed
    {
        get
        {
            bool p = pauseQueued;
            pauseQueued = false;
            return p || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
        }
    }

    public static bool InteractHeld(KeyCode key) => TouchInteract || Input.GetKey(key);

    // Story scenes: click / Space / Enter, or a tap anywhere.
    public static bool AdvancePressed
    {
        get
        {
            if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) return true;
            for (int i = 0; i < Input.touchCount; i++)
                if (Input.GetTouch(i).phase == TouchPhase.Began) return true;
            return false;
        }
    }
}
