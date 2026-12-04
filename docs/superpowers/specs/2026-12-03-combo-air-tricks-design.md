# Combo system, air tricks, manuals and close calls

## Why
SkateNShake should feel like a skate game, not a runner with free points. Tricks become a gamble:
chain them for a growing multiplier, land them to keep the points, and risk the run on "one more
flip". This copies what makes Tony Hawk's Pro Skater and OlliOlli addictive and gives players
moments worth showing off.

## Goals
- Tricks, grinds, manuals and close calls build one combo. The combo pays out when the rider lands
  and is lost on a crash.
- Swipes work in the air: late flips, plus ollie or nollie just before landing for a manual.
- Landing while the board is still mid-flip is a bail, and a bail ends the run.
- Passing close to a car, truck or bus scores a "Close Call" that joins the combo.

## Non-goals
- Balance meters, stumbles, perfect landings and new rail layouts (other recommendations, later).
- Rebalancing level-up thresholds for the higher combo scores.

## Anti-goals
- Bails the player didn't cause, such as a takeoff trick bailing on a normal jump, or Jump Boost
  making flips bail.
- Air swipes that make the board visibly snap from one trick to another.

## Rules (decided with the user)
| Topic | Rule |
|---|---|
| Late flips | A flip or shuv swiped in the air is named "Late " + its name, uses the fakie/switch naming the game already has, and scores like the ground version. It plays only the skateboard animation (no character jump). It plays at normal speed, so it only fits on big air (kickers, Jump Boost, dropping off a car). |
| Air ollie/nollie | Plays only the skateboard pop animation and scores nothing. If it was swiped within 0.5 s before landing, the rider lands in a manual instead. |
| Manuals | Up = Manual, Down = Nose Manual. Fakie: Fakie Manual (up) and Switch Manual (down), following the existing "fakie Nollie = Switch Ollie" naming. A manual lasts up to 1.5 s. A trick swipe during it jumps out and keeps the combo. |
| Bail | Landing on the ground before the board has finished its flip ends the run. A Shield saves the run, but the combo is still lost. |
| Combo | Multiplier = number of moves in the combo. Payout = sum of move scores x multiplier. |
| Close call | Cars, trucks, buses and police cars only. +10 and joins the combo. |
| Manual animation | Claude makes placeholder clips. The user may replace them later. |

## Claude's calls (user can override)
- The combo pays out on landing, when a manual runs out (1.5 s), or right away when a close call
  happens on the ground with no combo running.
- A second air trick only starts once the board has finished its current flip. Swipes before
  that are ignored, so the board never snaps mid-flip.
- Landing on a rail mid-flip doesn't bail: the rail catches the board.
- Points: Manual 10, Nose Manual 15, Close Call 10.
- Level unlocks apply in the air too. A locked swipe becomes an ollie, as it does on the ground, so
  it can still set up a manual. Manuals need no unlock; the Nose Manual needs the Nollie (level 1).
- Ground tricks are unchanged, including the 0.4 s wait to pair a trick with a 180.
- Close-call distance starts at 0.5 m between the colliders, set in the Inspector. It doesn't
  count a vehicle the rider touched or grinded on.
- "Tricks Done" in Stats counts landed moves, not attempts.
- Jump Boost keeps the board animation at normal speed and slows only the character. At half
  speed, a boosted kickflip finishes exactly as you land, which would bail about half the time.
- Fix: the landing sound currently replays whenever the rolling sound restarts. Landing becomes a
  real event.
- On the game-over screen, a bail shows "BAILED!" above the score.

## Approaches considered
1. **Track board progress in code (chosen).** Each trick gets a "catch time": the moment its flip
   is finished in the clip (flips 0.82 s, shuvs and ollie/nollie 0.48 s). Code advances it at the
   board animator's speed. It's robust to pause and Jump Boost, and designers can tune it in the
   Inspector.
2. Read the Animator's current state and normalized time. This is closer to "what's on screen",
   but a trigger only takes effect on the next Animator update, and it needs state hashes for
   every trick.
3. Animation events at the catch frame. This needs editing every clip, and events are skipped
   while the Animator is paused or culled.

Close calls: per-frame distance checks between the player's collider and registered vehicles
(chosen), rather than extra trigger colliders. Triggers would need new tags and layers on seven
prefabs and would interfere with the raycast `isGrounded()` check, which also hits triggers.

## Structure
- `ComboManager` (new, on Player): the list of moves, the base sum, the multiplier, and
  `Add` / `Bank` / `Lose`. It raises events for the UI and adds the payout to
  `GameManager.trickScore`.
- `ComboUI` (new, under GameplayPanel): a move-name line ("Kickflip + 50-50 + Close Call") and a
  score line ("45 x 3"). The score line shows "+135" on payout or "BAIL!" when lost, then fades.
- `NearMissDetector` (new, on Player). `CarMovement` registers vehicles in a static set.
- `TrickManager`:
  - air swipe handling and the board catch-time tracking;
  - the manual window and manual state;
  - the landing handler (bail, manual or payout);
  - `PerformTrick` feeds the combo.
- `PlayerMovement`: `IsAirborne` and an `OnLanded` event. Rolling off an edge counts as airborne
  after 0.15 s, so small bumps don't count. Also exposes the current grind surface.
- `AnimationManager`: plays a board-only trick, turns manuals on and off, and keeps board speed
  normal during Jump Boost.
- `TrickData`: a new `catchTime` field, filled in for the 8 swipe tricks.
- Animators:
  - Skateboard: `Manual` and `NoseManual` bools and states;
  - FrenchFries_Red: `Manual` and `NoseManual` bools, lean states, and a direct transition to Jump;
  - placeholder clips go in `Assets/Animation/`.

## Left to the builder
- Combo UI position and font, matched to the existing gameplay HUD.
- The exact lean angle and lift of the placeholder manual clips.
- Verify everything in Play mode through the Unity CLI. Back up the save file before testing and
  restore it afterwards.
