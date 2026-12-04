using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Reuses spawned plots and obstacles instead of creating and destroying a new copy for every
// road segment, which made the garbage collector stutter on phones.
//
// A released object is switched off and parked under an inactive holder. (Switching it off matters:
// only moving a live object under the inactive holder left its renderers drawing.) When it comes back out, every part of it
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
        // Place it, take it out from under the holder, then switch it on: its scripts wake up
        // (Awake/OnEnable) already at the right spot.
        obj.transform.SetPositionAndRotation(position, rotation);
        obj.transform.SetParent(null, true);
        obj.SetActive(true);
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
        obj.SetActive(false); // parked copies are always switched off themselves
        return obj;
    }

    private void Park(GameObject obj) {
        var pooled = obj.GetComponent<PooledObject>();
        pooled.StopBodies(); // while still awake, so nothing keeps its speed into the next spawn
        obj.SetActive(false);
        obj.transform.SetParent(holder, false);
        pooled.Restore();
    }

    private static void DestroyObject(GameObject obj) {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj); // EditMode tests
    }
}
