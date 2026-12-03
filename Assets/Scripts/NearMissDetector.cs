using UnityEngine;

// Awards a "Close Call" for passing close to a vehicle without touching it.
public class NearMissDetector : MonoBehaviour {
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
