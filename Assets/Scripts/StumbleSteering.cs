using UnityEngine;

// Steering during a stumble: it starts as the forced push with no say from the player and fades,
// in a straight line over the stumble, into the player's own steering with no push left.
public static class StumbleSteering {
    // elapsed: seconds since the stumble began. forced: the push (-1..1). player: the player's steering.
    public static float Blend(float elapsed, float duration, float forced, float player) {
        float push = duration > 0f ? 1f - Mathf.Clamp01(elapsed / duration) : 0f;
        return forced * push + player * (1f - push);
    }
}
