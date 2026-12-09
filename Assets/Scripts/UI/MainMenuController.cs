using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main Menu scene: Play, Continue (from the furthest map reached), Settings, How to Play, Quit.
public class MainMenuController : MonoBehaviour
{
    public string gameScene = "barilgame";
    public Button continueButton;
    public TMP_Text continueLabel;
    public TMP_Text highScoreText;
    public GameObject settingsPanel;
    public GameObject howToPanel;
    public RectTransform titleBlock;
    public RectTransform heroImage;

    void Start()
    {
        Time.timeScale = 1f;
        PlatformUI.HideQuitButtonsOnWeb(transform.root);
        Cursor.visible = true;
        int checkpoint = GameSettings.Checkpoint;
        if (continueButton != null) continueButton.gameObject.SetActive(checkpoint > 0);
        if (continueLabel != null) continueLabel.text = "CONTINUE  ·  LEVEL " + (checkpoint + 1);
        if (highScoreText != null) highScoreText.text = "HIGH SCORE  " + GameSettings.HighScore.ToString("N0");
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (howToPanel != null) howToPanel.SetActive(false);
        if (AudioManager.Instance != null) AudioManager.PlayMusic(AudioManager.Instance.menuMusic);
    }

    void Update()
    {
        float t = Time.unscaledTime;
        if (titleBlock != null) titleBlock.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.3f) * 1.5f);
        if (heroImage != null)
        {
            heroImage.anchoredPosition = new Vector2(heroImage.anchoredPosition.x, -40f + Mathf.Abs(Mathf.Sin(t * 2.2f)) * 18f);
            heroImage.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.2f) * 4f);
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (howToPanel != null) howToPanel.SetActive(false);
        }
    }

    public void Play()
    {
        GameSession.NewRun(0);
        SceneManager.LoadScene(gameScene);
    }

    public void Continue()
    {
        GameSession.NewRun(GameSettings.Checkpoint);
        UpgradeRunState.LoadCheckpoint(); // the upgrades owned when the checkpoint was reached
        SceneManager.LoadScene(gameScene);
    }

    public void OpenSettings() => settingsPanel.SetActive(true);
    public void OpenHowTo() => howToPanel.SetActive(true);
    public void CloseHowTo() => howToPanel.SetActive(false);

    public void Quit()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
