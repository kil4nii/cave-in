using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// HUD + panels inside a level scene (Unity UI / uGUI Canvas).
// Listens to GameManager events to show or hide panels and give the player feedback.
// Buttons call the public methods at the bottom (set in each Button's OnClick list).
public class UIManager : MonoBehaviour
{
    [Header("HUD")]
    public Text goldText;
    public Text dangerText;
    public Text levelText;
    public Text timeText;
    public Slider timeSlider;
    public Image[] heartIcons;          // one icon per life (up to max lives)

    [Header("Feedback")]
    public Image damageFlash;           // full-screen red image, faded out after a hit
    public CanvasGroup banner;          // big text in the middle at the start of a level
    public Text bannerTitle;
    public Text bannerSubtitle;

    [Header("Panels")]
    public GameObject pausePanel;
    public GameObject levelCompletePanel;
    public Text levelCompleteTitle;
    public Text levelCompleteStats;
    public Text continueButtonLabel;

    GameManager gm;
    float dangerPulse;
    float flashAlpha;

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null || gm.Level == null)
        {
            Debug.LogError("UIManager: no GameManager or LevelSettings in this level scene. HUD disabled.", this);
            gm = null;
            enabled = false;   // stops Update from throwing every frame
            return;
        }
        gm.OnStateChanged += HandleStateChanged;
        gm.OnGoldCollected += HandleGold;
        gm.OnPlayerHit += HandleHit;

        pausePanel.SetActive(false);
        levelCompletePanel.SetActive(false);
        damageFlash.color = new Color(1f, 0f, 0f, 0f);

        LevelSettings level = gm.Level;
        levelText.text = level.levelName.ToUpper();
        StartCoroutine(ShowBanner(level.levelName, level.subtitle + "\nSurvive " + Mathf.RoundToInt(level.duration) + " seconds", 2.5f));
    }

    void OnDestroy()
    {
        if (gm == null) return;
        gm.OnStateChanged -= HandleStateChanged;
        gm.OnGoldCollected -= HandleGold;
        gm.OnPlayerHit -= HandleHit;
    }

    void Update()
    {
        // Texts and bars
        goldText.text = "GOLD  " + gm.Gold;
        timeText.text = Mathf.CeilToInt(gm.TimeLeft) + "s";
        timeSlider.value = 1f - gm.TimeLeft / gm.Level.duration;   // fills up as you get closer to escaping
        for (int i = 0; i < heartIcons.Length; i++) heartIcons[i].enabled = i < gm.Lives;

        // Danger text pops bigger and yellow when you take gold (shows greed raising the danger)
        dangerPulse = Mathf.Max(0f, dangerPulse - Time.unscaledDeltaTime * 2.5f);
        dangerText.text = "DANGER x" + gm.Danger.ToString("0.0");
        dangerText.fontSize = 34 + Mathf.RoundToInt(dangerPulse * 18f);
        dangerText.color = Color.Lerp(Color.white, Color.yellow, dangerPulse);

        // Red screen flash after a hit
        flashAlpha = Mathf.Max(0f, flashAlpha - Time.unscaledDeltaTime * 2f);
        damageFlash.color = new Color(1f, 0f, 0f, flashAlpha * 0.45f);
    }

    void HandleGold() { dangerPulse = 1f; }
    void HandleHit() { flashAlpha = 1f; }

    void HandleStateChanged(GameState state)
    {
        pausePanel.SetActive(state == GameState.Paused);

        if (state == GameState.LevelComplete)
        {
            levelCompletePanel.SetActive(true);
            bool last = gm.IsLastLevel;
            levelCompleteTitle.text = last ? "YOU ESCAPED THE MINE!" : gm.Level.levelName.ToUpper() + " CLEARED!";
            levelCompleteStats.text = "Gold this level: " + gm.LevelGold + "\nTotal gold: " + gm.Gold + "\nLives left: " + gm.Lives;
            continueButtonLabel.text = last ? "FINISH" : "NEXT LEVEL";
        }
        else if (state == GameState.GameOver)
        {
            StartCoroutine(ShowBanner("BURIED!", "The cave collapsed on you...", 3f));
        }
    }

    IEnumerator ShowBanner(string title, string subtitle, float seconds)
    {
        bannerTitle.text = title;
        bannerSubtitle.text = subtitle;
        banner.alpha = 1f;
        yield return new WaitForSecondsRealtime(seconds);
        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime * 2f)
        {
            banner.alpha = t;
            yield return null;
        }
        banner.alpha = 0f;
    }

    // ---------------- Button actions ----------------
    public void Resume() { Click(); if (gm != null) gm.TogglePause(); }
    public void MainMenu() { Click(); if (gm != null) gm.GoToMainMenu(); }
    public void Continue() { Click(); if (gm != null) gm.NextLevel(); }

    static void Click()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Click");
    }
}
