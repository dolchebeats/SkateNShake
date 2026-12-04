using NUnit.Framework;
using UnityEngine;

// EditMode tests for PrefabPool: reusing spawned plots and obstacles instead of destroying them.
public class PrefabPoolTests {
    private GameObject root;
    private GameObject prefabA;
    private GameObject prefabB;
    private PrefabPool pool;
    private readonly System.Collections.Generic.List<GameObject> made = new System.Collections.Generic.List<GameObject>();

    [SetUp]
    public void SetUp() {
        root = new GameObject("PoolTestRoot");
        prefabA = MakePrefab("A");
        prefabB = MakePrefab("B");
        pool = new PrefabPool(root.transform, maxPerPrefab: 2);
    }

    [TearDown]
    public void TearDown() {
        // Only what this test made: EditMode tests run inside the open scene.
        foreach (var go in made) if (go != null) Object.DestroyImmediate(go);
        made.Clear();
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(prefabA);
        Object.DestroyImmediate(prefabB);
    }

    private GameObject Get(GameObject prefab, Vector3 pos, Quaternion rot) {
        var go = pool.Get(prefab, pos, rot);
        made.Add(go);
        return go;
    }

    // A stand-in prefab: a root with one child that gameplay can move or hide (like a coin or a cone).
    private static GameObject MakePrefab(string name) {
        var go = new GameObject(name);
        var child = new GameObject("Child");
        child.transform.SetParent(go.transform, false);
        child.transform.localPosition = new Vector3(1f, 2f, 3f);
        return go;
    }

    [Test]
    public void Get_ReturnsActiveInstanceAtThePose() {
        var rot = Quaternion.Euler(0f, 180f, 0f);
        var obj = Get(prefabA, new Vector3(0f, 0f, 56f), rot);

        Assert.AreNotSame(prefabA, obj);
        Assert.IsTrue(obj.activeInHierarchy);
        Assert.IsNull(obj.transform.parent);
        Assert.AreEqual(new Vector3(0f, 0f, 56f), obj.transform.position);
        Assert.That(Quaternion.Angle(rot, obj.transform.rotation), Is.LessThan(0.01f));
    }

    [Test]
    public void Release_ParksTheInstanceOutOfTheWorld() {
        var obj = Get(prefabA, Vector3.zero, Quaternion.identity);
        pool.Release(obj);

        Assert.IsFalse(obj.activeInHierarchy);
        Assert.AreEqual(1, pool.CountInactive(prefabA));
    }

    // Only moving a live copy under the inactive holder left its renderers drawing in the
    // Editor; the copy has to be switched off itself.
    [Test]
    public void Release_SwitchesTheCopyItselfOff() {
        var obj = Get(prefabA, Vector3.zero, Quaternion.identity);
        pool.Release(obj);

        Assert.IsFalse(obj.activeSelf);
    }

    [Test]
    public void ReleaseThenGet_ReusesTheSameInstance() {
        var first = Get(prefabA, Vector3.zero, Quaternion.identity);
        pool.Release(first);
        var second = Get(prefabA, new Vector3(0f, 0f, 14f), Quaternion.identity);

        Assert.AreSame(first, second);
        Assert.IsTrue(second.activeInHierarchy);
        Assert.AreEqual(new Vector3(0f, 0f, 14f), second.transform.position);
        Assert.AreEqual(0, pool.CountInactive(prefabA));
    }

    [Test]
    public void DifferentPrefabs_DoNotShareInstances() {
        var a = Get(prefabA, Vector3.zero, Quaternion.identity);
        pool.Release(a);
        var b = Get(prefabB, Vector3.zero, Quaternion.identity);

        Assert.AreNotSame(a, b);
        Assert.AreEqual("B(Clone)", b.name);
        Assert.AreEqual(1, pool.CountInactive(prefabA));
    }

    [Test]
    public void Reuse_PutsMovedAndHiddenChildrenBack() {
        var obj = Get(prefabA, Vector3.zero, Quaternion.identity);
        var child = obj.transform.Find("Child");
        // During play a cone gets knocked over and a coin gets collected (hidden).
        child.localPosition = new Vector3(5f, -1f, 0f);
        child.localRotation = Quaternion.Euler(90f, 0f, 0f);
        child.localScale = Vector3.one * 3f;
        child.gameObject.SetActive(false);

        pool.Release(obj);
        var again = Get(prefabA, Vector3.zero, Quaternion.identity);

        Assert.AreSame(obj, again);
        Assert.AreEqual(new Vector3(1f, 2f, 3f), child.localPosition);
        Assert.That(Quaternion.Angle(Quaternion.identity, child.localRotation), Is.LessThan(0.01f));
        Assert.AreEqual(Vector3.one, child.localScale);
        Assert.IsTrue(child.gameObject.activeSelf);
    }

    [Test]
    public void ReleasingMoreThanTheCap_DestroysTheExtras() {
        var objs = new[] {
            Get(prefabA, Vector3.zero, Quaternion.identity),
            Get(prefabA, Vector3.zero, Quaternion.identity),
            Get(prefabA, Vector3.zero, Quaternion.identity),
        };
        foreach (var o in objs) pool.Release(o);

        Assert.AreEqual(2, pool.CountInactive(prefabA));
        Assert.IsTrue(objs[2] == null, "the third instance should have been destroyed");
    }

    [Test]
    public void Release_OfAnObjectNotFromThePool_DestroysIt() {
        var stray = new GameObject("Stray");
        made.Add(stray);
        pool.Release(stray);

        Assert.IsTrue(stray == null);
    }
}
