using UnityEngine;

// Always-present helper (created before the first scene loads, kept across scenes).
// - Updates the input mode every frame (GameInput).
// - Browser behaviour: pauses the game and clears held inputs when the tab is hidden or the
//   page loses focus; pauses while a touch device is held in portrait and resumes in landscape.
// - Applies the graphics-quality setting (effects density and frame-rate cap only).
// The web page calls OnPageHidden / OnPageVisible on the object named "WebBridge" through
// unityInstance.SendMessage.
public class WebBridge : MonoBehaviour
{
    public static WebBridge Instance;

    bool pausedForOrientation;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        if (Instance != null) return;
        var go = new GameObject("WebBridge");
        DontDestroyOnLoad(go);
        go.AddComponent<WebBridge>();
    }

    static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;

    void Awake()
    {
        Instance = this;
        GameInput.Init();
        ApplyGraphics();
    }

    void Update()
    {
        GameInput.UpdateMode();
        HandleOrientation();
        SyncFullscreenButton();
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    static extern void CG_SetFullscreenButtonAllowed(int allowed);
#else
    static void CG_SetFullscreenButtonAllowed(int allowed) { }
#endif

    int fullscreenAllowed = -1;
    MainMenuController menu;

    // The page's fullscreen button sits at the bottom centre. Allow it only where that spot is free:
    // during play and on the main menu, not over pause / settings / story / end screens.
    void SyncFullscreenButton()
    {
        bool allowed;
        var gm = GameManager.Instance;
        if (gm != null)
        {
            allowed = gm.State == GameState.Playing || gm.State == GameState.Transition;
        }
        else
        {
            if (menu == null) menu = FindAnyObjectByType<MainMenuController>();
            allowed = menu != null &&
                      (menu.settingsPanel == null || !menu.settingsPanel.activeInHierarchy) &&
                      (menu.howToPanel == null || !menu.howToPanel.activeInHierarchy);
        }
        int value = allowed ? 1 : 0;
        if (value == fullscreenAllowed) return;
        fullscreenAllowed = value;
        CG_SetFullscreenButtonAllowed(value);
    }

    // Landscape is required on touch devices: pause in portrait, resume automatically in landscape.
    void HandleOrientation()
    {
        bool portrait = GameInput.TouchMode && Screen.height > Screen.width;
        var gm = GameManager.Instance;
        if (portrait)
        {
            if (gm != null && (gm.State == GameState.Playing || gm.State == GameState.Transition))
            {
                GameInput.ResetAll();
                gm.Pause();
                pausedForOrientation = true;
            }
        }
        else if (pausedForOrientation)
        {
            pausedForOrientation = false;
            if (gm != null && gm.State == GameState.Paused) gm.Resume();
        }
    }

    public bool PausedForOrientation => pausedForOrientation;

    void PauseIfPlaying()
    {
        GameInput.ResetAll();
        var gm = GameManager.Instance;
        if (gm != null && (gm.State == GameState.Playing || gm.State == GameState.Transition)) gm.Pause();
    }

    void OnApplicationFocus(bool focused)
    {
        if (!IsWeb) return; // in the Editor, clicking another window must not pause the game
        if (!focused) PauseIfPlaying();
        else GameInput.ResetAll();
    }

    void OnApplicationPause(bool paused)
    {
        if (IsWeb && paused) PauseIfPlaying();
    }

    // ---- called from the web page (index.html)
    public void OnPageHidden() => PauseIfPlaying();
    public void OnPageVisible() => GameInput.ResetAll();

    // ---- graphics quality
    public static float EffectsDensity => GameSettings.GraphicsQuality == 0 ? 0.4f : GameSettings.GraphicsQuality == 1 ? 0.7f : 1f;

    public static void ApplyGraphics()
    {
        // Gameplay is frame-rate independent (Time.deltaTime / FixedUpdate), so a lower cap only
        // saves battery and heat on weak phones. -1 = the browser's display rate (usually 60).
        Application.targetFrameRate = GameSettings.GraphicsQuality == 0 ? 30 : -1;
    }
}
