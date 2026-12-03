# Combo, Air Tricks, Manuals and Close Calls Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn tricks into a risky combo: chained moves multiply, landing banks them, crashing or bailing loses them; add late flips, manuals and close calls.

**Architecture:**
- Pure-logic classes are covered by EditMode tests:
  - `ComboState`
  - `BoardTrickTimer`
  - `NearMissDetector.Gap`
  - `TrickNames`
- Thin MonoBehaviours wire them into the existing singletons:
  - `ComboManager`, `ComboUI` and `NearMissDetector` are new.
  - `TrickManager`, `PlayerMovement`, `AnimationManager` and `GameManager` change.
- Scene, animator and clip changes are made by one-off Editor scripts run through `unity command script eval`, then saved.

**Tech Stack:** Unity 6000.3.8f1, C#, TextMeshPro, Unity Test Framework 1.6.0, Unity CLI 1.2.0 + com.unity.pipeline.

**Spec:** `docs/superpowers/specs/2026-12-03-combo-air-tricks-design.md`

## Global Constraints
- Payout = sum of move scores × number of moves. A combo is lost on a crash or a bail.
- Manual window: an ollie/nollie swipe at most **0.5 s** before landing. A manual lasts **1.5 s**.
- Points: Manual **10**, Nose Manual **15**, Close Call **10**. Late tricks score the same as the ground trick.
- Manual names: Manual / Nose Manual / Fakie Manual / Switch Manual. Late names: "Late " + the resolved name (e.g. "Late Switch Kickflip").
- Catch times: Kickflip, Heelflip, Nollie Flip and Nollie Heel **0.82 s**. Ollie (trigger `Jump`), Nollie, Pop Shuv and Front Shuv **0.48 s**.
- Close-call distance **0.5 m**. It applies only to vehicles with `CarMovement`.
- Late flips play at normal animator speed and use only the skateboard Animator.
- A bail calls `GameManager.PlayerDeath()`, so a Shield still blocks it.
- Back up `C:\Users\israel\AppData\LocalLow\dolchestar\Skate\data\data.sav` before any Play-mode test and restore it afterwards.

## Review Focus
1. **Double swipe on the takeoff frame.** A second swipe before the rider leaves the ground must not add a second jump impulse. Covered in Task 3: an air swipe on the takeoff frame is treated as an air trick.
2. **A small bump while rolling or manualing.** It must not count as a landing. Covered in Task 2: rolling off counts as airborne only after 0.15 s, checked in Play mode.
3. **Leaving a grind mid-flip.** Rails catch the board, so landing right after a short grind must not bail. Covered in Task 3: `GrindSurface` calls `BoardTrickTimer.Finish()`, checked in Play mode.
4. **A Shield bail.** The combo is lost and the run continues. Covered in Task 3's Play-mode check.
5. **Pause during a manual or a combo.** Timers use scaled time and must not expire while paused. Covered in Task 4's Play-mode check.

---

### Task 1: Pure logic and EditMode tests

**Files:**
- Create: `Assets/Scripts/ComboState.cs`, `Assets/Scripts/BoardTrickTimer.cs`, `Assets/Scripts/TrickNames.cs`
- Create: `Assets/Editor/Tests/ComboLogicTests.cs` (Assembly-CSharp-Editor, NUnit)

**Interfaces (produces):**
- `ComboState` members:
  - `IReadOnlyList<string> Moves`, `int BaseScore`, `int Multiplier` (= Moves.Count)
  - `int Payout` (= BaseScore × Multiplier), `int TrickCount`, `bool IsActive`
  - `void Add(string name, int score, bool isTrick)`, `void Clear()`
- `BoardTrickTimer` members:
  - `void Start(float catchTime)`
  - `void Tick(float deltaTime, float animatorSpeed)`
  - `void Finish()`
  - `bool Busy`
- `TrickNames` (static):
  - `string Manual(bool nose, bool fakie)`
  - `string Late(string resolvedName)`
- `NearMissDetector.Gap(Bounds player, Bounds vehicle)` (static, in Task 5's file; its test lives here). Returns the x/y separation distance, ≤ 0 when touching.

- [ ] Step 1: Write the tests:
  - `Payout_IsBaseTimesMoveCount`: Add 20, Add 15, Add 10 → Payout 135, Multiplier 3.
  - `Clear_ResetsEverything`.
  - `TrickCount_ExcludesCloseCalls`.
  - `Timer_BusyUntilCatchTimeAtAnimatorSpeed`: Start(0.82), Tick(0.5, 1) busy, Tick(0.33, 1) not busy. At speed 0.5, Tick(1.0) is still busy.
  - `Timer_FinishClearsBusy`.
  - `ManualNames`: (false,false) Manual, (true,false) Nose Manual, (false,true) Fakie Manual, (true,true) Switch Manual.
  - `LateName_PrefixesLate`.
  - `Gap_SideBySide_IsHorizontalDistance`: 0.3 m apart → 0.3.
  - `Gap_Overlapping_IsNotPositive`.
  - `Gap_AboveVehicle_IsVerticalDistance`.
- [ ] Step 2: Run `unity test --project-path E:\Documents\GitHub\SkateNShake --platform editmode`. Expected: a compile failure (types missing).
- [ ] Step 3: Implement the three classes and a stub `NearMissDetector` with only `Gap`.
- [ ] Step 4: Run the tests. Expected: all pass.
- [ ] Step 5: Commit.

### Task 2: Combo banking on landing and the HUD

**Files:**
- Create: `Assets/Scripts/ComboManager.cs`, `Assets/Scripts/ComboUI.cs`
- Modify:
  - `Assets/Scripts/PlayerMovement.cs`: `IsAirborne`, `OnLanded`, the land-sound fix, `CurrentGrindSurface`
  - `Assets/Scripts/TrickManager.cs`: `PerformTrick` and a landing handler that banks
  - `Assets/Scripts/GameManager.cs`: death loses the combo; `deathReason`
  - `Assets/Scripts/UIManager.cs`: "BAILED!" line
- Scene `Assets/Scenes/Level.unity`, changed by an eval script:
  - `ComboManager` added to Player;
  - a `ComboDisplay` (two TMP texts + CanvasGroup + `ComboUI`) created under GameplayPanel, styled like `UIManager.stats`.

**Interfaces (produces):**
- `ComboManager.Instance` members:
  - `ComboState State`
  - `void Add(string name, int score, bool isTrick = true)`
  - `void Bank()`, `void Lose(string reason)`
  - `event Action<ComboState> OnChanged`, `event Action<int> OnBanked`, `event Action<string> OnLost`
- `PlayerMovement` members:
  - `bool IsAirborne`
  - `event Action OnLanded` (fires on ground contact after being airborne, not when starting a grind)
  - `GameObject CurrentGrindSurface`
- `GameManager.deathReason` (string, null = normal crash).

- [ ] Step 1: Implement the code. `Bank()` adds `Payout` to `GameManager.trickScore` and `TrickCount` to `GameManager.tricksDone`.
- [ ] Step 2: Make `PerformTrick` call `ComboManager.Add` instead of `AddScore`. `TrickManager.Update` banks when a combo is active, the rider is on plain ground (not airborne, grinding or manualing) and no swipe is waiting for a spin.
- [ ] Step 3: Wire the scene and save it. Play-mode check:
  - Before landing: an ollie on flat leaves `trickScore` unchanged and the HUD shows "Ollie / 10 x 1".
  - After landing: `trickScore` is +10 and the HUD shows "+10".
  - A grind, then a jump, then landing banks the moves × count.
  - Dying mid-air leaves `trickScore` unchanged.
- [ ] Step 4: Commit.

### Task 3: Air tricks, late flips and bails

**Files:**
- Modify:
  - `Assets/Scripts/TrickData.cs`: `public float catchTime;`
  - `Assets/Scripts/TrickManager.cs`: air swipe branch, `BoardTrickTimer`, bail
  - `Assets/Scripts/AnimationManager.cs`: `PlayBoardTrick(string trigger)` (skateboard only); `skateAnim.speed` stays `normalSpeed` during Jump Boost
- Scene: set `catchTime` on the trick database (the values above).

- [ ] Step 1: Implement the takeoff condition: `isGrinding || isKicking || (isGrounded() && !IsAirborne)`. Everything else is an air swipe:
  - Ollie or Nollie: records the pop time and nose flag. It plays the board pop only if the timer isn't busy. No score.
  - Other tricks: ignored while the timer is busy. Otherwise it plays the board trick, starts the timer, and calls `PerformTrick` with `TrickNames.Late(ResolveCombo(t, N/A, isFakie).name)`.
- [ ] Step 2: Make takeoff tricks start the timer, and make `GrindSurface` call `Finish()`. On landing while busy:
  1. `ComboManager.Lose("BAIL!")`
  2. `GameManager.deathReason = "BAILED!"`
  3. `GameManager.PlayerDeath()`
- [ ] Step 3: Play-mode check:
  - A ground kickflip lands without a bail.
  - A late kickflip forced right before landing ends the run, and the game-over text starts "BAILED!".
  - The same with a Shield: combo lost, run continues.
  - Jump Boost plus a kickflip lands cleanly.
  - A swipe on the takeoff frame adds no second impulse.
- [ ] Step 4: Commit.

### Task 4: Manuals and placeholder animations

**Files:**
- Create: `Assets/Animation/BoardManual.anim`, `BoardNoseManual.anim`, `FryManual.anim`, `FryNoseManual.anim`
- Modify:
  - `Skateboard.controller` and `FrenchFries_Red.controller`: `Manual` and `NoseManual` bools; AnyState → manual states (no self-transition); manual → Idle when the bool turns off; for the fries, manual → Jump on `Jump`
  - `AnimationManager.cs`: `SetManual(bool on, bool nose)`
  - `TrickManager.cs`: manual state and the landing rule
- The board pose is z = −12° for Manual and +12° for Nose Manual, lifted 0.155 m. The fries are raised 0.15 m and lean 8°, computed as the Model-space x-axis rotation times the fries' 280° rest rotation.

- [ ] Step 1: Create the clips and controller changes with an eval script. Check that the existing fries states have `writeDefaultValues` on.
- [ ] Step 2: Implement the landing rule: if the timer is busy → bail; else if the last pop was ≤ 0.5 s ago → start a manual; else → bank.
  - A manual adds its move and lasts 1.5 s, then banks.
  - A takeoff from a manual ends it without banking. Leaving the ground any other way ends it and keeps the combo.
- [ ] Step 3: Play-mode check:
  - A jump, then an ollie swipe 0.3 s before landing, gives a "Manual" move and the board pose.
  - Doing nothing banks after 1.5 s.
  - Swiping during the manual chains the combo.
  - Pausing during a manual doesn't let it expire.
  - Fakie + down gives "Switch Manual".
- [ ] Step 4: Commit.

### Task 5: Close calls

**Files:**
- Modify: `Assets/Scripts/CarMovement.cs`. Add `static readonly HashSet<CarMovement> Active`, kept up to date in OnEnable and OnDisable, and `Collider Body`.
- Complete: `Assets/Scripts/NearMissDetector.cs`, as a component on Player, added to the scene.

- [ ] Step 1: For each frame, for each active vehicle whose z-range overlaps the player's collider, track the minimum `Gap`. If the gap is ≤ 0, or the rider grinds on that vehicle's child, mark the vehicle as touched.
  - Once the vehicle is fully behind the player: if it wasn't touched and the minimum gap was ≤ 0.5, call `ComboManager.Add("Close Call", 10, false)`. Each vehicle counts once.
- [ ] Step 2: Play-mode check:
  - Steering beside a spawned car gives one "Close Call" and banks on the ground.
  - Riding far from it gives none.
  - Jumping over it with a trick adds it to the combo.
- [ ] Step 3: Commit.

### Task 6: Whole-feature verification
- [ ] Run the EditMode tests, check the console for 0 errors in a 60 s Play-mode session, restore the save file, check `git status` holds only the intended files, then commit.
