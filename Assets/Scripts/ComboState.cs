using System.Collections.Generic;

// The moves of the combo in progress. Points are only "pending" here: ComboManager adds the
// payout to the score when the rider lands, and throws it away on a crash or a bail.
public class ComboState {
    private readonly List<string> moves = new();

    public IReadOnlyList<string> Moves => moves;
    public int BaseScore { get; private set; }
    public int TrickCount { get; private set; }      // moves that count as tricks for the stats (not close calls)
    public int Multiplier => moves.Count;             // x1, x2, x3 ... one per move
    public int Payout => BaseScore * Multiplier;
    public bool IsActive => moves.Count > 0;

    public void Add(string name, int score, bool isTrick) {
        moves.Add(name);
        BaseScore += score;
        if (isTrick) TrickCount++;
    }

    public void Clear() {
        moves.Clear();
        BaseScore = 0;
        TrickCount = 0;
    }
}
