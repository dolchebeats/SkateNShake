using UnityEngine;

[System.Serializable]
public class TrickData {
    public string name;
    public int level;
    public int weight;
    public int score;
    public string animatorTrigger;
    [Tooltip("Seconds from the trick starting until the board is caught (flip finished), at board Animator speed 1. Flips and shuvs both finish on frame 29 of their clips (0.48 s). Landing before this is a bail. 0 for grinds and spins.")]
    public float catchTime;
}
