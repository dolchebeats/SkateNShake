// How a landing went, from how much of the board's trick was done when the wheels touched down.
public enum LandingGrade {
    Clean,   // done (or near enough): the trick counts
    Stumble, // nearly done: the trick doesn't count and the rider wobbles, but stays up
    Bail,    // nowhere near done: the combo is lost and the run ends
}

// Follows how far the skateboard animation has got through the current trick, so we know whether
// the board has been caught (flip finished) yet. Landing before that is a bail.
// It advances at the board Animator's speed, so Jump Boost slow-motion and pausing are handled.
public class BoardTrickTimer {
    private float progress;
    private float catchTime;

    // True while the board is still flipping: another trick can't start and landing bails.
    public bool Busy => progress < catchTime;

    // catchTime: seconds into the skateboard clip (at speed 1) when the flip is finished.
    public void Start(float catchTime) {
        this.catchTime = catchTime;
        progress = 0f;
    }

    public void Tick(float deltaTime, float animatorSpeed) {
        if (Busy) progress += deltaTime * animatorSpeed;
    }

    // cleanAt / stumbleAt: fractions of the catch time. Landing at cleanAt or later counts as done,
    // from stumbleAt up to cleanAt is a stumble, anything earlier is a bail.
    public LandingGrade Grade(float cleanAt, float stumbleAt) {
        if (!Busy || catchTime <= 0f) return LandingGrade.Clean;
        float done = progress / catchTime;
        if (done >= cleanAt) return LandingGrade.Clean;
        if (done >= stumbleAt) return LandingGrade.Stumble;
        return LandingGrade.Bail;
    }

    // The trick no longer matters (e.g. a rail caught the board).
    public void Finish() {
        progress = catchTime;
    }
}
