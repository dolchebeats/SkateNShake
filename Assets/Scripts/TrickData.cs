using UnityEngine;

[System.Serializable]
public class TrickData {
    public string name;
    public int level;
    public int weight;
    public int score;
    public string animatorTrigger;
    [Tooltip("Seconds into the skateboard clip (at speed 1) when the flip is finished and the board is caught. Landing before this is a bail. 0 for grinds and spins.")]
    public float catchTime;
}
