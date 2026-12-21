# Match-3 Keyboard

![Unity](https://img.shields.io/badge/Unity-6000.2-black?logo=unity)
![C#](https://img.shields.io/badge/C%23-game%20rules%20in%20plain%20C%23-512bd4)
![Tests](https://img.shields.io/badge/EditMode%20tests-168-brightgreen)

A mobile-style match-3 game where **winning levels rebuilds a broken mechanical keyboard, key by key, and every key you build clicks when you press it.**

<!-- TODO: add a GIF of a level and of the keyboard hub here, and the playable WebGL link, once the art pass is done. -->
> GIF and public playable link: coming after the art pass. A WebGL build already runs on a real phone.

It is a portfolio project with one main goal: **a codebase where new mechanics are cheap to add.** The rules are plain C# with unit tests, and the Unity code is a thin layer that draws what the rules report.

## The game

- **Core loop:** 8x8 board, drag to swap, cascades, automatic shuffle when no move is left.
- **Special pieces:** a 4-match makes a rocket (row or column), an L or T makes a bomb, a 5-match makes a colour bomb. Specials chain into each other, and two colour bombs swapped together clear the board.
- **Goals:** reach a score, collect N of a colour, break ice, break ice blocks. A level can combine several goals.
- **Obstacles:** ice under a cell (1 or 2 hits) and blocks that fill a cell (1 to 3 hits). Pieces fall around blocks and slide diagonally past them.
- **Fair endings:** the win is checked after the board settles, so a cascade on the last move still counts. Leftover moves turn into specials that fire as a bonus.
- **Levels as data:** 10 levels plus a sandbox level, all `ScriptableObject` assets.
- **Meta layer, the twist:** the first win of each next level earns 1 **keycap**. Keycaps pay for build tasks that put whole keyboard rows back. Two chapters, each a different keyboard with its own click sound. Progress is saved.
- **Phone-first:** portrait layout, a board camera that fits any aspect ratio, drag input that works with a finger.

## Architecture

```mermaid
flowchart LR
    subgraph Core["Match3.Core  (plain C#, no UnityEngine, unit tested)"]
        G["Match3Game<br/>rules, turns, goals"]
        E["TurnResult<br/>ordered BoardEvents"]
        G --> E
    end
    subgraph Unity["Unity views  (thin)"]
        I["InputManager<br/>drag to swap request"]
        B["GameBoard<br/>plays events"]
        O["ObstacleLayer<br/>ice, blocks"]
        S["SpecialEffectsView<br/>marks, flashes"]
        A["AnimationTracker"]
    end
    I -->|"TrySwap(a, b)"| B
    B -->|"TrySwap"| G
    E -->|"events"| B
    B --> O
    B --> S
    B --> A
```

```
Assets/Scripts/
  Core/            Match3.Core: the rules. No UnityEngine reference (enforced by the assembly definition).
    Progression/   Keycaps, chapters, save format, keyboard layout, click-sound maths
  Board/           GameBoard plus the small view classes it delegates to
  Managers/ Tiles/ HUD/   Input, level loading, win and lose panels, HUD
  Progression/     Unity side of the keyboard hub (ScriptableObjects, views)
Assets/Tests/EditMode/     168 tests for the core
```

**The core never knows about Unity.** `Match3.Core` has `noEngineReferences` turned on, so the compiler refuses any `UnityEngine` use. That is what lets the rules run in plain unit tests, and it would let a bot play levels without opening the editor.

**The core returns events, the view plays them.** `Match3Game.TrySwap(a, b)` finishes the whole turn instantly and returns a `TurnResult` holding an ordered list of events (`SwapEvent`, `ClearEvent`, `FallEvent`, `IceHitEvent`, ...). `GameBoard` looks each event up in a small table (`RegisterEventSteps`) and plays it as animation. The rules never wait for an animation, and the animation never decides a rule.

**One turn, in order:**
1. The swap must be adjacent and make a match (or involve a special). Otherwise it is refused and costs nothing.
2. `ResolveCascades` loops: find matches, fire specials (a special caught in another's blast fires too), clear cells, hit ice and blocks, create new specials, then `Gravity.Settle` drops pieces and refills. It repeats until the board is stable.
3. Only then are goals checked: all complete is a win, no moves left is a loss.

**Randomness is injected.** The core takes an `IRandom` (a seeded `XorShiftRandom` in the game, scripted values in tests), so every turn is reproducible. The seed of each level is logged, and a level can pin a seed and a starting board to replay a bug exactly.

**Progression is plain C# too.** `PlayerProgress`, `ProgressionPlan` and `ProgressSerializer` hold the rules for earning keycaps, spending them and saving (`v1;keycaps;levelsCompleted;chapter;tasksDone`). Storage sits behind `IProgressStore`, with `PlayerPrefs` as one implementation. A damaged or outdated save is rejected and the game starts fresh.

### Adding things

| To add | Touch |
|---|---|
| **A level** | Create > Match3 > Level Data, fill in moves, goals and the text layouts for ice and blocks, add it to the `LevelManager` list. No code. |
| **A goal type** | A `Goal` subclass, a `GoalKind` value and `GoalSpec` helper, one case in `Goal.Create`, one case in `GoalText.Line`, and the mapping in `LevelData.ToConfig`. The game loop does not change, because goals receive notifications (`OnPieceCleared`, `OnIceBroken`, ...) and report their own progress. |
| **A new kind of event** | A `BoardEvent` subclass in the core, emit it in `Match3Game`, then one line in `GameBoard.RegisterEventSteps` and its handler. |

## Tests

168 EditMode tests in `Assets/Tests/EditMode` cover matching, gravity and refill, special pieces and their chains, ice, blocks, goals, turn order, shuffling, camera fitting, board text parsing, goal wording, progression and saving. Run them in Unity: Window > General > Test Runner > EditMode > Run All.

## Design decisions

The reasoning behind the main choices, with the alternatives that were rejected, is in [docs/DECISIONS.md](docs/DECISIONS.md). It includes how the 968-line `GameBoard` was split up step by step.

## Honest gaps and roadmap

- **Not yet extensible enough:** goals and levels are cheap to add, but new obstacle types and special pieces still mean editing `switch` statements in the core and the view. Turning them into small classes behind an interface is the next architecture step.
- **Singletons:** `GameManager`, `LevelManager`, `ScoreManager`, `MoveManager` and `GameBoard` are still singletons. Replacing them with events and serialized references is planned.
- **Art, sound and UI are placeholders.** Key clicks are generated from maths. The HUD and panels still need a portrait polish pass. The tile art is temporary, and its source and license are still being tracked down; this is to be settled or replaced before the project is shared publicly.
- **Planned:** a bot that plays levels and reports win rates, a second obstacle, combos of two specials, more chapters.
- **Build:** a WebGL build works on a real phone (touch drag, audio and saving checked). It is about 64 MB because compression is off for now.

## Tech

Unity 6 (6000.2.8f1), C#, URP 2D, [PrimeTween](https://github.com/KyryloKuzyk/PrimeTween) for animation, TextMeshPro in the hub, Unity Test Framework.

## Controls and testing keys

Drag a tile towards a neighbour to swap. In the editor and development builds only: `]` next level, `[` previous level, `R` restart. In the hub: `G` gives a keycap, `K` wipes the save. Levels can start from a text board and a fixed seed (the `startBoard` and `seed` fields of a level) and can place special pieces on it with `specialLayout` (`R` row rocket, `C` column rocket, `B` bomb, `X` colour bomb), see `Sandbox_4Match`.
