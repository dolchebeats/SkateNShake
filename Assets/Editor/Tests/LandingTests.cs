using NUnit.Framework;

// Landing grades (clean / stumble / bail) and dropping a stumbled trick from the combo.
public class LandingTests {
    private const float CleanAt = 0.95f, StumbleAt = 0.80f;

    // A 0.48 s trick that has had `seconds` of board time when the rider lands.
    private static LandingGrade GradeAfter(float seconds, float catchTime = 0.48f) {
        var timer = new BoardTrickTimer();
        timer.Start(catchTime);
        timer.Tick(seconds, 1f);
        return timer.Grade(CleanAt, StumbleAt);
    }

    [Test] public void Landing_WithTheTrickFinished_IsClean() => Assert.AreEqual(LandingGrade.Clean, GradeAfter(0.60f));
    [Test] public void Landing_At95Percent_CountsAsClean() => Assert.AreEqual(LandingGrade.Clean, GradeAfter(0.48f * 0.95f + 0.0001f));
    [Test] public void Landing_JustUnder95Percent_IsAStumble() => Assert.AreEqual(LandingGrade.Stumble, GradeAfter(0.48f * 0.94f));
    [Test] public void Landing_At80Percent_IsAStumble() => Assert.AreEqual(LandingGrade.Stumble, GradeAfter(0.48f * 0.80f + 0.0001f));
    [Test] public void Landing_Under80Percent_IsABail() => Assert.AreEqual(LandingGrade.Bail, GradeAfter(0.48f * 0.79f));
    [Test] public void Landing_WithNoTrick_IsClean() => Assert.AreEqual(LandingGrade.Clean, new BoardTrickTimer().Grade(CleanAt, StumbleAt));

    [Test]
    public void Landing_AfterTheTrickWasFinishedEarly_IsClean() {
        var timer = new BoardTrickTimer();
        timer.Start(0.48f);
        timer.Finish(); // e.g. a rail caught the board
        Assert.AreEqual(LandingGrade.Clean, timer.Grade(CleanAt, StumbleAt));
    }

    // Stumble steering: all forced at the start, all the player's at the end, a straight mix between.
    [Test] public void StumbleSteer_AtTheStart_IsAllForced() => Assert.AreEqual(1f, StumbleSteering.Blend(0f, 0.25f, 1f, -1f), 1e-5f);
    [Test] public void StumbleSteer_Halfway_MixesEvenly() => Assert.AreEqual(0f, StumbleSteering.Blend(0.125f, 0.25f, 1f, -1f), 1e-5f);
    [Test] public void StumbleSteer_ThreeQuarters_IsMostlyThePlayers() => Assert.AreEqual(-0.5f, StumbleSteering.Blend(0.1875f, 0.25f, 1f, -1f), 1e-5f);
    [Test] public void StumbleSteer_AtTheEnd_IsAllThePlayers() => Assert.AreEqual(-1f, StumbleSteering.Blend(0.25f, 0.25f, 1f, -1f), 1e-5f);
    [Test] public void StumbleSteer_AfterTheEnd_StaysThePlayers() => Assert.AreEqual(0.3f, StumbleSteering.Blend(1f, 0.25f, 1f, 0.3f), 1e-5f);

    [Test]
    public void RemoveAt_DropsTheMoveAndItsPoints() {
        var combo = new ComboState();
        combo.Add("50-50", 15, true);
        combo.Add("Close Call", 10, false);
        combo.Add("Late Kickflip", 20, true);

        combo.RemoveAt(2);

        CollectionAssert.AreEqual(new[] { "50-50", "Close Call" }, combo.Moves);
        Assert.AreEqual(25, combo.BaseScore);
        Assert.AreEqual(1, combo.TrickCount);
        Assert.AreEqual(50, combo.Payout); // (15 + 10) x 2
    }

    [Test]
    public void RemoveAt_OfACloseCall_KeepsTheTrickCount() {
        var combo = new ComboState();
        combo.Add("Kickflip", 20, true);
        combo.Add("Close Call", 10, false);

        combo.RemoveAt(1);

        Assert.AreEqual(1, combo.TrickCount);
        Assert.AreEqual(20, combo.BaseScore);
    }

    [Test]
    public void RemoveAt_OfTheOnlyMove_EmptiesTheCombo() {
        var combo = new ComboState();
        combo.Add("Kickflip", 20, true);

        combo.RemoveAt(0);

        Assert.IsFalse(combo.IsActive);
        Assert.AreEqual(0, combo.Payout);
    }
}
