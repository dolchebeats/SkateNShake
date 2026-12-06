using NUnit.Framework;
using UnityEngine;

// Total time played drives the sun, so it carries on between rounds, and shows up in Stats.
public class TimePlayedTests {
    private const float Period = 240f; // one full turn every 4 minutes

    [Test] public void Sun_WithNoTimePlayed_StartsWhereItAlwaysDid() => Assert.AreEqual(90f, SunClock.Angle(0, Period), 1e-4f);
    [Test] public void Sun_AfterAQuarterTurnOfPlay_HasMovedNinetyDegrees() => Assert.AreEqual(180f, SunClock.Angle(60, Period), 1e-4f);
    [Test] public void Sun_AfterAFullTurn_IsBackToTheStart() => Assert.AreEqual(90f, SunClock.Angle(240, Period), 1e-4f);
    [Test] public void Sun_StaysInZeroTo360() => Assert.AreEqual(30f, SunClock.Angle(200, Period), 1e-4f); // 90 + 300 = 390 -> 30

    [Test]
    public void Sun_AfterMonthsOfPlay_IsStillPrecise() {
        // 10 million seconds is ~116 days. 1e7 s = 41666 turns + 240 deg; +90 start +90 for 60 s more = 420 -> 60.
        Assert.AreEqual(60f, SunClock.Angle(1e7 + 60, Period), 1e-3f);
    }

    [Test]
    public void TimePlayed_KeepsCountingInTinySteps_AfterMonthsOfPlay() {
        var save = new SaveData { timePlayed = 1e7 };
        for (int i = 0; i < 60; i++) save.timePlayed += 1.0 / 60.0; // one second of frames
        Assert.AreEqual(1e7 + 1, save.timePlayed, 1e-6);
    }

    [Test]
    public void TimePlayed_SurvivesSavingAndLoading() {
        var json = JsonUtility.ToJson(new SaveData { timePlayed = 12345.678 });
        Assert.AreEqual(12345.678, JsonUtility.FromJson<SaveData>(json).timePlayed, 1e-9);
    }

    [Test]
    public void TimePlayed_FromAnOlderSave_StartsAtZero() {
        var old = JsonUtility.FromJson<SaveData>("{\"coins\":5,\"highScore\":100}");
        Assert.AreEqual(0.0, old.timePlayed);
    }

    [Test] public void Format_UnderAMinute_ShowsSeconds() => Assert.AreEqual("45s", SunClock.Format(45.9));
    [Test] public void Format_UnderAnHour_ShowsMinutesAndSeconds() => Assert.AreEqual("12m 05s", SunClock.Format(725));
    [Test] public void Format_AnHourOrMore_ShowsHoursAndMinutes() => Assert.AreEqual("3h 07m", SunClock.Format(3 * 3600 + 7 * 60 + 59));
    [Test] public void Format_Nothing_ShowsZeroSeconds() => Assert.AreEqual("0s", SunClock.Format(0));
}
