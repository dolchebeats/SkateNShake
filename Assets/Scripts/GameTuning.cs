using System;
using UnityEngine;

public enum PowerupKind { Coin, Stopwatch, JumpBoost, Coin3x, Shield }

// Every balance number in one place: Assets/Resources/GameTuning.asset. Select it to tune the game.
// Scripts read these values when they use them, so edits made during Play apply straight away
// (and, as with any asset, they stay after Play ends).
// Per-trick scores and catch times stay in TrickManager's trick list.
[CreateAssetMenu(fileName = "GameTuning", menuName = "SkateNShake/Game Tuning")]
public class GameTuning : ScriptableObject {
    private static GameTuning current;

    // The asset in Resources. If it's ever missing, a copy with the default values is used.
    public static GameTuning Current {
        get {
            if (current == null) current = Resources.Load<GameTuning>("GameTuning");
            if (current == null) {
                Debug.LogWarning("Assets/Resources/GameTuning.asset is missing; using default tuning.");
                current = CreateInstance<GameTuning>();
            }
            return current;
        }
    }

    [Serializable]
    public class PlayerSettings {
        [Tooltip("Forward speed at the start of a run.")]
        public float startSpeed = 15f;
        [Tooltip("Added to the forward speed each time a new road section spawns.")]
        public float speedUpPerSection = 0.25f;
        [Tooltip("Upward push of a jump. Jump Boost multiplies this.")]
        public float jumpForce = 12f;
        [Tooltip("Downward pull (Physics.gravity), set at the start of each round.")]
        public float gravity = 20f;
        [Tooltip("Seconds off the ground (without jumping) before the player counts as airborne, so small bumps don't.")]
        public float rollOffAirTime = 0.15f;
    }

    [Serializable]
    public class LandingSettings {
        [Tooltip("Landing with at least this much of the trick done (0-1) counts it as landed.")]
        [Range(0f, 1f)] public float cleanLandingAt = 0.95f;
        [Tooltip("Landing with this much done (up to Clean Landing At) is a stumble: the trick doesn't count and the rider wobbles sideways. Less is a bail.")]
        [Range(0f, 1f)] public float stumbleAt = 0.80f;
        [Tooltip("How long a stumble lasts, fading from forced steering to full control.")]
        public float stumbleDuration = 0.25f;
        [Tooltip("How hard a stumble steers at its start (1 = full steer).")]
        [Range(0f, 1f)] public float stumbleSteer = 1f;
    }

    [Serializable]
    public class ManualSettings {
        [Tooltip("Seconds after an air pop in which landing goes into a manual.")]
        public float window = 0.5f;
        [Tooltip("How long a manual lasts.")]
        public float duration = 1.5f;
        public int score = 10;
        public int noseScore = 15;
    }

    [Serializable]
    public class CloseCallSettings {
        [Tooltip("Passing a car within this gap (metres) without touching it is a close call.")]
        public float distance = 0.5f;
        public int score = 10;
    }

    [Serializable]
    public class PowerupSettings {
        [Header("Stopwatch")]
        [Tooltip("Game seconds the slow-down lasts (real time is longer, since the game is slowed).")]
        public float stopwatchDuration = 7.5f;
        [Tooltip("Game speed while it's active (0.5 = half speed).")]
        [Range(0.05f, 1f)] public float stopwatchTimeScale = 0.5f;

        [Header("Coin 3x")]
        public float coin3xDuration = 15f;
        public int coinMultiplier = 3;

        [Header("Jump Boost")]
        public float jumpBoostDuration = 15f;
        [Tooltip("Jump force is multiplied by this.")]
        public float jumpBoostMultiplier = 1.5f;

        [Header("Shield")]
        public float shieldDuration = 15f;

        [Header("Spawn odds (relative weights)")]
        [Min(0f)] public float coinWeight = 4f;
        [Min(0f)] public float stopwatchWeight = 1f;
        [Min(0f)] public float jumpBoostWeight = 1f;
        [Min(0f)] public float coin3xWeight = 1f;
        [Min(0f)] public float shieldWeight = 1f;

        // roll: a random number from 0 up to 1. Each kind gets a share of that range by its weight.
        public PowerupKind Pick(float roll) {
            float total = coinWeight + stopwatchWeight + jumpBoostWeight + coin3xWeight + shieldWeight;
            if (total <= 0f) return PowerupKind.Coin;
            float at = roll * total;
            if ((at -= coinWeight) < 0f) return PowerupKind.Coin;
            if ((at -= stopwatchWeight) < 0f) return PowerupKind.Stopwatch;
            if ((at -= jumpBoostWeight) < 0f) return PowerupKind.JumpBoost;
            if ((at -= coin3xWeight) < 0f) return PowerupKind.Coin3x;
            return PowerupKind.Shield;
        }
    }

    [Serializable]
    public class SwipeSettings {
        [Tooltip("Shortest swipe that counts (cm on screen).")]
        public float minLength = 0.5f;
        [Tooltip("Slowest swipe that counts.")]
        public float minSpeed = 5f;
    }

    [Serializable]
    public class WorldSettings {
        [Tooltip("Seconds for the sun to go all the way round.")]
        public float sunRotationPeriod = 120f;
        [Tooltip("Game speed after a crash (0.5 = half-speed slow motion).")]
        [Range(0.05f, 1f)] public float deathTimeScale = 0.5f;
    }

    public PlayerSettings player = new PlayerSettings();
    public LandingSettings landing = new LandingSettings();
    public ManualSettings manual = new ManualSettings();
    public CloseCallSettings closeCalls = new CloseCallSettings();
    public PowerupSettings powerups = new PowerupSettings();
    public SwipeSettings swipes = new SwipeSettings();
    public WorldSettings world = new WorldSettings();

    public void Validate() {
        if (landing.stumbleAt > landing.cleanLandingAt) landing.stumbleAt = landing.cleanLandingAt;
    }

    private void OnValidate() => Validate();
}
