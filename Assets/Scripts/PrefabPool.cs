using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Reuses spawned plots and obstacles instead of creating and destroying a new copy for every
// road segment, which made the garbage collector stutter on phones.
//
// A released object is parked under an inactive holder. When it comes back out, every part of it
// is put back the way the prefab had it (position, rotation, scale, shown or hidden), so knocked-over
// cones and collected coins don't carry over into the next spawn.
public class PrefabPool {
    private readonly Transform holder;
    private readonly int maxPerPrefab;
    private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();

    // parent: where the inactive holder goes. maxPerPrefab: parked copies kept per prefab; extras are destroyed.
    public PrefabPool(Transform parent, int maxPerPrefab = 8) {
        var go = new GameObject("Pool");
        go.SetActive(false); // anything under it is out of the world, and new copies made under it don't wake up yet
        go.transform.SetParent(parent, false);
        holder = go.transform;
        this.maxPerPrefab = maxPerPrefab;
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation) {
        if (!pools.TryGetValue(prefab, out var pool)) {
            pool = new ObjectPool<GameObject>(
                createFunc: () => Create(prefab),
                actionOnRelease: Park,
                actionOnDestroy: DestroyObject,
                collectionCheck: true,
                defaultCapacity: 4,
                maxSize: maxPerPrefab);
            pools[prefab] = pool;
        }

        GameObject obj = pool.Get();
        // Place it while still under the inactive holder, then take it out: its scripts wake up
        // (Awake/OnEnable) already at the right spot.
        obj.transform.SetPositionAndRotation(position, rotation);
        obj.transform.SetParent(null, true);
        return obj;
    }

    public void Release(GameObject obj) {
        if (obj == null) return;
        var pooled = obj.GetComponent<PooledObject>();
        if (pooled == null || pooled.Prefab == null || !pools.TryGetValue(pooled.Prefab, out var pool)) {
            DestroyObject(obj); // not ours: get rid of it like before
            return;
        }
        pool.Release(obj);
    }

    public int CountInactive(GameObject prefab) {
        return pools.TryGetValue(prefab, out var pool) ? pool.CountInactive : 0;
    }

    private GameObject Create(GameObject prefab) {
        // Made under the inactive holder so the snapshot is taken before any of its scripts run.
        GameObject obj = Object.Instantiate(prefab, holder);
        obj.name = prefab.name + "(Clone)";
        var pooled = obj.AddComponent<PooledObject>();
        pooled.Prefab = prefab;
        pooled.Capture();
        return obj;
    }

    private void Park(GameObject obj) {
        var pooled = obj.GetComponent<PooledObject>();
        pooled.StopBodies(); // while still awake, so nothing keeps its speed into the next spawn
        obj.transform.SetParent(holder, false);
        pooled.Restore();
    }

    private static void DestroyObject(GameObject obj) {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj); // EditMode tests
    }
}
