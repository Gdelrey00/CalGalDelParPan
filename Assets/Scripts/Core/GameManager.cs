using UnityEngine;
using UnityEngine.SceneManagement;

// UpgradeSelect: the upgrade screen after a cleared level (game frozen, gameplay input and touch controls off).
public enum GameState { Transition, Playing, Paused, Cutscene, GameOver, Victory, UpgradeSelect }

// Attach this to an empty GameObject called "GameManager".
// Singleton that owns the score, game state, pause menu (ESC), game over, victory,
// restart / retry / main menu / quit. UI drawing is delegated to the UIManager.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance; // simple singleton so other scripts can reach it

    [Header("Panels")]
    public GameObject gameOverPanel;  // assign a UI Panel, kept inactive by default
    public GameObject pauseMenuPanel; // assign a UI Panel, kept inactive by default

    [Header("Scenes")]
    public string mainMenuScene = "MainMenu";

    private int score = 0;
    private GameState stateBeforePause;

    public int Score => score;
    public int ScoreAtLevelStart { get; set; }
    public GameState State { get; private set; } = GameState.Transition;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        score = GameSession.CarryScore;
    }

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (UIManager.Instance != null) UIManager.Instance.SetScore(score, false);
        ApplyCursor();
    }

    void Update()
    {
        // ESC to pause / unpause
        // P also pauses: in a browser's fullscreen mode the first ESC press is taken by the browser
        if (GameInput.PausePressed)
        {
            if (State == GameState.Paused) Resume();
            else if (State == GameState.Playing || State == GameState.Transition) Pause();
        }
    }

    public void SetState(GameState state)
    {
        State = state;
        ApplyCursor();
    }

    void ApplyCursor()
    {
        bool gameplay = State == GameState.Playing || State == GameState.Transition;
        Cursor.visible = !gameplay;
        if (UIManager.Instance != null) UIManager.Instance.SetCrosshairVisible(gameplay);
    }

    public void AddScore(int amount)
    {
        if (State == GameState.GameOver || State == GameState.Victory) return;
        score += amount;
        if (UIManager.Instance != null) UIManager.Instance.SetScore(score, true);
    }

    public void UpdateHealthUI(int current, int max)
    {
        if (UIManager.Instance != null) UIManager.Instance.SetHealth(current, max);
    }

    public void OnPlayerDying()
    {
        var spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner != null) spawner.StopSpawning();
        AudioManager.StopMusic(1f);
    }

    public void GameOver()
    {
        if (State == GameState.GameOver) return;
        SetState(GameState.GameOver);
        Time.timeScale = 0f; // freeze the game
        bool record = score > GameSettings.HighScore;
        if (record) GameSettings.HighScore = score;
        AudioManager.Play(Sfx.GameOver, 1f, 0f);
        int level = LevelManager.Instance != null ? LevelManager.Instance.Current.levelNumber : 1;
        if (UIManager.Instance != null) UIManager.Instance.ShowGameOver(score, GameSettings.HighScore, level, record);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    public void Victory()
    {
        if (State == GameState.Victory) return;
        SetState(GameState.Victory);
        Time.timeScale = 0f;
        bool record = score > GameSettings.HighScore;
        if (record) GameSettings.HighScore = score;
        GameSettings.Checkpoint = 0;
        UpgradeRunState.ClearCheckpoint();
        AudioManager.PlayMusic(AudioManager.Instance != null ? AudioManager.Instance.menuMusic : null);
        AudioManager.Play(Sfx.Victory, 1f, 0f);
        if (UIManager.Instance != null) UIManager.Instance.ShowVictory(score, GameSettings.HighScore, record);
    }

    public void Pause()
    {
        stateBeforePause = State;
        SetState(GameState.Paused);
        Time.timeScale = 0f;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
        AudioManager.Play(Sfx.UiClick, 0.6f, 0f);
    }

    public void Resume()
    {
        Time.timeScale = 1f;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.CloseSettings();
            UIManager.Instance.CloseUpgrades();
        }
        SetState(stateBeforePause == GameState.Paused ? GameState.Playing : stateBeforePause);
    }

    // Restart button: a fresh run from Level 1 (upgrades reset).
    public void RestartGame()
    {
        GameSession.NewRun(0);
        Reload();
    }

    // Retry button: replay the level you died on, with the score you had when it started.
    public void RetryLevel()
    {
        GameSession.StartLevelIndex = LevelManager.Instance != null ? LevelManager.Instance.CurrentIndex : 0;
        GameSession.CarryScore = ScoreAtLevelStart;
        GameSession.SkipStory = true;
        GameSession.ReinforcementsUsed = GameSession.ReinforcementsAtLevelStart; // refund this level's reinforcement
        UpgradeRunState.RestoreLevelStart(); // keep the upgrades owned when this level started
        Reload();
    }

    void Reload()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        SceneManager.LoadScene(mainMenuScene);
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
