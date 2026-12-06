using UnityEngine;

// The sun's position comes from the saved total time played, so it carries on from where it was
// when a round restarts (and after closing the app) instead of starting at the same spot.
// Time counts whenever the sun moves: menu, game and game over, but not while paused.
public class SunRotation : MonoBehaviour {
    // The time for a full turn is in GameTuning (world.sunRotationPeriod).

    private void Start() => UpdateRotation(); // the save may not be loaded yet; Update fixes it

    private void Update() {
        if (SaveManager.saveData != null) SaveManager.saveData.timePlayed += Time.deltaTime;
        UpdateRotation();
    }

    private void UpdateRotation() {
        double played = SaveManager.saveData != null ? SaveManager.saveData.timePlayed : 0;
        float x = SunClock.Angle(played, GameTuning.Current.world.sunRotationPeriod);

        // Y oscillates between 45 and 135 depending on X
        float y = 90f + 45f * Mathf.Sin(x * Mathf.Deg2Rad * 2f) * -1f;

        transform.rotation = Quaternion.Euler(x, y, 0f);
    }

    // Save the time so it isn't lost: before a restart reloads the scene (the new scene loads the
    // save from disk), when the app goes to the background on a phone, and when it quits.
    private void OnDestroy() => SaveTime();
    private void OnApplicationPause(bool paused) { if (paused) SaveTime(); }
    private void OnApplicationQuit() => SaveTime();

    private static void SaveTime() {
        if (SaveManager.saveData != null) SaveManager.Save();
    }
}
