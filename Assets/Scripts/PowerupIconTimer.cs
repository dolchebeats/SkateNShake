using UnityEngine;
using UnityEngine.UI;

// A dark wedge over a powerup icon that sweeps clockwise from the top as the powerup runs out.
// Counts game time (Time.deltaTime), like the powerup's own WaitForSeconds, so it stays in step
// through the Stopwatch slow-down and pausing.
public class PowerupIconTimer : MonoBehaviour {
    [Tooltip("A Filled, Radial 360 Image drawn over the icon.")]
    [SerializeField] private Image shade;

    private float duration;
    private float elapsed;

    public void Begin(float seconds) {
        duration = seconds;
        elapsed = 0f;
        Refresh();
    }

    private void Update() {
        elapsed += Time.deltaTime;
        Refresh();
    }

    private void Refresh() {
        if (shade != null) shade.fillAmount = PowerupTimer.Shaded(elapsed, duration);
    }
}
