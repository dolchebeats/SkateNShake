using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PowerupHandler : MonoBehaviour
{
    public GameObject coin;
    public GameObject Coin3x;
    public GameObject Stopwatch;
    public GameObject JumpBoost;
    public GameObject Shield;
    // Start is called before the first frame update
    void Awake()
    {
        float chance = Random.Range(0f, 1f);
        // Odds come from GameTuning (powerups, spawn odds).
        GameObject pick = GameTuning.Current.powerups.Pick(chance) switch {
            PowerupKind.Stopwatch => Stopwatch,
            PowerupKind.JumpBoost => JumpBoost,
            PowerupKind.Coin3x => Coin3x,
            PowerupKind.Shield => Shield,
            _ => coin,
        };
        Instantiate(pick, gameObject.transform);
    }
}
