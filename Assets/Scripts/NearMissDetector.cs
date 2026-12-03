using System.Collections.Generic;
using UnityEngine;

// Awards a "Close Call" for passing close to a vehicle without touching it. It joins the combo
// like a trick, so it pays out with the next landing (or straight away when on the ground).
public class NearMissDetector : MonoBehaviour {
    [Tooltip("Largest gap between the rider's and the vehicle's colliders that still counts as a close call (m).")]
    [SerializeField] private float closeCallDistance = 0.5f;
    [SerializeField] private int closeCallScore = 10;
    [SerializeField] private Collider playerCollider;

    private class Pass {
        public float minGap = float.MaxValue;
        public bool touched;
    }

    private readonly Dictionary<CarMovement, Pass> passes = new Dictionary<CarMovement, Pass>();
    private readonly List<CarMovement> toForget = new List<CarMovement>();

    private void Awake() {
        if (playerCollider == null) playerCollider = GetComponent<Collider>();
    }

    private void LateUpdate() {
        var gm = GameManager.Instance;
        if (!gm.isGameStarted || !gm.isAlive) return;

        Bounds rider = playerCollider.bounds;
        GameObject grindSurface = PlayerMovement.Instance.CurrentGrindSurface;

        foreach (var car in CarMovement.Active) {
            if (car.Body == null) continue;
            Bounds body = car.Body.bounds;

            if (body.min.z <= rider.max.z && body.max.z >= rider.min.z) {
                // Alongside, above or below the vehicle: remember the closest it got.
                if (!passes.TryGetValue(car, out var pass)) passes[car] = pass = new Pass();
                float gap = Gap(rider, body);
                if (gap < pass.minGap) pass.minGap = gap;
                bool grindingOnIt = grindSurface != null && grindSurface.transform.IsChildOf(car.transform);
                if (gap <= 0f || grindingOnIt) pass.touched = true;
            }
            else if (body.max.z < rider.min.z && passes.TryGetValue(car, out var done)) {
                // Fully behind the rider: the pass is over.
                if (!done.touched && done.minGap <= closeCallDistance)
                    ComboManager.Instance.Add("Close Call", closeCallScore, isTrick: false);
                toForget.Add(car);
            }
        }

        // Forget finished passes and vehicles that were destroyed.
        foreach (var car in passes.Keys) if (car == null || !CarMovement.Active.Contains(car)) toForget.Add(car);
        foreach (var car in toForget) passes.Remove(car);
        toForget.Clear();
    }

    // Distance between two boxes across the road (x) and in height (y), ignoring z.
    // Zero or less means they touch or overlap.
    public static float Gap(Bounds player, Bounds vehicle) {
        float gx = Mathf.Max(vehicle.min.x - player.max.x, player.min.x - vehicle.max.x);
        float gy = Mathf.Max(vehicle.min.y - player.max.y, player.min.y - vehicle.max.y);
        if (gx <= 0f && gy <= 0f) return Mathf.Max(gx, gy);
        float px = Mathf.Max(gx, 0f);
        float py = Mathf.Max(gy, 0f);
        return Mathf.Sqrt(px * px + py * py);
    }
}
