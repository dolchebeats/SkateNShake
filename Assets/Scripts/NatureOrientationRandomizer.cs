using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NatureOrientationRandomizer : MonoBehaviour
{
    // Runs on every spawn, including reuse from the pool, so reused plots don't look identical.
    void OnEnable()
    {
        // Uniform scale (the old code computed `scale` but never used it and stretched each axis
        // separately, which squashes trees and bushes).
        float scale = Random.Range(1f, 1.5f);
        transform.localScale = new Vector3(scale, scale, scale);
        // new Quaternion(0, angle, 0, 0) is not a rotation by `angle` degrees: Quaternion fields are
        // not angles, and that value always normalises to the same 180° turn, so every tree faced
        // the same way. Quaternion.Euler takes degrees.
        transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
    }


}
