// How a run ended. Sent with GameManager.PlayerDied to everything that reacts to a crash.
public readonly struct RunResult {
    public readonly int Score;
    public readonly int Distance;
    public readonly int Coins;
    public readonly int Tricks;
    public readonly string Reason; // shown above the score on the game-over screen, e.g. "BAILED!"; null for a crash

    public RunResult(int score, int distance, int coins, int tricks, string reason) {
        Score = score;
        Distance = distance;
        Coins = coins;
        Tricks = tricks;
        Reason = reason;
    }
}

// What a finished run adds to the save.
public static class RunStats {
    // Returns true when the run set a new high score.
    public static bool Apply(SaveData save, RunResult run) {
        save.coins += run.Coins;
        save.totalWealth += run.Coins;

        if (run.Distance > save.longestDistance) save.longestDistance = run.Distance;
        save.totalDistance += run.Distance;

        bool newHighScore = run.Score > save.highScore;
        if (newHighScore) save.highScore = run.Score;

        // Each level needs 1000 x its number; a big run can climb several at once.
        save.levelScore += run.Score;
        while (save.levelScore >= 1000 * save.level) {
            save.levelScore -= 1000 * save.level;
            save.level++;
            save.newLevel = true;
        }

        save.totalScore += run.Score;
        save.tricksDone += run.Tricks;
        return newHighScore;
    }
}
