using UnityEngine;

// How much of a powerup icon's radial timer is shaded: 0 when picked up, 1 when it runs out.
public static class PowerupTimer {
    public static float Shaded(float elapsed, float duration) =>
        duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
}
