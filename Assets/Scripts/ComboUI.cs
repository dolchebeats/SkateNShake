using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// On-screen combo: the moves so far ("Kickflip + 50-50") and the pending points ("35 x 2").
// When the combo lands it shows the payout, when it's lost it shows the reason, then fades out.
public class ComboUI : MonoBehaviour {
    [SerializeField] private TMP_Text movesText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private int maxMovesShown = 5;
    [SerializeField] private float resultHoldTime = 1f;
    [SerializeField] private float fadeTime = 0.4f;
    [SerializeField] private Color pendingColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private Color bankedColor = new Color(0.45f, 1f, 0.45f);
    [SerializeField] private Color lostColor = new Color(1f, 0.3f, 0.3f);

    public TMP_Text MovesText => movesText;
    public TMP_Text ScoreText => scoreText;
    public CanvasGroup Group => group;

    private ComboManager subscribed;
    private Coroutine fadeRoutine;

    private void OnEnable() {
        group.alpha = 0f;
        subscribed = ComboManager.Instance;
        if (subscribed == null) return;
        subscribed.OnChanged += HandleChanged;
        subscribed.OnBanked += HandleBanked;
        subscribed.OnLost += HandleLost;
        if (subscribed.State.IsActive) HandleChanged(subscribed.State);
    }

    private void OnDisable() {
        if (subscribed != null) {
            subscribed.OnChanged -= HandleChanged;
            subscribed.OnBanked -= HandleBanked;
            subscribed.OnLost -= HandleLost;
            subscribed = null;
        }
        fadeRoutine = null;
    }

    private void HandleChanged(ComboState state) {
        StopFade();
        group.alpha = 1f;
        movesText.text = FormatMoves(state.Moves, maxMovesShown);
        scoreText.text = state.BaseScore + " x " + state.Multiplier;
        scoreText.color = pendingColor;
    }

    private void HandleBanked(int payout) {
        ShowResult("+" + payout, bankedColor);
    }

    private void HandleLost(string reason) {
        ShowResult(reason, lostColor);
    }

    private void ShowResult(string text, Color color) {
        StopFade();
        group.alpha = 1f;
        scoreText.text = text;
        scoreText.color = color;
        if (isActiveAndEnabled) fadeRoutine = StartCoroutine(FadeOut());
    }

    private void StopFade() {
        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = null;
    }

    private IEnumerator FadeOut() {
        yield return new WaitForSeconds(resultHoldTime);
        for (float t = 0f; t < fadeTime; t += Time.deltaTime) {
            group.alpha = 1f - t / fadeTime;
            yield return null;
        }
        group.alpha = 0f;
        fadeRoutine = null;
    }

    // Long combos only show their latest moves so the line stays readable.
    public static string FormatMoves(IReadOnlyList<string> moves, int maxShown) {
        if (moves.Count <= maxShown) return string.Join(" + ", moves);
        var latest = new List<string>();
        for (int i = moves.Count - maxShown; i < moves.Count; i++) latest.Add(moves[i]);
        return "... + " + string.Join(" + ", latest);
    }
}
