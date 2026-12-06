using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// ShopManager paints the board materials during play and must put them back exactly, or the
// .mat files drift a tiny bit every play session and show up as changed in git.
public class MaterialSnapshotTests {
    private Material mat;

    [SetUp]
    public void SetUp() {
        mat = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Deck.mat"));
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(mat);

    [Test]
    public void Restore_UndoesAColourChange() {
        var before = mat.GetColor("_BaseColor");
        var snap = MaterialSnapshot.Take(mat);
        mat.color = Color.red;
        snap.Restore();
        Assert.AreEqual(before, mat.GetColor("_BaseColor"));
    }

    [Test]
    public void ManyPlaySessions_LeaveTheColourExactlyTheSame() {
        float r = mat.GetColor("_BaseColor").r;
        for (int i = 0; i < 20; i++) {
            var snap = MaterialSnapshot.Take(mat);
            mat.color = Color.red;
            snap.Restore();
            snap.Dispose();
        }
        Assert.AreEqual(r, mat.GetColor("_BaseColor").r, 0f); // exact, not "close enough"
    }

    [Test]
    public void Restore_PutsBackTheTexture() {
        var before = mat.GetTexture("_BaseMap");
        var snap = MaterialSnapshot.Take(mat);
        mat.SetTexture("_BaseMap", Texture2D.redTexture);
        snap.Restore();
        Assert.AreSame(before, mat.GetTexture("_BaseMap"));
    }
}
