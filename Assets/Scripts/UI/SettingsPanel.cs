using UnityEngine;
using UnityEngine.UI;

// Music / SFX volume, screen shake and fullscreen. Used in the main menu and the pause menu.
public class SettingsPanel : MonoBehaviour
{
    public Slider musicSlider;
    public Slider sfxSlider;
    public Toggle shakeToggle;
    public Toggle fullscreenToggle;

    void OnEnable()
    {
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
