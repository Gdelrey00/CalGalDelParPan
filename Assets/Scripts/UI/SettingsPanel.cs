using UnityEngine;
using UnityEngine.UI;

// Music / SFX volume, screen shake and fullscreen. Used in the main menu and the pause menu.
public class SettingsPanel : MonoBehaviour
{
    public Slider musicSlider;
    public Slider sfxSlider;
    public Toggle shakeToggle;
    public Toggle fullscreenToggle;
    public TMPro.TMP_Text controlsLabel;
    public TMPro.TMP_Text graphicsLabel;

    static readonly string[] ControlNames = { "AUTO", "TOUCH", "KEYBOARD & MOUSE" };

    void RefreshLabels()
    {
        if (controlsLabel != null) controlsLabel.text = "CONTROLS:  " + ControlNames[(int)GameSettings.Controls];
        if (graphicsLabel != null) graphicsLabel.text = "GRAPHICS:  " + GameSettings.GraphicsNames[GameSettings.GraphicsQuality];
    }

    // Auto -> Touch -> Keyboard & Mouse -> Auto
    public void CycleControls()
    {
        GameSettings.Controls = (ControlMode)(((int)GameSettings.Controls + 1) % 3);
        GameInput.RefreshFromSettings();
        AudioManager.Play(Sfx.UiClick, 0.7f, 0f);
        RefreshLabels();
    }

    // Low -> Medium -> High -> Low (visual effects and frame-rate cap only)
    public void CycleGraphics()
    {
        GameSettings.GraphicsQuality = (GameSettings.GraphicsQuality + 1) % 3;
        WebBridge.ApplyGraphics();
        AudioManager.Play(Sfx.UiClick, 0.7f, 0f);
        RefreshLabels();
    }

    void OnEnable()
    {
        RefreshLabels();
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        if (shakeToggle != null) shakeToggle.SetIsOnWithoutNotify(GameSettings.ScreenShake);
        if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
    }

    public void OnMusicChanged(float value)
    {
        GameSettings.MusicVolume = value;
        if (AudioManager.Instance != null) AudioManager.Instance.ApplyVolumes();
    }

    public void OnSfxChanged(float value)
    {
        GameSettings.SfxVolume = value;
        AudioManager.Play(Sfx.UiHover, 1f, 0f);
    }

    public void OnShakeChanged(bool value)
    {
        GameSettings.ScreenShake = value;
    }

    public void OnFullscreenChanged(bool value)
    {
        Screen.fullScreen = value;
    }

    public void Close()
    {
        AudioManager.Play(Sfx.UiClick, 0.7f, 0f);
        gameObject.SetActive(false);
    }
}
