using UnityEngine;


public class PauseManager : MonoBehaviour
{
    public GameObject gameplayPanel;
    public GameObject pausePanel;

    // The Stopwatch power-up runs the game at 0.5x. Unpausing used to force 1x, which ended
    // the slow motion early while the music stayed slowed down. Restore what was there instead.
    private float timeScaleBeforePause = 1f;

    public void PauseGame() {
        timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true; // the skate loop kept playing over the pause menu
        gameplayPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void UnpauseGame() {
        Time.timeScale = timeScaleBeforePause;
        AudioListener.pause = false;
        gameplayPanel.SetActive(true );
        pausePanel.SetActive(false);
    }
}
