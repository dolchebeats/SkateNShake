using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TrickManager : MonoBehaviour {
    public static TrickManager Instance { get; private set; }

    private void Awake() {
        if (Instance != null && Instance != this) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // Several entries may share a name (e.g. "Crooked" has a left and a right animation),
        // so keep every variant and pick one at random when it is performed.
        foreach (var trick in trickDatabase) {
            if (!trickLookup.TryGetValue(trick.name, out var variants)) {
                variants = new List<TrickData>();
                trickLookup[trick.name] = variants;
            }
            variants.Add(trick);
        }
    }

    public TrickData[] trickDatabase; // assign tricks in Inspector
    private Dictionary<string, List<TrickData>> trickLookup = new Dictionary<string, List<TrickData>>();

    private TrickData GetTrick(string name) {
        var variants = trickLookup[name];
        return variants[Random.Range(0, variants.Count)];
    }
    [SerializeField] private List<ComboEntry> comboDatabase = new();
    public string CurrentTrick { get; private set; } = "Jump";
    public string CurrentGrind { get; private set; } = "50-50";
    public string CurrentSpin { get; private set; }

    public int CurrentTrickScore { get; private set; }

    private TrickData lastSwipeTrick;
    private bool lastSwipeTrickWasFakie;
    private float lastSwipeTime;
    private Coroutine swipeFallbackRoutine;

    public bool isFakie = false;

    private readonly Dictionary<Swipe, (string trick, int requiredLevel)> trickTable =
        new()
        {
            { Swipe.Up, ("Ollie", 0) },
            { Swipe.Left, ("Pop Shuv", 3) },
            { Swipe.UpLeft, ("Kickflip", 4) },
            { Swipe.Right, ("Front Shuv", 3) },
            { Swipe.UpRight, ("Heelflip", 5) },
            { Swipe.Down, ("Nollie", 1) },
            { Swipe.DownLeft, ("Nollie Flip", 8) },
            { Swipe.DownRight, ("Nollie Heel", 8) }
        };

    // Grind table now includes weights
    // Format: (trickName, requiredLevel, weight)
    // Required levels match the "NEW TRICK LEARNED" screens in UIManager.ShowLevelReward.
    private readonly List<(string trick, int requiredLevel, int weight)> grindTable =
        new()
        {
            ("50-50", 0, 10),   // Default grind, common + fallback
            ("5-0", 6, 5),
            ("Nosegrind", 7, 5),
            ("Crooked", 9, 4),
            ("Salad", 10, 3),
            ("Suski", 10, 3),
            ("Feeble", 11, 2),
            ("Smith", 11, 2),
            ("Willy", 12, 1),
            ("OverWilly", 12, 1)
        };

    // True while the rider is balancing in a manual (see the manual section below).
    public bool IsManualing { get; private set; }

    private PlayerMovement player;

    private void OnEnable() {
        SwipeManager.OnSwipeDetected += HandleSwipe;
    }

    private void OnDisable() {
        SwipeManager.OnSwipeDetected -= HandleSwipe;
    }

    private void Start() {
        player = GetComponent<PlayerMovement>();
        player.OnLanded += HandleLanded;
    }

    private void OnDestroy() {
        if (player != null) player.OnLanded -= HandleLanded;
    }

    // Where the board is in its current flip. While it's busy, air swipes are ignored (the board
    // would snap from one trick to another) and touching the ground is a bail.
    private readonly BoardTrickTimer boardTimer = new BoardTrickTimer();
    public bool BoardBusy => boardTimer.Busy;

    // Last ollie/nollie swiped in the air: it sets up a manual if the rider lands soon after.
    private float lastAirPopTime = float.NegativeInfinity;
    private bool lastAirPopWasNose;

    [Header("Manuals")]
    [Tooltip("An ollie/nollie swiped this many seconds or less before landing puts the rider into a manual.")]
    [SerializeField] private float manualWindow = 0.5f;
    [Tooltip("How long a manual lasts before the rider drops back onto four wheels and the combo pays out.")]
    [SerializeField] private float manualDuration = 1.5f;
    [SerializeField] private int manualScore = 10;
    [SerializeField] private int noseManualScore = 15;
    private float manualEndTime;

    [Header("Landing")]
    [Tooltip("Landing with at least this much of the board's trick done counts it as landed.")]
    [Range(0f, 1f)] [SerializeField] private float cleanLandingAt = 0.95f;
    [Tooltip("Landing with this much done (up to cleanLandingAt) is a stumble: the trick doesn't count and the rider wobbles sideways, but stays up. Less than this is a bail.")]
    [Range(0f, 1f)] [SerializeField] private float stumbleAt = 0.80f;

    // Where the board's current trick sits in the combo, so a stumble can take out just that move.
    // Takeoff tricks only reach the combo up to 0.4 s later (they wait for a 180 to pair with).
    private bool boardMovePending;
    private int boardMoveIndex = -1;
    private string boardMoveName;

    private void StartBoardTrick(float catchTime) {
        boardTimer.Start(catchTime);
        boardMovePending = true;
        boardMoveIndex = -1;
    }

    // Called right after the board's current trick was added to the combo.
    private void NoteBoardMove() {
        var moves = ComboManager.Instance.State.Moves;
        if (!boardMovePending || moves.Count == 0) return;
        boardMovePending = false;
        boardMoveIndex = moves.Count - 1;
        boardMoveName = moves[boardMoveIndex];
    }

    private void Update() {
        boardTimer.Tick(Time.deltaTime, AnimationManager.Instance.skateAnim.speed);

        if (IsManualing) {
            if (!GameManager.Instance.isAlive || player.IsAirborne) {
                EndManual(); // jumped or rolled off: the combo carries on in the air
            }
            else if (Time.time >= manualEndTime) {
                EndManual();
                ComboManager.Instance.Bank();
            }
        }

        // A combo that ends up on plain ground with nothing left to land (e.g. a close call while
        // rolling) pays out straight away.
        if (ComboManager.Instance.State.IsActive && IsOnPlainGround() && lastSwipeTrick == null)
            ComboManager.Instance.Bank();
    }

    private bool IsOnPlainGround() {
        return GameManager.Instance.isGameStarted && GameManager.Instance.isAlive
            && !player.IsAirborne && !player.isGrinding && !IsManualing && player.isGrounded();
    }

    // The rider touched the ground after being in the air.
    private void HandleLanded() {
        if (!GameManager.Instance.isAlive) return;
        FlushPendingSwipe();
        bool poppedForManual = Time.time - lastAirPopTime <= manualWindow;
        lastAirPopTime = float.NegativeInfinity;
        LandingGrade grade = boardTimer.Grade(cleanLandingAt, stumbleAt);
        if (grade == LandingGrade.Bail) {
            Bail();
            return;
        }
        boardTimer.Finish(); // 95% done counts as done
        AnimationManager.Instance.SnapBoardToIdle();
        if (grade == LandingGrade.Stumble) {
            Stumble();
        }
        else if (poppedForManual) {
            StartManual(lastAirPopWasNose);
            return;
        }
        ComboManager.Instance.Bank(); // whatever is left of the combo still pays out
    }

    // Nearly landed it: that trick doesn't count and the rider wobbles off to one side for a
    // moment, but the run and the rest of the combo carry on.
    private void Stumble() {
        if (boardMoveIndex >= 0) ComboManager.Instance.Drop(boardMoveIndex, boardMoveName, "STUMBLE!");
        boardMoveIndex = -1;
        boardMovePending = false;
        player.Stumble(Random.value < 0.5f ? -1 : 1);
    }

    private void StartManual(bool nose) {
        IsManualing = true;
        manualEndTime = Time.time + manualDuration;
        AnimationManager.Instance.SetManual(true, nose);
        PerformTrick(new TrickData { name = TrickNames.Manual(nose, isFakie), score = nose ? noseManualScore : manualScore });
    }

    private void EndManual() {
        IsManualing = false;
        AnimationManager.Instance.SetManual(false, false);
    }

    // Landed before the board finished flipping: the combo is lost and the run ends.
    // A Shield blocks the crash in GameManager.PlayerDeath, so the run carries on without the combo.
    private void Bail() {
        boardTimer.Finish();
        ComboManager.Instance.Lose("BAIL!");
        GameManager.Instance.deathReason = "BAILED!";
        GameManager.Instance.PlayerDeath();
        if (GameManager.Instance.isAlive) {
            // The Shield saved the run: stop the unfinished flip instead of letting it play out on the ground.
            GameManager.Instance.deathReason = null;
            AnimationManager.Instance.SnapBoardToIdle();
        }
    }

    private string SwipeToTrickName(Swipe swipe) {
        // Tricks above the player's level fall back to an ollie, in the air as on the ground.
        if (trickTable.TryGetValue(swipe, out var trickData) && SaveManager.saveData.level >= trickData.requiredLevel)
            return trickData.trick;
        return "Ollie";
    }

    // A swipe while in the air. Flips and shuvs become "Late" tricks that only move the board.
    // Ollie/nollie don't score: they pop the board and, close to the ground, set up a manual.
    private void HandleAirSwipe(Swipe swipe) {
        string trickName = SwipeToTrickName(swipe);
        TrickData trick = GetTrick(trickName);

        if (trickName == "Ollie" || trickName == "Nollie") {
            lastAirPopTime = Time.time;
            lastAirPopWasNose = trickName == "Nollie";
            if (!boardTimer.Busy) AnimationManager.Instance.PlayBoardTrick(trick.animatorTrigger);
            return;
        }

        if (boardTimer.Busy) return; // still flipping: a new trick would make the board snap
        AnimationManager.Instance.PlayBoardTrick(trick.animatorTrigger);
        StartBoardTrick(trick.catchTime);
        TrickData resolved = ResolveCombo(trick, new TrickData { name = "N/A", score = 0 }, isFakie);
        PerformTrick(new TrickData { name = TrickNames.Late(resolved.name), score = resolved.score });
        NoteBoardMove();
    }

    // A takeoff trick waits up to 0.4 s for a 180 to pair with. If we land first, count it now.
    private void FlushPendingSwipe() {
        if (lastSwipeTrick == null) return;
        if (swipeFallbackRoutine != null) {
            StopCoroutine(swipeFallbackRoutine);
            swipeFallbackRoutine = null;
        }
        PerformTrick(ResolveCombo(lastSwipeTrick, new TrickData { name = "N/A", score = 0 }, lastSwipeTrickWasFakie));
        NoteBoardMove();
        lastSwipeTrick = null;
    }

    // Called by SwipeManager
    private void HandleSwipe(Swipe swipe, Vector2 velocity) {
        if (!GameManager.Instance.isGameStarted||!GameManager.Instance.isAlive) return;
        if (Time.timeScale == 0f) return; // paused: swipes on the pause menu must not queue a jump
        if (player.IsStumbling) return;   // no control for the moment of a stumble
        // Right after a jump the rider is still touching the ground for a frame, so also check
        // IsAirborne: a second swipe then is an air trick, not a second jump impulse.
        bool canTakeOff = player.isGrinding || player.isKicking || (player.isGrounded() && !player.IsAirborne);
        if (!canTakeOff) {
            HandleAirSwipe(swipe);
            return;
        }

        CurrentTrick = SwipeToTrickName(swipe);
        if (IsManualing) EndManual(); // jumping out of a manual keeps the combo going
        PlayerMovement.Instance.Jump();
        TrickData jumpTrick = GetTrick(CurrentTrick);
        AnimationManager.Instance.ChooseJumpTrick(jumpTrick.animatorTrigger);
        StartBoardTrick(jumpTrick.catchTime);
        RegisterSwipeTrick(jumpTrick, isFakie);
        AudioManager.Instance.PlaySound("Jump");
        if (PowerupManager.Instance.hasJumpBoost)
            AudioManager.Instance.PlaySound("Boing");
    }

    public void TrySpin(float hInput) {
        if (SaveManager.saveData.level < 2) return;

        if (hInput > 0) {
            CurrentSpin = "Backside 180";
            AnimationManager.Instance.PlaySpin("back180");
        }
        else {
            CurrentSpin = "Frontside 180";
            AnimationManager.Instance.PlaySpin("front180");
        }
        RegisterSpinTrick(GetTrick(CurrentSpin));


        isFakie = !isFakie;
    }

    public void ChooseGrind() {
        boardTimer.Finish(); // the rail catches the board, even mid-flip
        int playerLevel = SaveManager.saveData.level;
        // Filter only grinds the player can do
        var availableGrinds = grindTable
            .Where(g => playerLevel >= g.requiredLevel)
            .ToList();

        if (availableGrinds.Count == 0) {
            CurrentGrind = "50-50"; // fallback safety
        }
        else {
            // Weighted random selection
            int totalWeight = availableGrinds.Sum(g => g.weight);
            int roll = Random.Range(0, totalWeight);
            int cumulative = 0;

            foreach (var grind in availableGrinds) {
                cumulative += grind.weight;
                if (roll < cumulative) {
                    CurrentGrind = grind.trick;
                    break;
                }
            }
        }
        TrickData grindTrick = GetTrick(CurrentGrind); // "Crooked" now alternates left/right
        PerformTrick(grindTrick);
        AnimationManager.Instance.PlayGrind(grindTrick.animatorTrigger);

    }

    

    // Adds the trick to the combo. Its points only count once the combo is banked (on landing).
    public void PerformTrick(TrickData trick) {
        if (!GameManager.Instance.isAlive) return;
        ComboManager.Instance.Add(trick.name, trick.score);
    }

    public void RegisterSwipeTrick(TrickData swipe, bool wasFakie) {
        lastSwipeTrick = swipe;
        lastSwipeTime = Time.time;
        lastSwipeTrickWasFakie = wasFakie;
        // Cancel any old fallback
        if (swipeFallbackRoutine != null) {
            StopCoroutine(swipeFallbackRoutine);
        }

        // Start a new fallback
        swipeFallbackRoutine = StartCoroutine(SwipeFallbackRoutine(swipe,lastSwipeTime));
    }

    private IEnumerator SwipeFallbackRoutine(TrickData swipe, float swipeTime) {
        yield return new WaitForSeconds(0.4f);

        // If still waiting on a spin, perform just the swipe
        if (lastSwipeTrick == swipe && lastSwipeTime == swipeTime) {
            var combo = ResolveCombo(swipe, new TrickData { name = "N/A", score = 0 },lastSwipeTrickWasFakie);
            PerformTrick(combo);
            NoteBoardMove();
            lastSwipeTrick = null;
        }
        swipeFallbackRoutine = null;
    }

    public void RegisterSpinTrick(TrickData spin) {
        bool comboResolved = false;

        // Cancel swipe fallback if running
        if (swipeFallbackRoutine != null) {
            StopCoroutine(swipeFallbackRoutine);
            swipeFallbackRoutine = null;
        }

        if (lastSwipeTrick != null && Time.time - lastSwipeTime <= 0.4f) {
            // Make a combo
            TrickData combo = ResolveCombo(lastSwipeTrick, spin, lastSwipeTrickWasFakie);
            PerformTrick(combo);
            NoteBoardMove();
            comboResolved = true;
        }

        if (!comboResolved) {
            // Just the spin alone
            PerformTrick(spin);
        }

        // Clear old swipe once spin is resolved
        lastSwipeTrick = null;
    }


    private TrickData ResolveCombo(TrickData swipe, TrickData spin, bool wasFakie) {
        // 1. Database check
        foreach (var combo in comboDatabase) {
            if (combo.swipeTrick == swipe.name &&
                combo.spinTrick == spin.name &&
                combo.requiresFakie == wasFakie) {
                return new TrickData
                {
                    name = combo.resultTrick,
                    score = swipe.score + spin.score, // or custom combo multiplier
                };
            }
        }

        string fallbackName = "";
        if (wasFakie) fallbackName = "Fakie ";
        fallbackName += swipe.name;
        if (spin.name!="N/A") fallbackName += " " + spin.name;
        return new TrickData
        {
            name = fallbackName,
            score = swipe.score + spin.score
        };
    }
}
