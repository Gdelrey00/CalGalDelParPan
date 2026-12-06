using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Attach this to an empty GameObject called "GameManager".
// Handles score, the health text/bar, pause menu, and restarting on game over.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance; // simple singleton so other scripts can reach it

    [Header("Score & Health UI")]
    public Text scoreText;        // assign a UI Text in the Inspector
    public Text healthText;       // assign a UI Text in the Inspector
    public Slider healthSlider;   // assign your HealthSlider in the Inspector (the visual bar)

    [Header("Panels")]
    public GameObject gameOverPanel;  // assign a UI Panel, kept inactive by default
    public GameObject pauseMenuPanel; // assign a UI Panel, kept inactive by default

    private int score = 0;
    private bool isPaused = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
    }

    void Update()
    {
        // ESC para mag-pause/unpause
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    public void AddScore(int amount)
    {
        score += amount;
        if (scoreText != null)
            scoreText.text = "Score: " + score;
    }

    public void UpdateHealthUI(int current, int max)
    {
        if (healthText != null)
            healthText.text = "Health: " + current + " / " + max;

        if (healthSlider != null)
        {
            healthSlider.maxValue = max;
            healthSlider.value = current;
        }
    }

    public void GameOver()
    {
        Time.timeScale = 0f; // freeze the game
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    public void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
    }

    public void Resume()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
    }

    // Call this from a "Restart" button's OnClick() in the Inspector
    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // Call this from a "Quit" button's OnClick() in the Inspector
    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}