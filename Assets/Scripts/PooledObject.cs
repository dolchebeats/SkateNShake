using UnityEngine;

// Added by PrefabPool to each copy it makes: remembers which prefab it came from and how every
// part of it looked when it was made.
public class PooledObject : MonoBehaviour {
    public GameObject Prefab { get; set; }

    private struct Pose {
        public Transform transform;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 scale;
        public bool active;
    }

    private Pose[] poses;
    private Rigidbody[] bodies;

    public void Capture() {
        var all = GetComponentsInChildren<Transform>(true);
        poses = new Pose[all.Length];
        for (int i = 0; i < all.Length; i++) {
            Transform t = all[i];
            poses[i] = new Pose {
                transform = t,
                position = t.localPosition,
                rotation = t.localRotation,
                scale = t.localScale,
                active = t.gameObject.activeSelf,
            };
        }
        bodies = GetComponentsInChildren<Rigidbody>(true);
    }

    public void Restore() {
        if (poses == null) return;
        foreach (var p in poses) {
            if (p.transform == null) continue; // something destroyed that part during play
            p.transform.localPosition = p.position;
            p.transform.localRotation = p.rotation;
            p.transform.localScale = p.scale;
            if (p.transform == transform) continue; // the pool switches the copy itself on and off
            if (p.transform.gameObject.activeSelf != p.active) p.transform.gameObject.SetActive(p.active);
        }
    }

    public void StopBodies() {
        if (bodies == null) return;
        foreach (var rb in bodies) {
            if (rb == null || rb.isKinematic) continue;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }
}
