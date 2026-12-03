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

    private void Update() {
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
        ComboManager.Instance.Bank();
    }

    // A takeoff trick waits up to 0.4 s for a 180 to pair with. If we land first, count it now.
    private void FlushPendingSwipe() {
        if (lastSwipeTrick == null) return;
        if (swipeFallbackRoutine != null) {
            StopCoroutine(swipeFallbackRoutine);
            swipeFallbackRoutine = null;
        }
        PerformTrick(ResolveCombo(lastSwipeTrick, new TrickData { name = "N/A", score = 0 }, lastSwipeTrickWasFakie));
        lastSwipeTrick = null;
    }

    // Called by SwipeManager
    private void HandleSwipe(Swipe swipe, Vector2 velocity) {
        if (!GameManager.Instance.isGameStarted||!GameManager.Instance.isAlive) return;
        if (Time.timeScale == 0f) return; // paused: swipes on the pause menu must not queue a jump
        if (PlayerMovement.Instance.isGrounded() || PlayerMovement.Instance.isGrinding || PlayerMovement.Instance.isKicking) {
            if (trickTable.TryGetValue(swipe, out var trickData)) {
                CurrentTrick = SaveManager.saveData.level >= trickData.requiredLevel
                    ? trickData.trick
                    : "Ollie";
            }
            else {
                CurrentTrick = "Ollie";
            }
            PlayerMovement.Instance.Jump();
            TrickData jumpTrick = GetTrick(CurrentTrick);
            AnimationManager.Instance.ChooseJumpTrick(jumpTrick.animatorTrigger);
            RegisterSwipeTrick(jumpTrick, isFakie);
            AudioManager.Instance.PlaySound("Jump");
            if (PowerupManager.Instance.hasJumpBoost)
                AudioManager.Instance.PlaySound("Boing");

        }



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
