using System;
using UnityEngine;

// A saved copy of a material's settings that can be put back exactly. Reading a colour with
// GetColor and writing it back with SetColor is not exact in a Linear project (it rounds a little
// on the way through), so the copy is kept as a whole Material and copied back in one go.
public sealed class MaterialSnapshot : IDisposable {
    private readonly Material target;
    private Material saved;

    private MaterialSnapshot(Material target) {
        this.target = target;
        saved = new Material(target) { hideFlags = HideFlags.HideAndDontSave };
    }

    public static MaterialSnapshot Take(Material target) => new MaterialSnapshot(target);

    public void Restore() {
        if (target != null && saved != null) target.CopyPropertiesFromMaterial(saved);
    }

    public void Dispose() {
        if (saved == null) return;
        if (Application.isPlaying) UnityEngine.Object.Destroy(saved);
        else UnityEngine.Object.DestroyImmediate(saved);
        saved = null;
    }
}
