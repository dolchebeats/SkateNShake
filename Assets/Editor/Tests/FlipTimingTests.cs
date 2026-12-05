using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// The four flips finish their flip (X rotation) as fast as a shuv finishes its spin, while the
// rest of the board movement (Z tilt) keeps its original timing.
public class FlipTimingTests {
    private const float ShuvCatch = 29f / 60f; // Pop Shuv's spin ends on frame 29 (0.483 s)

    private static readonly string[] Flips = { "Kickflip", "Heelflip", "Nollie Flip", "Nollie Heel" };

    private static AnimationCurve Curve(string clipName, string property) {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/" + clipName + ".anim");
        Assert.IsNotNull(clip, clipName);
        var binding = EditorCurveBinding.FloatCurve("", typeof(Transform), property);
        var curve = AnimationUtility.GetEditorCurve(clip, binding);
        Assert.IsNotNull(curve, clipName + " " + property);
        return curve;
    }

    [Test]
    public void FlipRotation_IsDoneByTheShuvCatchTime([ValueSource(nameof(Flips))] string flip) {
        var x = Curve(flip, "localEulerAnglesRaw.x");
        Assert.AreEqual(360f, Mathf.Abs(x.Evaluate(ShuvCatch)), 0.01f, "the board should be fully flipped at 0.483 s");
        Assert.Less(Mathf.Abs(x.Evaluate(ShuvCatch - 0.05f)), 360f, "and still flipping just before");
    }

    [Test]
    public void TiltTiming_IsUnchanged([ValueSource(nameof(Flips))] string flip) {
        // Z keys as authored: the pop tilt and the landing lean stay where they were.
        float[] expected = flip.StartsWith("Nollie")
            ? new[] { 0f, 0.150f, 0.317f, 0.500f, 1.100f, 1.250f }
            : new[] { 0f, 0.150f, 0.317f, 0.500f, 0.683f, 0.817f, 1.100f, 1.250f };
        var keys = Curve(flip, "localEulerAnglesRaw.z").keys;
        Assert.AreEqual(expected.Length, keys.Length);
        for (int i = 0; i < keys.Length; i++) Assert.AreEqual(expected[i], keys[i].time, 0.002f);
    }

    [Test]
    public void FlipStates_PlayAtNormalSpeed([ValueSource(nameof(Flips))] string flip) {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animation/Skateboard.controller");
        foreach (var cs in ctrl.layers[0].stateMachine.states)
            if (cs.state.name == flip) { Assert.AreEqual(1f, cs.state.speed, 1e-4f); return; }
        Assert.Fail("no state " + flip);
    }
}
