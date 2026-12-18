using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Main menu: Play, How to Play, Quit, a volume slider and the best score.
public class MenuUI : MonoBehaviour
{
    public GameObject mainPanel;
    public GameObject howToPlayPanel;
    public Slider volumeSlider;
    public Text highScoreText;

    bool starting;   // stops Space/Enter and the Play button both starting the game in the same frame

    void Start()
    {
        mainPanel.SetActive(true);
        howToPlayPanel.SetActive(false);

        if (GameManager.Instance == null)
            Debug.LogError("MenuUI: no GameManager in the scene. Check that the GameManager object has the GameManager script.", this);

        int best = PlayerPrefs.GetInt("HighScore", 0);
        highScoreText.text = best > 0 ? "BEST ESCAPE: " + best + " GOLD" : "No escapes yet";

        volumeSlider.value = AudioListener.volume;
        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    void Update()
    {
        // Keyboard shortcut: SPACE / ENTER starts the game
        Keyboard k = Keyboard.current;
        if (k != null && mainPanel.activeSelf && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
            Play();
    }

    public void Play()
    {
        if (starting || GameManager.Instance == null) return;
        starting = true;
        Click();
        GameManager.Instance.StartNewGame();
    }
    public void ShowHowToPlay(bool show) { Click(); mainPanel.SetActive(!show); howToPlayPanel.SetActive(show); }
    public void OpenHowToPlay() { ShowHowToPlay(true); }
    public void CloseHowToPlay() { ShowHowToPlay(false); }
    public void Quit() { Click(); if (GameManager.Instance != null) GameManager.Instance.QuitGame(); }

    void SetVolume(float value)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.MasterVolume = value;
    }

    static void Click()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Click");
    }
}
