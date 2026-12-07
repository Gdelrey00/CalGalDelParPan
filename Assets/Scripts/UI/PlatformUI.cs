using UnityEngine;
using UnityEngine.UI;

// Small platform adjustments for the UI.
// In a web browser Application.Quit() does nothing (a page can't close its own tab), so the
// QUIT buttons are hidden there instead of being left as buttons that do nothing.
public static class PlatformUI
{
    public static bool IsWeb => Application.platform == RuntimePlatform.WebGLPlayer;

    public static void HideQuitButtonsOnWeb(Transform root)
    {
        if (!IsWeb || root == null) return;
        foreach (var button in root.GetComponentsInChildren<Button>(true))
            if (button.name == "QuitButton") button.gameObject.SetActive(false);
    }
}
