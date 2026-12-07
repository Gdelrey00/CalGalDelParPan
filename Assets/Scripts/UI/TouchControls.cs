using System;
using System.Collections.Generic;
using UnityEngine;

// Twin-stick touch controls for phones and tablets (left stick moves, right stick aims and fires),
// plus touch buttons for the actions the game already has: Reload, Pause and Revive (hold, only
// shown next to a downed support companion). Visible only in touch mode during play.
//
// In touch mode it also moves the bottom HUD panels (health, companion, ammo) to the top corners
// so the player's thumbs never cover them, and restores the desktop layout in keyboard/mouse mode.
public class TouchControls : MonoBehaviour
{
    [Header("Controls")]
    public CanvasGroup root;
    public VirtualJoystick moveStick;
    public VirtualJoystick aimStick;
    public TouchButton reloadButton;
    public TouchButton pauseButton;
    public TouchButton reviveButton;

    [Header("Tuning")]
    [Tooltip("Right stick strength (0-1) needed before the gun fires. Below it the stick only aims.")]
    [Range(0.1f, 1f)] public float fireDeadZone = 0.45f;
    [Tooltip("Overall scale of the sticks and buttons.")]
    [Range(0.6f, 1.6f)] public float controlScale = 1f;

    [Serializable]
    public class HudPlacement
    {
        public RectTransform target;
        public bool hideInTouch;
        public Vector2 anchor;   // touch layout: anchor (min = max)
        public Vector2 pivot;
        public Vector2 position;
        public float scale = 1f;

        [NonSerialized] public Vector2 dAnchorMin, dAnchorMax, dPivot, dPos;
        [NonSerialized] public Vector3 dScale;
        [NonSerialized] public bool dActive;
    }

    [Header("HUD layout in touch mode")]
    public List<HudPlacement> hudPlacements = new List<HudPlacement>();

    Transform player;
    bool layoutTouch;
    float baseScale = 1f;

    void Awake()
    {
        foreach (var h in hudPlacements)
        {
            if (h.target == null) continue;
            h.dAnchorMin = h.target.anchorMin; h.dAnchorMax = h.target.anchorMax;
            h.dPivot = h.target.pivot; h.dPos = h.target.anchoredPosition;
            h.dScale = h.target.localScale; h.dActive = h.target.gameObject.activeSelf;
        }
        if (reloadButton != null) reloadButton.Pressed += GameInput.QueueReload;
        if (pauseButton != null) pauseButton.Pressed += OnPause;
        GameInput.TouchModeChanged += OnModeChanged;
        if (root != null) baseScale = root.transform.localScale.x;
    }

    void OnDestroy()
    {
        GameInput.TouchModeChanged -= OnModeChanged;
        GameInput.ResetTouch();
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        ApplyLayout(GameInput.TouchMode);
    }

    void OnModeChanged(bool touch) => ApplyLayout(touch);

    void OnPause()
    {
        var gm = GameManager.Instance;
        if (gm != null && (gm.State == GameState.Playing || gm.State == GameState.Transition)) gm.Pause();
    }

    void Update()
    {
        var gm = GameManager.Instance;
        bool gameplay = gm == null || gm.State == GameState.Playing || gm.State == GameState.Transition;
        bool show = GameInput.TouchMode && gameplay;
        if (root != null && root.gameObject.activeSelf != show)
        {
            root.gameObject.SetActive(show);
            if (!show) GameInput.ResetTouch();
        }
        if (root != null) root.transform.localScale = Vector3.one * baseScale * controlScale;
        if (layoutTouch != GameInput.TouchMode) ApplyLayout(GameInput.TouchMode);
        if (!show) return;

        // feed the shared input state
        GameInput.TouchMove = moveStick != null ? moveStick.Value : Vector2.zero;
        Vector2 aim = aimStick != null ? aimStick.Value : Vector2.zero;
        GameInput.TouchAim = aim;
        GameInput.TouchAimActive = aim.sqrMagnitude > 0.0001f;
        GameInput.TouchFire = aim.magnitude >= fireDeadZone;

        // revive: only next to a downed companion
        bool reviveVisible = false;
        var cm = CompanionManager.Instance;
        if (cm != null && cm.Active != null && cm.Active.IsDowned && player != null)
            reviveVisible = Vector2.Distance(cm.Active.transform.position, player.position) <= cm.Data.reviveRange;
        if (reviveButton != null && reviveButton.gameObject.activeSelf != reviveVisible) reviveButton.gameObject.SetActive(reviveVisible);
        GameInput.TouchInteract = reviveVisible && reviveButton != null && reviveButton.IsHeld;
    }

    void ApplyLayout(bool touch)
    {
        layoutTouch = touch;
        foreach (var h in hudPlacements)
        {
            if (h.target == null) continue;
            if (touch)
            {
                if (h.hideInTouch) { h.target.gameObject.SetActive(false); continue; }
                h.target.anchorMin = h.target.anchorMax = h.anchor;
                h.target.pivot = h.pivot;
                h.target.anchoredPosition = h.position;
                h.target.localScale = Vector3.one * h.scale;
            }
            else
            {
                if (h.hideInTouch) { h.target.gameObject.SetActive(h.dActive); continue; }
                h.target.anchorMin = h.dAnchorMin; h.target.anchorMax = h.dAnchorMax;
                h.target.pivot = h.dPivot;
                h.target.anchoredPosition = h.dPos;
                h.target.localScale = h.dScale;
            }
        }
    }
}
