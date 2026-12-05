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
