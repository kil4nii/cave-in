using UnityEngine;
using UnityEngine.UI;

// Used in both the GameOver scene and the Victory scene.
public class EndScreenUI : MonoBehaviour
{
    public bool isVictory;
    public Text statsText;

    void Start()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.LogError("EndScreenUI: no GameManager in the scene.", this);
            return;
        }
        if (isVictory)
        {
            statsText.text = "You escaped with " + gm.Gold + " gold!\n" +
                             (gm.NewHighScore ? "NEW RECORD!" : "Best escape: " + gm.HighScore + " gold");
        }
        else
        {
            statsText.text = "You were buried on Level " + gm.LevelNumber + ".\n" +
                             "The " + gm.Gold + " gold you carried is lost forever.";
        }
    }

    public void PlayAgain() { Click(); if (GameManager.Instance != null) GameManager.Instance.StartNewGame(); }
    public void MainMenu() { Click(); if (GameManager.Instance != null) GameManager.Instance.GoToMainMenu(); }

    static void Click()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Click");
    }
}
