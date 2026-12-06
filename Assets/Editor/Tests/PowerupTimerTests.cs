using NUnit.Framework;

// The radial timer on a powerup icon: how much of the icon is shaded as time passes.
public class PowerupTimerTests {
    [Test] public void JustPickedUp_NothingIsShaded() => Assert.AreEqual(0f, PowerupTimer.Shaded(0f, 15f), 1e-5f);
    [Test] public void Halfway_HalfIsShaded() => Assert.AreEqual(0.5f, PowerupTimer.Shaded(7.5f, 15f), 1e-5f);
    [Test] public void StopwatchDuration_ScalesTheSame() => Assert.AreEqual(0.2f, PowerupTimer.Shaded(1.5f, 7.5f), 1e-5f);
    [Test] public void AtTheEnd_AllIsShaded() => Assert.AreEqual(1f, PowerupTimer.Shaded(15f, 15f), 1e-5f);
    [Test] public void PastTheEnd_StaysFullyShaded() => Assert.AreEqual(1f, PowerupTimer.Shaded(20f, 15f), 1e-5f);
    [Test] public void NoDuration_IsFullyShaded() => Assert.AreEqual(1f, PowerupTimer.Shaded(0f, 0f), 1e-5f);
}
