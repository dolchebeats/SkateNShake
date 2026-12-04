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

    // The trick no longer matters (e.g. a rail caught the board).
    public void Finish() {
        progress = catchTime;
    }
}
