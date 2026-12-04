using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class CarMovement : MonoBehaviour
{
    [SerializeField] float speed;
    [SerializeField] private Material[] possibleMaterials; // assign in Inspector
    private Renderer rend;

    // Every vehicle on the road, for close-call checks (NearMissDetector).
    public static readonly HashSet<CarMovement> Active = new HashSet<CarMovement>();
    public Collider Body { get; private set; }

    private void Awake() {
        Body = GetComponent<Collider>();
        rend = GetComponent<Renderer>();
    }

    // Runs on every spawn, including reuse from the pool.
    private void OnEnable() {
        Active.Add(this);
        PickPaint();
    }

    private void OnDisable() {
        Active.Remove(this);
    }
    void Update()
    {
        if (!GameManager.Instance.isGameStarted) return;
        speed = PlayerMovement.Instance.movementSpeed / 5f;
        //transform.Translate(new Vector3(speed, 0, 0) * Time.deltaTime);
        transform.parent.Translate(new Vector3(0, 0, -speed) * Time.deltaTime);
    }

    // Pick a random paint colour.
    // Swaps in the shared material assets: reading rend.materials (as before) made a private copy of
    // all of the car's materials, which leaked and stopped cars sharing a draw call.
    private void PickPaint() {
        if (rend == null || possibleMaterials == null || possibleMaterials.Length == 0) return;

        Material[] mats = rend.sharedMaterials; // a new array; the material assets themselves are untouched
        if (mats.Length == 0) return;
        mats[0] = possibleMaterials[Random.Range(0, possibleMaterials.Length)];
        rend.sharedMaterials = mats;
    }

}
