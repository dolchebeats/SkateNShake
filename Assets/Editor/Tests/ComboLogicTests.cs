using NUnit.Framework;
using UnityEngine;

// EditMode tests for the pure logic behind combos, air tricks and close calls.
public class ComboLogicTests {
    [Test]
    public void Payout_IsBaseTimesMoveCount() {
        var combo = new ComboState();
        combo.Add("Kickflip", 20, true);
        combo.Add("50-50", 15, true);
        combo.Add("Close Call", 10, false);

        Assert.AreEqual(45, combo.BaseScore);
        Assert.AreEqual(3, combo.Multiplier);
        Assert.AreEqual(135, combo.Payout);
        Assert.IsTrue(combo.IsActive);
        CollectionAssert.AreEqual(new[] { "Kickflip", "50-50", "Close Call" }, combo.Moves);
    }

    [Test]
    public void Clear_ResetsEverything() {
        var combo = new ComboState();
        combo.Add("Ollie", 10, true);
        combo.Clear();

        Assert.IsFalse(combo.IsActive);
        Assert.AreEqual(0, combo.BaseScore);
        Assert.AreEqual(0, combo.Multiplier);
        Assert.AreEqual(0, combo.Payout);
        Assert.AreEqual(0, combo.TrickCount);
        Assert.AreEqual(0, combo.Moves.Count);
    }

    [Test]
    public void TrickCount_ExcludesCloseCalls() {
        var combo = new ComboState();
        combo.Add("Ollie", 10, true);
        combo.Add("Close Call", 10, false);
        combo.Add("Manual", 10, true);

        Assert.AreEqual(2, combo.TrickCount);
        Assert.AreEqual(3, combo.Multiplier);
    }

    [Test]
    public void Timer_BusyUntilCatchTimeAtAnimatorSpeed() {
        var timer = new BoardTrickTimer();
        Assert.IsFalse(timer.Busy, "a new timer is idle");

        timer.Start(0.82f);
        timer.Tick(0.5f, 1f);
        Assert.IsTrue(timer.Busy, "0.5 s into a 0.82 s flip");
        timer.Tick(0.33f, 1f);
        Assert.IsFalse(timer.Busy, "0.83 s into a 0.82 s flip");

        timer.Start(0.82f);
        timer.Tick(1.0f, 0.5f);
        Assert.IsTrue(timer.Busy, "1 s at half animator speed is only 0.5 s of clip");
    }

    [Test]
    public void Timer_FinishClearsBusy() {
        var timer = new BoardTrickTimer();
        timer.Start(0.82f);
        timer.Finish();
        Assert.IsFalse(timer.Busy);
    }

    [Test]
    public void ManualNames() {
        Assert.AreEqual("Manual", TrickNames.Manual(nose: false, fakie: false));
        Assert.AreEqual("Nose Manual", TrickNames.Manual(nose: true, fakie: false));
        Assert.AreEqual("Fakie Manual", TrickNames.Manual(nose: false, fakie: true));
        Assert.AreEqual("Switch Manual", TrickNames.Manual(nose: true, fakie: true));
    }

    [Test]
    public void LateName_PrefixesLate() {
        Assert.AreEqual("Late Kickflip", TrickNames.Late("Kickflip"));
        Assert.AreEqual("Late Switch Kickflip", TrickNames.Late("Switch Kickflip"));
    }

    [Test]
    public void FormatMoves_JoinsWithPlus() {
        Assert.AreEqual("Kickflip + 50-50", ComboUI.FormatMoves(new[] { "Kickflip", "50-50" }, 6));
    }

    [Test]
    public void FormatMoves_KeepsOnlyTheLatestMoves() {
        var moves = new[] { "Ollie", "50-50", "Kickflip", "Manual" };
        Assert.AreEqual("... + Kickflip + Manual", ComboUI.FormatMoves(moves, 2));
    }

    [Test]
    public void Gap_SideBySide_IsHorizontalDistance() {
        var player = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(1f, 2f, 1f));   // x -0.5..0.5
        var car = new Bounds(new Vector3(2.3f, 1f, 0f), new Vector3(3f, 1.5f, 6f));  // x 0.8..3.8
        Assert.AreEqual(0.3f, NearMissDetector.Gap(player, car), 1e-4f);
    }

    [Test]
    public void Gap_Overlapping_IsNotPositive() {
        var player = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(1f, 2f, 1f));
        var car = new Bounds(new Vector3(1.5f, 1f, 0f), new Vector3(3f, 1.5f, 6f));  // x 0..3 overlaps
        Assert.LessOrEqual(NearMissDetector.Gap(player, car), 0f);
    }

    [Test]
    public void Gap_AboveVehicle_IsVerticalDistance() {
        var car = new Bounds(new Vector3(0f, 1f, 0f), new Vector3(3f, 2f, 6f));      // top at y 2
        var player = new Bounds(new Vector3(0f, 3.4f, 0f), new Vector3(1f, 2f, 1f)); // bottom at y 2.4
        Assert.AreEqual(0.4f, NearMissDetector.Gap(player, car), 1e-4f);
    }
}
