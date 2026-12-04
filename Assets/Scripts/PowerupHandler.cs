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
    // Runs on every spawn, including reuse from the pool: throw away the last spawn's power-up
    // (collected and hidden, or never reached) and roll a new one.
    void OnEnable()
    {
        for (int i = transform.childCount - 1; i >= 0; i--) {
            Destroy(transform.GetChild(i).gameObject);
        }

        float chance = Random.Range(0f, 1f);
        if (chance < 0.5f) {
            Instantiate(coin,gameObject.transform);
        } else if (0.5f <= chance&&chance < 0.625f) {
            Instantiate(Stopwatch, gameObject.transform);
        } else if (0.625f <= chance&&chance < 0.75f) {
            Instantiate(JumpBoost, gameObject.transform);
        } else if (0.75f <= chance && chance < 0.875f) {
            Instantiate(Coin3x, gameObject.transform);
        } else {
            Instantiate(Shield, gameObject.transform);
        }
    }
}
