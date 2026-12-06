using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// All the game's balance numbers live in one asset, Assets/Resources/GameTuning.asset.
public class GameTuningTests {
    [Test]
    public void Current_IsTheProjectsTuningAsset() {
        var asset = AssetDatabase.LoadAssetAtPath<GameTuning>("Assets/Resources/GameTuning.asset");
        Assert.IsNotNull(asset, "the tuning asset should exist");
        Assert.AreSame(asset, GameTuning.Current);
    }

    // The powerup roll keeps the odds the game had: half coins, an eighth each for the others.
    private static PowerupKind Pick(float roll) => new GameTuning.PowerupSettings().Pick(roll);

    [Test] public void Roll_BottomHalf_IsACoin() { Assert.AreEqual(PowerupKind.Coin, Pick(0f)); Assert.AreEqual(PowerupKind.Coin, Pick(0.499f)); }
    [Test] public void Roll_FromHalf_IsAStopwatch() { Assert.AreEqual(PowerupKind.Stopwatch, Pick(0.5f)); Assert.AreEqual(PowerupKind.Stopwatch, Pick(0.624f)); }
    [Test] public void Roll_ThenJumpBoost() => Assert.AreEqual(PowerupKind.JumpBoost, Pick(0.625f));
    [Test] public void Roll_ThenCoin3x() => Assert.AreEqual(PowerupKind.Coin3x, Pick(0.75f));
    [Test] public void Roll_TopEighth_IsAShield() { Assert.AreEqual(PowerupKind.Shield, Pick(0.875f)); Assert.AreEqual(PowerupKind.Shield, Pick(0.9999f)); }

    [Test]
    public void Roll_FollowsChangedWeights() {
        var odds = new GameTuning.PowerupSettings { coinWeight = 0, stopwatchWeight = 0, jumpBoostWeight = 0, coin3xWeight = 0, shieldWeight = 1 };
        Assert.AreEqual(PowerupKind.Shield, odds.Pick(0f));
    }

    [Test]
    public void Roll_WithAllWeightsZero_FallsBackToACoin() {
        var odds = new GameTuning.PowerupSettings { coinWeight = 0, stopwatchWeight = 0, jumpBoostWeight = 0, coin3xWeight = 0, shieldWeight = 0 };
        Assert.AreEqual(PowerupKind.Coin, odds.Pick(0.7f));
    }

    [Test]
    public void Landing_StumbleLineCannotBeAboveTheCleanLine() {
        var tuning = ScriptableObject.CreateInstance<GameTuning>();
        tuning.landing.cleanLandingAt = 0.7f;
        tuning.landing.stumbleAt = 0.9f;
        tuning.Validate();
        Assert.LessOrEqual(tuning.landing.stumbleAt, tuning.landing.cleanLandingAt);
        Object.DestroyImmediate(tuning);
    }
}
