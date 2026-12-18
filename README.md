# Match-3 Keyboard

A mobile-style match-3 game in Unity (C#) where winning levels rebuilds a broken mechanical keyboard, key by key, and every key you build clicks when you press it.

> GIF and playable WebGL link: coming soon.

Built as a portfolio project. The goal was a game where **new mechanics are cheap to add**, so the rules are plain C# with unit tests and the Unity code is a thin layer on top.

## What it has

- 8x8 board, swap by dragging, cascades, shuffle when no move is left
- Special pieces: 4-match makes a rocket (row or column), L/T-match makes a bomb, 5-match makes a colour bomb. Specials chain into each other, and two colour bombs swapped together clear the board.
- Goals per level: reach a score, collect N of a colour, break ice, break ice blocks. A level can combine several goals.
- Obstacles: ice under a cell (1 or 2 hits) and blocks that fill a cell (1 to 3 hits). Pieces fall around blocks and slide diagonally past them.
- Win is checked after the board settles, so a cascade on the last move still counts. Leftover moves turn into specials that fire as a bonus.
- 10 levels stored as data (ScriptableObjects), plus a sandbox level for testing.
- Progression: winning the next level for the first time gives 1 star. Stars pay for build tasks that place keyboard rows. Two chapters, each a different keyboard with its own click sound. Progress is saved.
- Responsive board camera (phone portrait, tablet, landscape).

## Architecture

```
Assets/Scripts/
  Core/             Match3.Core: the rules. No UnityEngine reference (enforced by the assembly definition).
    Progression/    Stars, chapters, save format, keyboard layout, click-sound maths
  Board/ Managers/ Tiles/ HUD/   Unity views: thin MonoBehaviours over the core
  Progression/      Unity side of the keyboard hub (ScriptableObjects, views)
Assets/Tests/EditMode/           Tests for the core
```

**The core never knows about Unity.** `Match3.Core` has `noEngineReferences` turned on, so the compiler refuses any `UnityEngine` use. That is what lets the rules run in plain unit tests, and it would let a bot play levels without opening the editor.

**The core returns events, the view plays them.** `Match3Game.TrySwap(a, b)` returns a `TurnResult` holding an ordered list of events (`SwapEvent`, `ClearEvent`, `FallEvent`, `SpawnEvent`, `IceHitEvent`, ...). `GameBoard` reads that list and animates it. The rules never wait for an animation, and the animation never decides a rule.

**One turn, in order:**
1. The swap must be adjacent and make a match (or involve a special). Otherwise it is refused and costs nothing.
2. `ResolveCascades` loops: find matches, fire any specials (a special caught in another's blast fires too), clear cells, hit ice and blocks, create new specials, then `Gravity.Settle` drops pieces and refills. It repeats until the board is stable.
3. Only then are goals checked: all complete is a win, no moves left is a loss.

**Adding a goal type** means one new `Goal` subclass and one line in `Goal.Create`. Goals receive notifications (`OnPieceCleared`, `OnIceBroken`, ...) and report their own progress, so the game loop does not change.

**Levels are data.** A `LevelData` asset holds moves, goals and text layouts for ice and blocks. An optional `startBoard` text and fixed `seed` replay an exact game, which makes bugs and special-piece cases reproducible. `LevelData.ToConfig` converts it to the core's `LevelConfig`.

**Randomness is injected.** The core takes an `IRandom` (a seeded `XorShiftRandom` in the game, scripted values in tests), so every turn is deterministic and testable.

**Progression is also plain C#.** `PlayerProgress`, `ProgressionPlan` and `ProgressSerializer` hold the rules for earning stars, spending them and saving (`v1;stars;levelsCompleted;chapter;tasksDone`). A bad or outdated save is rejected and the game starts fresh. Storage sits behind `IProgressStore`; Unity's `PlayerPrefs` is one implementation.

## Design decisions

The reasoning behind the main choices, with the alternatives that were rejected, is in [docs/DECISIONS.md](docs/DECISIONS.md).

## Tests

EditMode tests in `Assets/Tests/EditMode` cover matching, gravity, special pieces, ice, blocks, goals, turn order, shuffling, camera fitting, board text parsing, progression and saving. Run them in Unity: Window > General > Test Runner > EditMode > Run All.

## Known gaps

- The `GameBoard` view class is large and some manager scripts are singletons. Reducing both is planned.
- UI is placeholder and laid out mostly for landscape; a portrait polish pass is next.
- Key clicks are generated placeholder sounds; real recordings are not added yet.
- A WebGL build runs on a real phone (sharp, touch drag, audio and saving work). Not yet tested on tablets or very tall phones, and the build is large (about 64 MB, uncompressed).

## Tech

Unity 6 (6000.2.8f1), C#, URP 2D, PrimeTween for animation, TextMeshPro in the hub, Unity Test Framework.

## Controls

Drag a tile towards a neighbour to swap. In the editor: `]` next level, `[` previous level, `R` restart. In the hub: `G` gives a star, `K` wipes the save.
