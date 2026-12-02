# CLAUDE.md — Match-3 portfolio game (Dream Games application)

Put this file in the Unity project root (next to `Assets/`). Claude Code reads it at the start of every session.
Update the **Status** and **Decisions** sections at the end of each working day.

## Goal and deadline
- Finish a polished, fully working match-3 demo in **7 days (Dec 1 – Dec 7, 2026)**, with assets, animation and music. Available time: **7+ hours a day** from Dec 2.
- Purpose: portfolio piece for **Dream Games, Software Engineer (New Grad), Istanbul**. Their posting asks for OOP knowledge, interest in Unity and C#, passion for games and teamwork, and mentions code reviews and flexible, easy-to-update code. So **code quality and architecture matter as much as how it looks.**
- The recruiter will open the GitHub repo and play a build. Both must be clean.
- **Target feel (decided Dec 2):** a Royal Match / Candy Crush style game: goal-based levels, special pieces, a level map with stars. More gameplay layers may be added later, so the core must make new mechanics cheap to add.
- **What makes it stand out:** tested Unity-free core, levels as data, README that explains the architecture, and (if time) a bot that plays levels and reports win rates.
- The applicant must be able to explain every file. Claude explains non-obvious design choices when handing code over.

## Stack (verified from the repo)
- Unity **6000.2.8f1**, C#, URP 2D, uGUI `Text`, Input System package installed with **legacy Input also enabled** (`activeInputHandler: 2`), Unity Test Framework 1.6.0.
- Repo: `github.com/Ali-BenOtman/Match-3-Game`. Unity Cloud project: `MatchGame` (org `theirrelevant4`).
- Also in the project: `MainMenu` scene with `MainMenuManager`; `GameManager.ReturnToMainMenu()` destroys `LevelManager`.
- Scene objects (from code): `GameBoard`, `MatchChecker`, `BoardRefiller`, `ScoreManager`, `MoveManager`, `GameManager`, `LevelManager`; `TileSwapper` and `InputManager` must be on the **same GameObject** (`InputManager` uses `GetComponent<TileSwapper>()`).

## Non-negotiable rules for Claude
1. **Never edit `.unity`, `.prefab`, `.asset` or `.meta` files directly.** Give me exact Inspector steps instead ("select X, drag Y into field Z").
2. **Do not rename `[SerializeField]` fields** without telling me first. Renaming silently breaks Inspector links.
3. No `UnityEditor` namespaces in runtime scripts (they break player builds). Editor code goes under an `Editor/` folder.
4. New code: no `FindFirstObjectByType`, no `GetComponent` in `Update`, no new singletons. Use serialized references.
5. Game rules live in **plain C# classes with no `UnityEngine` dependency** (namespace `Match3.Core`). MonoBehaviours are thin views over them.
6. **Scope lock.** Only build what is in today's goal. If you think something extra is worth adding, say so and ask — do not add it.
7. Smallest change that works. Show me which files you will touch before you touch them.
8. If you are not certain about something (an API, a Unity behaviour, why a bug happens), **say so plainly and tell me what to check or paste**. Do not guess.
9. Terminal commands: always state **which git branch** I should be on and **which terminal** (VS Code PowerShell or Git Bash) the command is for.
10. Every asset added gets a row in the **Asset log** below (source URL + license). No row, no asset.

## How each session works
**I start with:** day number, today's goal, what I did last, and anything broken (see "What to give Claude").
**Claude replies with:** plan (files to touch) → code → exact Inspector steps → exact test steps ("press Play, do X, you should see Y").
**I report back:** what happened, with the full console text if there is an error.
**End of day:** commit on the day's branch, update Status below.

## What to give Claude (in order of value)
1. The day's goal in one sentence plus the "done when" test.
2. **Full console error text** — message, file and line, not a summary. Include the stack trace.
3. The current version of any script that is involved (paste the whole file, not a fragment).
4. A screenshot of the Inspector or Hierarchy when the problem is wiring or layout.
5. What you expected versus what happened, in one line each.
6. Hours you have today. Claude must fit the day to that.

## Game rules (decided Dec 2, from research on Candy Crush / Royal Match)
- A level has a list of **goals** (score, collect N of a colour, clear obstacles) and a **move limit**.
- **Win:** all goals complete, checked after the board has settled. A cascade on the winning move still counts.
- **Lose:** moves reach 0 with goals incomplete.
- **Bonus:** when a level is won with moves left, each leftover move gives bonus points (later: each leftover move creates a special piece that fires automatically).
- **Stars:** computed after the bonus, from score thresholds.
- Invalid swap bounces back and costs no move. Input is locked while the board is moving.

## Scope
**MUST (the demo is not done without these)**
- Phase 1 bug fixes — **done and merged Dec 2.**
- Pure C# board core (`Match3.Core`) with EditMode tests, designed for goals, obstacle layers and special pieces.
- Animations: swap, fall, clear, invalid-swap bounce.
- Special pieces: 4-match (line clear), 5-match (colour bomb), L/T-match (bomb).
- Goal types: score, collect a colour, clear obstacles; at least 1 obstacle type (crate or ice).
- 10+ levels in data files with a deliberate difficulty curve.
- Level map with stars, locked/unlocked levels and saved progress; win/lose popups.
- **Portrait, phone-first layout**; polished UI, SFX, music.
- WebGL build on itch.io (must play on a phone), README with GIF.

**SHOULD (with 7+ hours a day these are planned in, cut first if behind)**
- Second obstacle type. Combos of two special pieces. Bot simulator with win-rate output per level. "Buy extra moves" on the lose screen. Android APK. Particles and score pop-ups.

**STRETCH (only if everything above is done)**
- Lives (simple counter, no refill timer), coins, 2–3 boosters (hammer, shuffle). Editor level-authoring tool.

**NOT DOING:** roguelike meta-progression, multiplayer, real-money purchases, backend, localisation, 3D, real-time life refill timer.

## Known issues (update as fixed)
- [fixed Dec 2] editor-only `using` lines break builds; failed swaps not undone; input not locked during cascades; win/lose race at the last move; starting board could contain matches; no shuffle; combo scoring unused.
- Existing design to keep for now: singletons (`GameBoard`, `MatchChecker`, `BoardRefiller`, `ScoreManager`, `MoveManager`, `GameManager`, `LevelManager`); Restart reloads the scene and `LevelManager` re-applies the level in `OnSceneLoaded`. The singletons get reduced during the Day 2/3 refactor.
- Level assets currently hold test values (`movesAllowed: 1`, `targetScore` 0/0/10). Real values come with the level format on Day 4.
- Restart button exists only on the game over panel. The win panel's second button has no visible label (UI fix on Day 5).
- Tiles teleport (no animation). No audio. Landscape default resolution (switch to portrait on Day 5).

## Decisions log
| Date | Decision | Why |
|---|---|---|
| Dec 1 | Tween library: PrimeTween (free) | Allocation-free, works on Unity 6; DOTween is an acceptable alternative |
| Dec 2 | Scope is Royal Match / Candy Crush style (goals, specials, map), not a score-only game | Matches the target company's games; core designed so new mechanics are cheap to add |
| Dec 2 | Level ends as soon as all goals are done; leftover moves become a bonus; stars counted after the bonus (replaces the Dec 1 "play until moves hit 0" rule) | Modern match-3 games end on goal completion and reward saved moves; playing out dead moves feels like a chore |
| Dec 2 | Core returns an ordered list of events (swap, clear, fall, spawn) that the view animates | Keeps logic testable and animation a thin layer |
| Dec 2 | 7+ hours a day available; lives and boosters stay STRETCH; second obstacle, special combos and bot simulator move up to SHOULD | More time lets us add depth, but the meta layer is the least visible payoff |
| Dec 2 | Portrait, phone-first layout; WebGL link must play on a phone | Dream Games' games are mobile, recruiters may open the link on a phone |
| Dec 2 | Art and sound: mix of free CC0 packs and the applicant's/friend's own art for tiles | CC0 for UI and sound saves time; own tile art makes it more original. Every asset logged below |

## Asset log (source + license, one row per asset or pack)
| Asset | Used for | Source URL | License | Checked on |
|---|---|---|---|---|
| | | | | |

## Status
- Day 1: **done.** Phase 1 fixes merged to `main` via PR #1 (Dec 2). Branch `day-1-fixes` deleted.
- Day 2: branch `day-2-core` — pure C# core + tests (not started).
