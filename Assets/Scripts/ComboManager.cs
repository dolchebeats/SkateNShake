using System;
using UnityEngine;

// Holds the combo in progress. Every trick, grind, manual and close call is added here instead of
// going straight into the score. Bank() pays out (sum of points x number of moves) when the rider
// lands; Lose() throws the combo away on a crash or a bail.
public class ComboManager : MonoBehaviour {
    public static ComboManager Instance { get; private set; }

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(this);
            return;
        }
        Instance = this;
        GameManager.PlayerDied += OnPlayerDied;
    }
    private void OnDestroy() => GameManager.PlayerDied -= OnPlayerDied;

    // A combo still in the air is lost on a crash; its points were never added to the score.
    // (A bail has already lost it with "BAIL!", so this does nothing then.)
    private void OnPlayerDied(RunResult run) => Lose("CRASH!");

    public ComboState State { get; } = new ComboState();

    public event Action<ComboState> OnChanged;
    public event Action<int> OnBanked;     // payout
    public event Action<string> OnLost;    // reason shown on screen, e.g. "BAIL!"

    public void Add(string name, int score, bool isTrick = true) {
        State.Add(name, score, isTrick);
        OnChanged?.Invoke(State);
    }

    public void Bank() {
        if (!State.IsActive) return;
        int payout = State.Payout;
        GameManager.Instance.AddScore(payout);
        // Counted per run and added to the save by RunStats when the player dies. Only landed moves count.
        GameManager.Instance.tricksDone += State.TrickCount;
        State.Clear();
        OnBanked?.Invoke(payout);
    }

    // Take back one move (a trick the rider stumbled on). name guards against the combo having
    // changed since the index was noted. If nothing is left, the combo is lost with `reason`.
    public void Drop(int index, string name, string reason) {
        if (index < 0 || index >= State.Moves.Count || State.Moves[index] != name) return;
        State.RemoveAt(index);
        if (State.IsActive) OnChanged?.Invoke(State);
        else OnLost?.Invoke(reason);
    }

    public void Lose(string reason) {
        if (!State.IsActive) return;
        State.Clear();
        OnLost?.Invoke(reason);
    }
}
