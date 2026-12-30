# CLAUDE.md — Match-3 portfolio game (Dream Games application)

Put this file in the Unity project root (next to `Assets/`). Claude Code reads it at the start of every session.
Update the **Status** and **Decisions** sections at the end of each working day.

## Goal and deadline
- Build a polished, fully working match-3 demo with assets, animation and music. **There is no fixed deadline any more** (the original Dec 1–7, 2026 plan has passed). Keep `main` playable at all times and work in small branches.
- Purpose: portfolio piece for **Dream Games, Software Engineer (New Grad), Istanbul**. Their posting asks for OOP knowledge, interest in Unity and C#, passion for games and teamwork, and mentions code reviews and flexible, easy-to-update code. So **code quality and architecture matter as much as how it looks.**
- The recruiter will open the GitHub repo and play a build. Both must be clean.
- **Target feel:** a Royal Match / Candy Crush style game: goal-based levels, special pieces, obstacles, and a progression layer. More gameplay layers may be added later, so the core must make new mechanics cheap to add.
- **The twist (decided Dec 17):** the progression layer is an ASMR mechanical keyboard. Winning levels earns keycaps; keycaps rebuild a broken keyboard, mostly its keys. Every built key is pressable with a satisfying click. Each chapter is a different keyboard with a different switch sound. The keyboard hub replaces the planned level map.
- **What makes it stand out:** tested Unity-free core, levels as data, the keyboard hub, README that explains the architecture, and (if time) a bot that plays levels and reports win rates.
- The applicant must be able to explain every file. Claude explains non-obvious design choices when handing code over.

## Stack (verified from the repo)
- Unity **6000.2.8f1**, C#, URP 2D, **PrimeTween** for animation. Input System package installed with **legacy Input also enabled** (`activeInputHandler: 2`), Unity Test Framework 1.6.0.
- UI text: every text a script writes to is **TextMeshPro** (`TMP_Text`), in the game scene and the hub. Visible texts use Kenney Future (headings) or Kenney Future Narrow (everything else), from `Assets/Fonts`. Only the unused `VictoryPanel` still has legacy uGUI `Text`.
- Repo: `github.com/Ali-BenOtman/Match-3-Game`. Unity Cloud project: `MatchGame` (org `theirrelevant4`).
- Scenes (Build Settings order): `MainMenu` → `KeyboardHub` → `SampleScene` (the game). The menu's Play button loads the hub; the hub's Play button loads the game.
- Scene objects in `SampleScene` (from code): `GameBoard`, `ScoreManager`, `MoveManager`, `GameManager`, `LevelManager`, `InputManager`.
- Player Settings are still 1920×1080 landscape. The camera adapts to any aspect ratio (see `BoardCameraFit`), so this is not blocking. Default Orientation lives only on the Android/iOS tabs, which need those build modules installed; set it to Portrait when an Android build is made.

## Project map
| Area | Where | Role |
|---|---|---|
| Rules | `Assets/Scripts/Core/` (namespace `Match3.Core`, asmdef `Match3.Core`, no engine references) | `Match3Game`, board, match finding, gravity, goals, specials, ice and blocks, `BoardText` (start board from text), `CameraFit` (camera maths) |
| Progression rules | `Assets/Scripts/Core/Progression/` | `PlayerProgress`, `ProgressionPlan`/`ChapterPlan`, `ProgressSerializer` (save text `v2;keycaps;levelsCompleted;chapter;tasksDone;stars`; `v1` saves still load), `ProgressRepository` + `IProgressStore`, `KeyboardLayout` (5 rows × 15 units), `ClickSynth` (placeholder click sound) |
| Game views | `Assets/Scripts/Board/`, `Managers/`, `Tiles/`, `HUD/` | `GameBoard` (board view; plays core events through a table of `EventStep`s), `ObstacleLayer` (ice and block pictures), `SpecialEffectsView` (special marks and flashes), `AnimationTracker` (running-animation counter), `BoardCameraFit`, `GameManager`, `LevelManager`, input and HUD, `PauseMenu`, `SettingsPanel`, `GameSettings`, `GameSounds`, `ButtonSound` + `ButtonSoundPlayer` (button clicks, from `MainMenu`), `DriftingKeycaps` (moving background, a prefab on every screen), `MusicPlayer` (in `MainMenu`, survives scene changes) |
| Hub views | `Assets/Scripts/Progression/` | `ChapterData`, `ProgressionConfig` (ScriptableObjects), `PlayerPrefsProgressStore`, `KeyView`, `KeyboardView`, `KeyboardHubController`, `ChapterGalleryView` (Chapters screen), `LevelMapView`, `ChosenLevel`, `KeyClicker` (plays clicks), `TitleKeys` (main menu title) |
| Data | `Assets/Levels/`, `Assets/Progression/` | `LevelData` assets (10 levels + `Sandbox_4Match`), two `ChapterData` assets, one `ProgressionConfig` |
| Tests | `Assets/Tests/EditMode/` | EditMode tests for all of Core |

## Non-negotiable rules for Claude
1. **Never edit `.unity`, `.prefab`, `.asset` or `.meta` files directly.** Give me exact Inspector steps instead ("select X, drag Y into field Z"). I do all Unity wiring by hand; Claude cannot create objects or edit the Inspector.
2. **Do not rename `[SerializeField]` fields, and do not change their type,** without telling me first. Either silently breaks Inspector links.
3. No `UnityEditor` namespaces in runtime scripts (they break player builds). Editor code goes under an `Editor/` folder.
4. New code: no `FindFirstObjectByType`, no `GetComponent` in `Update`, no new singletons. Use serialized references.
5. Game rules live in **plain C# classes with no `UnityEngine` dependency** (namespace `Match3.Core`) with EditMode tests. MonoBehaviours are thin views over them.
6. **Scope lock.** Only build what is in today's goal. If you think something extra is worth adding, say so and ask — do not add it.
7. Smallest change that works. Show me which files you will touch before you touch them.
8. If you are not certain about something (an API, a Unity behaviour, why a bug happens), **say so plainly and tell me what to check or paste**. Do not guess.
9. Terminal commands: always state **which git branch** I should be on and **which terminal** (VS Code PowerShell or Git Bash) the command is for. Never commit to `main`; use a branch and a PR.
10. Every asset added gets a row in the **Asset log** below (source URL + license). No row, no asset.
11. **Claude cannot run the Unity tests while the editor has the project open** (lock file). Do not kill my Unity process. Ask me to run Window > General > Test Runner > EditMode > Run All and report the result, and never claim tests passed unless I said so.
12. Before suggesting a step is "the right next step", give an honest opinion and mention anything more important that is being skipped.

## How each session works
**I start with:** today's goal, what I did last, and anything broken (see "What to give Claude").
**Claude replies with:** plan (files to touch) → code → exact Inspector steps → exact test steps ("press Play, do X, you should see Y").
**I report back:** what happened, with the full console text if there is an error, and screenshots for wiring or layout problems.
**End of session:** commit on the working branch, update Status below. PR descriptions: plain and simple, no flair.

## What to give Claude (in order of value)
1. The goal in one sentence plus the "done when" test.
2. **Full console error text** — message, file and line, not a summary. Include the stack trace. (The `Error reason is 'NoSubscription'` line comes from Unity's AI features and is unrelated; ignore it.)
3. The current version of any script that is involved (paste the whole file, not a fragment).
4. A screenshot of the Inspector or Hierarchy when the problem is wiring or layout.
5. What you expected versus what happened, in one line each.
6. Time available. Claude must fit the work to that.

## Game rules
- A level has a list of **goals** (score, collect N of a colour, clear ice, clear blocks) and a **move limit**.
- **Win:** all goals complete, checked after the board has settled. A cascade on the winning move still counts.
- **Lose:** moves reach 0 with goals incomplete.
- **Bonus:** when a level is won with moves left, each leftover move gives bonus points (later: each leftover move creates a special piece that fires automatically).
- Invalid swap bounces back and costs no move. Input is locked while the board is moving.

**Progression (decided Dec 17, follows Royal Match):**
- Levels are played in order. **Winning the next level for the first time gives 1 keycap** (the currency; the 1 to 3 star score rating of a level is a separate thing, kept in the core and shown on the win panel). Replays, skipped levels and test levels (number above `playableLevelCount`, e.g. the sandbox) give nothing. `LevelData.oneStarScore` is unused; `twoStarScore` and `threeStarScore` feed the rating.
- Keycaps are one shared pool. They pay for the current chapter's **build tasks**, in order. A task places whole keyboard rows. The first task also repairs the keyboard body.
- When the last task of a chapter is built, a "Chapter complete" screen appears, then Continue moves to the next keyboard. Leftover keycaps carry over.
- Levels are **not** locked behind tasks.
- Current content: 2 chapters × 5 tasks × 1 keycap = 10 keycaps for 10 levels. Tasks: Case (no keys), Number row (row 0), Top letters (row 1), Home and bottom letters (rows 2 and 3), Space bar row (row 4).
- Flow: Main Menu → Hub → level → win → Hub (spend keycaps, then Play). The game scene starts on the player's next unplayed level.

## Scope
**MUST (the demo is not done without these)**
- ✅ Pure C# board core (`Match3.Core`) with EditMode tests.
- ✅ Animations: swap, fall, clear, invalid-swap bounce.
- ✅ Special pieces: 4-match (line clear), 5-match (colour bomb), L/T-match (bomb).
- ✅ Goal types: score, collect a colour, clear obstacles; obstacles: ice and ice blocks.
- ✅ 10 levels in data files.
- ✅ Progression: keyboard hub with keycaps, chapters and saved progress (placeholder art and sound).
- ◐ **Portrait, phone-first layout:** every scene fits tablet (3:4) and tall-phone (9:19.5) shapes in the editor (Dec 25); the win and lose panels were only viewed at 9:16; a visual polish pass is still to do.
- ✅ Win/lose popups reworked for the new flow (1 keycap per win, Continue and Main Menu lead to the hub).
- ◐ Polished UI; real SFX (per-switch key sounds, button clicks, board sounds, jingles) and music are in.
- ◐ WebGL build: built and tested on a real phone from a private itch.io page (Dec 18). Still to do: choose a compression setting, make the page public, add a GIF.
- ☐ README with architecture explanation and a GIF.

**SHOULD (cut first if behind)**
- Second obstacle type. Combos of two special pieces. Bot simulator with win-rate output per level. "Buy extra moves" on the lose screen. Android APK. Particles and score pop-ups. More chapters and levels. Reducing the singletons.

**STRETCH (only if everything above is done)**
- Lives (simple counter, no refill timer), coins, 2–3 boosters (hammer, shuffle). Editor level-authoring tool.

**NOT DOING:** roguelike meta-progression, multiplayer, real-money purchases, backend, localisation, 3D, real-time life refill timer.

## Testing aids (editor and development builds only)
- **Game scene:** `]` next level, `[` previous level, `R` restart the level. `LevelManager.startLevelIndex` (above 0) starts on a chosen position in the level list, overriding saved progress.
- **Sandbox levels:** `LevelData.startBoard` (text layout, top row first, `A`–`E` colours, `.` random) and `seed` (non-zero replays the same game; the seed is logged when a level starts). `LevelData.specialLayout` places specials on the start board (top row first: `R` row rocket, `C` column rocket, `B` bomb, `X` colour bomb, `.` nothing; the special keeps the colour of the piece in that cell). Example: `Sandbox_4Match`.
- **Hub scene:** `G` gives one keycap (as if the next level was won), `K` wipes the save.
- Save data lives in PlayerPrefs key `match3.progress`.

## Known issues (update as fixed)
- [fixed Dec 2] editor-only `using` lines break builds; failed swaps not undone; input not locked during cascades; win/lose race at the last move; starting board could contain matches; no shuffle; combo scoring unused.
- [fixed Dec 21] The game scene's singletons are gone: `GameBoard` raises events (`ScoreChanged`, `MovesChanged`, `LevelStarted`, `LevelWon`, `LevelLost`), and `ScoreManager`, `MoveManager`, `GameManager`, `LevelManager` and `InputManager` use serialized references. Restart starts the level again in place (no scene reload). New code must not add singletons (hub screens load and save progress through `ProgressRepository` each time).
- [fixed Dec 30] A win was saved only when the win panel appeared, so leaving from pause during the leftover-move bonus lost the keycap. The board now raises `WinDecided` and the win is saved then.
- **HUD is small.** The win and lose panels were restyled for portrait (Dec 30). The win panel shows the 1 to 3 star rating plus "+1 Keycap" or "Replay: no keycap" (layout fixed Dec 18). The lose panel has Restart and Main Menu (to the hub).
- **Hub polish:** empty key slots read as one solid slab, key labels are small and pale, the chapter-complete text wraps badly.
- [fixed Dec 18] Pixelation seen in the editor Game view: the WebGL build is sharp on a real phone, so it was only the editor panel.
- [fixed Dec 31] Swaps and matches were generated placeholders: the board, buttons and end of level now use recorded sounds.
- The level map does not scroll (about five levels per chapter fit).
- Not yet checked: win and lose panels at tablet and tall-phone shapes, notch safe area (native build only). Checked on a real phone Dec 18: WebGL load, sharpness, finger drag, audio, saving.

## Unity gotchas learned (give Claude's instructions accordingly)
- Objects must be created **inside the Canvas** (right-click Canvas → Create Empty / UI) to get a Rect Transform; a plain empty object next to the Canvas has no anchors or width/height.
- Anchor presets: hold **Alt + Shift** when clicking a preset to also set position and zero the offsets; otherwise type the offsets.
- Text objects must match the field type: script fields take TextMeshPro (`UI → Text - TextMeshPro`), not the legacy `Text`.
- Switching a field's type (e.g. `Text` to `TMP_Text`) empties it in the Inspector and in prefabs; reassign it.
- The default TMP font has no ★ glyph; write words instead of symbols in TMP text.
- Game view aspect presets must be added with Type = **Aspect Ratio** (not Fixed Resolution).
- A scene's Canvas Scaler: game scene 1080×1920 Screen Match Mode **Expand** (Dec 25); hub scene 1080×1920 Match 0 (width), so the 15-unit-wide keyboard is never cropped.
- A scene must be in Build Settings to load by name.

## Decisions log
| Date | Decision | Why |
|---|---|---|
| Dec 1 | Tween library: PrimeTween (free) | Allocation-free, works on Unity 6; DOTween is an acceptable alternative |
| Dec 2 | Scope is Royal Match / Candy Crush style (goals, specials, obstacles), not a score-only game | Matches the target company's games; core designed so new mechanics are cheap to add |
| Dec 2 | Level ends as soon as all goals are done; leftover moves become a bonus | Modern match-3 games end on goal completion and reward saved moves |
| Dec 2 | Core returns an ordered list of events (swap, clear, fall, spawn) that the view animates | Keeps logic testable and animation a thin layer |
| Dec 2 | Portrait, phone-first layout; WebGL link must play on a phone | Dream Games' games are mobile, recruiters may open the link on a phone |
| Dec 2 | Art and sound: mix of free CC0 packs and the applicant's/friend's own art | CC0 saves time; own art makes it more original. Every asset logged below |
| Dec 16 | Sandbox levels: a level can start from a text board and a fixed seed | Reproduce bugs and test special pieces on exact layouts |
| Dec 17 | No fixed deadline any more | Demo for GitHub; quality over speed. Keep `main` playable |
| Dec 17 | Progression theme: rebuild a mechanical keyboard (ASMR), replacing the level map. Keycaps pay for tasks that place keyboard rows; keys are the interactive focus | Distinctive; the keys are the satisfying, testable part; one hub screen is less UI than a map |
| Dec 17 | **1 keycap per first win of the next level; replays give nothing** (supersedes the Dec 2 "stars from score thresholds"; the currency was renamed from stars to keycaps on Dec 18) | Industry standard (Royal Match); keeps the economy simple and predictable |
| Dec 17 | Tasks are built in a fixed order; keycaps are one shared pool; levels are not locked behind tasks (confirmed Dec 21: stay unlocked for now); leftover keycaps carry over | Simplest model that matches Royal Match; changing it later is a small edit to `PlayerProgress` |
| Dec 17 | 2 chapters × 5 tasks × 1 keycap for the demo (matches the 10 existing levels) | Shows the chapter switch and a second sound set without needing more levels |
| Dec 17 | Different switch sound per chapter; keys play at a slightly random pitch (0.94–1.06) | The sound is the point of the game; pitch variation avoids repetition |
| Dec 17 | Save with PlayerPrefs, one versioned text line; each screen loads and saves through `ProgressRepository` | Works on WebGL and Android; no new singleton; bad saves are ignored safely |
| Dec 17 | Board camera is computed by `Match3.Core.CameraFit` (width limits tall phones, height limits landscape) | Works on phones and tablets without per-device code; unit tested |
| Dec 17 | Hub scripts use TextMeshPro; game scene stays on legacy Text for now | TMP is sharper on phones and the standard; avoids rewriting the working game UI mid-feature |
| Dec 17 | Unity wiring is done by hand by the applicant, not by Editor scripts | The applicant must understand every connection; Claude gives exact Inspector steps |
| Dec 17 | Placeholder key click is generated from maths (`ClickSynth`) until real recordings exist | No audio files means no license questions yet; real clips override it via `ChapterData.keyClick` |
| Dec 25 | The game scene's score, moves, goals, level name and panel texts use TextMeshPro (supersedes the Dec 17 "stays on legacy Text for now") | One text system for everything scripts write; sharper on phones |

## Placeholders in use (no asset files added yet, so no Asset log rows)
| Placeholder | Where | Replace by |
|---|---|---|
| Flat colour for empty key slots | `ChapterData` socket colour, drawn by `KeyView` | Slot art, if wanted |

## Asset log (source + license, one row per asset or pack)
| Asset | Used for | Source URL | License | Checked on |
|---|---|---|---|---|
| Puzzle Pack II, Kenney (only 5 tiles used: `tile{Blue,Green,Pink,Red,Yellow}_03.png`, byte-identical to the pack) | Board tiles | https://opengameart.org/content/puzzle-pack-2-795-assets | CC0 (License.txt in the pack) | 2026-12-29 |
| Keyboard_Tactile_1, StavSounds (`766625__stavsounds__keyboard_tactile_1.ogg`) | Chapter 1 key click | https://freesound.org/s/766625/ | CC0 | 2026-12-29 |
| Keyboard_Clicky_6, StavSounds (`766621__stavsounds__keyboard_clicky_6.ogg`) | Chapter 2 key click | https://freesound.org/s/766621/ | CC0 | 2026-12-29 |
| "GoodNight - Lofi" by migfus20 (`56._migfus20_-_goodnight.mp3`) | Background music | https://opengameart.org/content/goodnight-lofi | CC BY 4.0, **credit required** (in game, README and the itch page) | 2026-12-29 |
| UI Pack 2.0, Kenney (only `button_rectangle_depth_flat` in Green, Blue, Red and Grey, renamed `ui_button_{green,blue,red}.png` and `ui_panel.png`; plus the Blue `slide_horizontal_color` and `slide_hangle` and the Grey `slide_horizontal_grey`, renamed `ui_slider_{fill,handle,track}.png`; plus the Grey `button_square_depth_gradient`, 2x size, renamed `ui_keycap.png`, and the Grey `star`, 2x size, renamed `ui_star.png`) | Buttons, panels, sliders, keys, keyboard case and level map stars | https://kenney.nl/assets/ui-pack | CC0 (License.txt in the pack) | 2026-12-30 |
| Game Icons, Kenney (only white 2x `gear`, `cross` and `arrowLeft`, renamed `ui_icon_{gear,close,back}.png`) | Button icons | https://kenney.nl/assets/game-icons | CC0 (license.txt in the pack) | 2026-12-30 |
| Kenney Future and Kenney Future Narrow (from UI Pack 2.0, Kenney) | All game text: Future for headings and title keys, Narrow for the rest | https://kenney.nl/assets/ui-pack | CC0 (License.txt in the pack) | 2026-12-30 |
| Keyboard_Clicky_13, StavSounds (`766609__stavsounds__keyboard_clicky_13.ogg`) | Button click pool | https://freesound.org/s/766609/ | CC0 | 2026-12-31 |
| Keyboard_Clicky_2, StavSounds (`766617__stavsounds__keyboard_clicky_2.ogg`) | Button click pool | https://freesound.org/s/766617/ | CC0 | 2026-12-31 |
| Keyboard_Tactile_11, StavSounds (`766627__stavsounds__keyboard_tactile_11.ogg`) | Button click pool | https://freesound.org/s/766627/ | CC0 | 2026-12-31 |
| Keyboard_Tactile_8, StavSounds (`766639__stavsounds__keyboard_tactile_8.ogg`) | Button click pool | https://freesound.org/s/766639/ | CC0 | 2026-12-31 |
| Interface Sounds, Kenney (only `switch_004.ogg`, `click_002.ogg`, `error_006.ogg`, `glass_002.ogg` and `maximize_006.ogg`) | Bounced swap, match, bomb, colour bomb and rocket sounds | https://kenney.nl/assets/interface-sounds | CC0 (License.txt in the pack) | 2026-12-31 |
| Music Jingles, Kenney (only `jingles_NES04.ogg` and `jingles_NES00.ogg`) | Win and lose jingles | https://kenney.nl/assets/music-jingles | CC0 (License.txt in the pack) | 2026-12-31 |

## Status
- Day 1: **done.** Phase 1 fixes merged to `main` via PR #1 (Dec 2).
- Days 2–3: **done.** Pure C# core with tests, animations, special pieces (merged).
- Day 4 (Dec 3–4): **done.** Goals panel, collect-a-colour goals, ice, ice blocks (PRs #5 and #6).
- Day 5 (Dec 16): **done.** Levels 5–10 added, levels 2–4 retuned (PR #7).
- Dec 16–17: **done, merged as PR #8** (branch `portrait-layout`, deleted): sandbox levels with `BoardText`, responsive board camera, progression core, keyboard hub scene, wins saved and the win panel leads to the hub. The full loop Main Menu → Hub → level → win → Hub was tested by hand and works. All EditMode tests were green after the camera and progression core work; run them once more after the hub tests were added.
- Dec 18: **done** (PRs #10 to #13): README rewrite, currency renamed to keycaps with the 1 to 3 star rating kept separately, win panel layout, WebGL tested on a real phone, `docs/DECISIONS.md`.
- Dec 21: **done** (PRs #14 to #19):
  - `GameBoard` split up (968 to about 660 lines): `ObstacleLayer`, `AnimationTracker`, `GoalText` (core, tested), `SpecialEffectsView`, and an event-type table in place of the `PlayTurn` if/else chain.
  - `LevelData.specialLayout` places specials on a start board for testing (`BoardText.ApplySpecials`, tested).
  - Singletons removed from the game scene: the board raises events; managers use serialized references; Restart starts the level in place.
  - README rewrite and "stars" renamed to "keycaps" in the docs. 173 EditMode tests green.
- Dec 24: **done**: Chapters screen (fixes the hub lock-up after the last keyboard), level map with replay, pause menu, volume settings, swap and match sounds, saved stars. All EditMode tests green.
- Dec 24, later: keys can be pressed by sliding across the keyboard; README refreshed (PRs #26 and #27).
- Dec 25: main menu fixed: Settings works (volume sliders and Back), How to Play removed, portrait Canvas Scaler; game renamed **Clack Match** (title and Product Name).
- Dec 25: hub checked at 3:4 and 9:19.5 (hub, Chapters, level map, settings, chapter-complete panel); fixed the title and keycap count at the top and the chapter-complete panel. Main menu and game scene not yet checked at those shapes.
- Dec 25: game scene texts that scripts write moved to TextMeshPro; level name reads "Level N"; goals list larger; score stays on one line; lose panel's Main Menu label readable.
- Dec 25: game canvas set to Expand and the move counter moved under the pause button; main menu checked in tall and tablet shapes.
- Dec 29 and 30: **done** (PRs #33 to #36): real key click sounds, background music with credit, the fifth colour renamed to Pink, Kenney buttons, sliders and icons. All EditMode tests green.
- Dec 30, later: pause, win and lose panels got a box, a heading and the Kenney Future fonts; buttons tested by hand.
- Dec 30, later: HUD, hub, keys and main menu moved to the Kenney fonts; checked by hand through menu, hub and a level.
- Dec 30, later: the main menu title is ten pressable keys with the tactile click (`TitleKeys`, `KeyClicker`); title and hub keys tested by hand.
- Dec 30, later: keycap art on the hub keyboard, its case and the level map buttons; star pictures; Tactile keys recoloured pink. Checked by hand.
- Dec 30, later: special pieces drawn as whole tiles (white border; purple colour bomb). Kept code-drawn: no suitable art pack found. Checked on the sandbox level.
- Dec 31: button click pool, match, bounced swap, special piece and win/lose sounds; checked by hand.
- Dec 31: near-black background with drifting keycaps on every screen; checked by hand.
- **Next, in this order:**
  1. WebGL rebuild (try Gzip), public itch link with the music credit, README GIF and screenshots.
  2. SHOULD items: bot with win rates, second obstacle, special combos. Turning obstacles and special pieces into small classes behind interfaces would make new mechanics cheaper to add.
- **Open questions for the applicant:** ~~keep levels unlocked~~ decided Dec 21: keep them unlocked for now; revisit when there is content past 10 levels. How many chapters and levels beyond 2 × 5? Where will the real switch sounds come from?
