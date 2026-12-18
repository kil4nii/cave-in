using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// All the states the game can be in. The GameManager is always in exactly one of them.
public enum GameState { MainMenu, Playing, Paused, LevelComplete, GameOver, Victory }

// GAME MANAGER (Singleton + DontDestroyOnLoad)
// - Survives scene changes, so lives and gold carry over from level to level.
// - Owns the game state (enum above) and tells other scripts when it changes (C# events).
// - Loads scenes with SceneManager (menu -> Level1 -> Level2 -> Level3 -> Victory / GameOver).
// - Runs the level timer and the "danger" value (greed mechanic from the midterm).
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene names (must be in File > Build Profiles / Build Settings)")]
    public string mainMenuScene = "MainMenu";
    public string[] levelScenes = { "Level1", "Level2", "Level3" };
    public string gameOverScene = "GameOver";
    public string victoryScene = "Victory";

    [Header("Player stats")]
    public int startLives = 3;
    public int maxLives = 5;

    public GameState State { get; private set; } = GameState.MainMenu;
    public int Lives { get; private set; }
    public int Gold { get; private set; }            // gold collected in the whole run
    public int LevelGold { get; private set; }       // gold collected in the current level
    public int CurrentLevelIndex { get; private set; }
    public float TimeLeft { get; private set; }
    public LevelSettings Level { get; private set; } // settings of the level that is loaded now
    public bool NewHighScore { get; private set; }

    public int HighScore => PlayerPrefs.GetInt("HighScore", 0);
    public int LevelNumber => CurrentLevelIndex + 1;
    public bool IsLastLevel => CurrentLevelIndex >= levelScenes.Length - 1;

    // Events: other scripts (UI, Spawner, Audio...) subscribe to these instead of checking every frame.
    public event Action<GameState> OnStateChanged;
    public event Action OnGoldCollected;
    public event Action OnLifeGained;
    public event Action OnPlayerHit;

    // GREED MECHANIC: danger grows over time and with every gold bar taken in this level.
    // Rocks fall faster and spawn more often when danger is high.
    public float Danger
    {
        get
        {
            if (Level == null) return 1f;
            float elapsed = Level.duration - TimeLeft;
            return Level.startDanger + elapsed * Level.dangerPerSecond + LevelGold * Level.dangerPerGold;
        }
    }

    void Awake()
    {
        // Singleton: if a GameManager already exists (from an earlier scene) destroy this copy.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Lives = startLives;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance == this) SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Called by Unity every time a scene finishes loading. We decide the state from the scene.
    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Time.timeScale = 1f;
        StopAllCoroutines();

        Level = FindAnyObjectByType<LevelSettings>();
        if (Level != null)
        {
            // A level scene: start the round
            int index = Array.IndexOf(levelScenes, scene.name);
            CurrentLevelIndex = index >= 0 ? index : 0;
            if (Lives <= 0) Lives = startLives;   // e.g. pressing Play directly on a level scene
            LevelGold = 0;
            TimeLeft = Level.duration;
            SetState(GameState.Playing);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelMusic();
        }
        else if (scene.name == gameOverScene)
        {
            SetState(GameState.GameOver);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }
        else if (scene.name == victoryScene)
        {
            SetState(GameState.Victory);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }
        else
        {
            SetState(GameState.MainMenu);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayMenuMusic();
        }
    }

    void Update()
    {
        // Pause / resume with Escape or P
        Keyboard k = Keyboard.current;
        if (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame))
        {
            if (State == GameState.Playing || State == GameState.Paused) TogglePause();
        }

        if (State != GameState.Playing) return;

        // Level timer: survive until it reaches 0 to clear the level (win condition of a level)
        TimeLeft -= Time.deltaTime;
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            CompleteLevel();
        }
    }

    void SetState(GameState newState)
    {
        State = newState;
        OnStateChanged?.Invoke(newState);
    }

    // ---------------- Called by gameplay scripts ----------------

    public void AddGold(int amount)
    {
        if (State != GameState.Playing) return;
        Gold += amount;
        LevelGold += amount;
        OnGoldCollected?.Invoke();
    }

    public void AddLife()
    {
        if (State != GameState.Playing) return;
        Lives = Mathf.Min(maxLives, Lives + 1);
        OnLifeGained?.Invoke();
    }

    public void PlayerHit()
    {
        if (State != GameState.Playing) return;
        Lives--;
        OnPlayerHit?.Invoke();
        if (Lives <= 0) StartCoroutine(GameOverRoutine());   // lose condition
    }

    // ---------------- Flow between scenes ----------------

    public void StartNewGame()
    {
        Gold = 0;
        Lives = startLives;
        NewHighScore = false;
        LoadLevel(0);
    }

    public void LoadLevel(int index)
    {
        CurrentLevelIndex = index;
        Time.timeScale = 1f;
        SceneManager.LoadScene(levelScenes[index]);
    }

    void CompleteLevel()
    {
        SetState(GameState.LevelComplete);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(IsLastLevel ? "Victory" : "LevelComplete");
    }

    // Called by the "Continue" button on the Level Complete panel
    public void NextLevel()
    {
        if (!IsLastLevel)
        {
            LoadLevel(CurrentLevelIndex + 1);
        }
        else
        {
            // Escaped the mine: this is the final win condition
            NewHighScore = Gold > HighScore;
            if (NewHighScore) PlayerPrefs.SetInt("HighScore", Gold);
            PlayerPrefs.Save();
            SceneManager.LoadScene(victoryScene);
        }
    }

    IEnumerator GameOverRoutine()
    {
        SetState(GameState.GameOver);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusic();
            AudioManager.Instance.PlaySFX("GameOver");
        }
        yield return new WaitForSecondsRealtime(2f);   // let the player see the "BURIED!" message
        SceneManager.LoadScene(gameOverScene);
    }

    public void TogglePause()
    {
        if (State == GameState.Playing)
        {
            Time.timeScale = 0f;    // freezes physics, animations and everything using Time.deltaTime
            SetState(GameState.Paused);
        }
        else if (State == GameState.Paused)
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
