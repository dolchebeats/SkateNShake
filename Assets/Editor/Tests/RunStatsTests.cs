using NUnit.Framework;

// What a finished run adds to the save. Moved out of GameManager.PlayerDeath so it can be tested.
public class RunStatsTests {
    private static RunResult Run(int score = 0, int distance = 0, int coins = 0, int tricks = 0) =>
        new RunResult(score, distance, coins, tricks, null);

    [Test]
    public void Coins_AddToWalletAndTotalWealth() {
        var save = new SaveData { coins = 10, totalWealth = 50 };
        RunStats.Apply(save, Run(coins: 7));
        Assert.AreEqual(17, save.coins);
        Assert.AreEqual(57, save.totalWealth);
    }

    [Test]
    public void Distance_AddsToTotal_AndOnlyReplacesLongestWhenBeaten() {
        var save = new SaveData { longestDistance = 100, totalDistance = 1000 };
        RunStats.Apply(save, Run(distance: 60));
        Assert.AreEqual(100, save.longestDistance);
        Assert.AreEqual(1060, save.totalDistance);

        RunStats.Apply(save, Run(distance: 150));
        Assert.AreEqual(150, save.longestDistance);
    }

    [Test]
    public void HighScore_OnlyChangesWhenBeaten_AndSaysSo() {
        var save = new SaveData { highScore = 500 };
        Assert.IsFalse(RunStats.Apply(save, Run(score: 400)));
        Assert.AreEqual(500, save.highScore);
        Assert.IsTrue(RunStats.Apply(save, Run(score: 600)));
        Assert.AreEqual(600, save.highScore);
    }

    [Test]
    public void Score_AddsToTotalAndTricksToTricksDone() {
        var save = new SaveData { totalScore = 1000, tricksDone = 20 };
        RunStats.Apply(save, Run(score: 250, tricks: 4));
        Assert.AreEqual(1250, save.totalScore);
        Assert.AreEqual(24, save.tricksDone);
    }

    [Test]
    public void LevelScore_BelowTheBar_DoesNotLevelUp() {
        var save = new SaveData { level = 2, levelScore = 1000 };
        RunStats.Apply(save, Run(score: 999)); // level 2 needs 2000
        Assert.AreEqual(2, save.level);
        Assert.AreEqual(1999, save.levelScore);
        Assert.IsFalse(save.newLevel);
    }

    [Test]
    public void LevelScore_CanClimbSeveralLevelsInOneRun() {
        var save = new SaveData { level = 1, levelScore = 0 };
        RunStats.Apply(save, Run(score: 3500)); // 1000 for level 1, 2000 for level 2, 500 left over
        Assert.AreEqual(3, save.level);
        Assert.AreEqual(500, save.levelScore);
        Assert.IsTrue(save.newLevel);
    }

    [Test]
    public void Reason_IsCarriedForTheGameOverScreen() {
        Assert.AreEqual("BAILED!", new RunResult(1, 2, 3, 4, "BAILED!").Reason);
    }
}
