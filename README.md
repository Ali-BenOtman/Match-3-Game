<div align="center">

# Clack Match

**Win levels. Rebuild a broken mechanical keyboard. Every key you build clicks when you press it.**

![Unity](https://img.shields.io/badge/Unity-6000.2-black?logo=unity)
![C#](https://img.shields.io/badge/C%23-pure%20game%20core-512bd4)
![Tests](https://img.shields.io/badge/EditMode%20tests-183-brightgreen)
![Status](https://img.shields.io/badge/art%20pass-in%20progress-orange)

[The game](#-the-game) · [Architecture](#-architecture) · [Adding content](#-adding-content) · [Run it](#-run-it) · [Design decisions](docs/DECISIONS.md)

</div>

---

A mobile-style match-3 built as a portfolio project with one main goal: **a codebase where new content and mechanics are cheap to add.** The rules are plain C# with unit tests, and Unity is a thin layer that draws what the rules report.

> **Work in progress:** the game is fully playable and has its sounds, but the art is still simple. Screenshots, a GIF and a playable web link come with the art pass.

## 🎮 The game

| | |
|---|---|
| **Board** | 8×8, drag to swap, cascades, automatic shuffle when no move is left |
| **Special pieces** | 4 in a line makes a rocket, an L or T makes a bomb, 5 in a line makes a colour bomb. Specials chain into each other |
| **Goals** | Reach a score, collect a colour, break ice, break blocks, or several at once |
| **Obstacles** | Ice under a cell (1 or 2 hits) and blocks that fill a cell (1 to 3 hits) |
| **Fair endings** | A cascade on the last move still counts. Leftover moves become bonus specials |
| **Keyboard hub** | The first win of each new level earns a **keycap**, which pays to rebuild the keyboard row by row |
| **Chapters** | Each keyboard is a chapter with its own colours and click sound, and can be revisited |
| **Level map** | Every chapter's levels on a winding path, replayable, with your best 1 to 3 stars |
| **Menus** | Pause, resume, leave to the hub, music and sound sliders |

```mermaid
flowchart LR
    H["⌨️ Keyboard hub"] -->|Play| L["🧩 Level"]
    L -->|win: +1 keycap| H
    H -->|spend keycaps| K["Build keys"] --> H
    H -->|Chapters| C["All keyboards"] -->|Select| M["Level map"] -->|replay| L
```

## 🏗 Architecture

```mermaid
flowchart LR
    I["InputManager<br/>drag to swap"] -->|TrySwap| B["GameBoard<br/>plays events"]
    B -->|TrySwap| G
    subgraph Core["Match3.Core: plain C#, unit tested"]
        G["Match3Game<br/>rules, turns, goals"] --> E["TurnResult<br/>ordered events"]
    end
    E --> B
    B -.->|C# events| U["HUD, sounds,<br/>win and lose panels"]
```

**The core never knows about Unity.** Its assembly has `noEngineReferences` turned on, so the compiler refuses any `UnityEngine` use. The rules run in plain unit tests.

**The core returns events, the view plays them.** `Match3Game.TrySwap(a, b)` resolves the whole turn at once and returns an ordered list of events (swap, clear, fall, ice hit and so on). `GameBoard` looks each one up in a small table and animates it. The rules never wait for an animation, and the animation never decides a rule.

**Turns are reproducible.** The core takes its randomness through `IRandom`. Each level's seed is logged, and a level can fix a seed and a starting board to replay a bug exactly.

**No singletons in the game scene.** The board announces what happened through C# events. The HUD, sounds and panels listen through references set in the Inspector.

**Progression is plain C# too.** Keycaps, chapters, stars and the versioned save format are tested rules. Storage sits behind `IProgressStore`. Old saves still load, and damaged ones are ignored safely.

<details>
<summary><b>Folder layout</b></summary>

```
Assets/Scripts/
  Core/           Match3.Core: the rules, no UnityEngine
    Progression/  keycaps, chapters, stars, save format, keyboard layout
  Board/          GameBoard and the view classes it delegates to
  Managers/       input, level loading, win and lose panels
  HUD/ Tiles/     on-screen counters, pause menu, settings, sounds
  Progression/    keyboard hub, chapters screen, level map
Assets/Tests/EditMode/   tests for the core
```
</details>

## ➕ Adding content

| To add | What it takes |
|---|---|
| **A level** | Create a Level Data asset (moves, goals, text layouts for ice and blocks) and add it to the level list. No code |
| **Keyboard build tasks** | Edit the chapter asset: rows to add and keycap cost. No code |
| **A goal type** | A `Goal` subclass plus a few small registrations. The game loop does not change |
| **A new board event** | An event class in the core, then one table line and a handler in `GameBoard` |

## ✅ Tests

183 EditMode tests cover matching, gravity and refill, special pieces and chains, obstacles, goals, turn order, shuffling, camera fitting, progression and saving.

In Unity: **Window → General → Test Runner → EditMode → Run All**.

## ▶ Run it

1. Open the project in **Unity 6000.2.8f1**.
2. Open `Assets/Scenes/MainMenu` and press Play.
3. Drag a tile towards a neighbour to swap.

<details>
<summary><b>Testing shortcuts (editor and development builds)</b></summary>

- In a level: `]` next, `[` previous, `R` restart.
- In the hub: `G` gives a keycap, `K` **wipes the save**.
- A level can start from a text board (`startBoard`), a fixed `seed` and placed specials (`specialLayout`). See `Sandbox_4Match`.
</details>

## 🗺 Honest gaps and roadmap

- **Art** is simple: the special pieces and ice are drawn in code.
- **Obstacles and special pieces** still live in `switch` statements. Turning them into small classes behind an interface is the next architecture step.
- **Screen sizes:** the layouts were checked in the Unity editor at tablet and tall-phone shapes, not on real devices, and the win and lose panels only at 9:16.
- **Web build:** an earlier version ran on a real phone. It needs rebuilding with compression.
- **Planned:** more kinds of build tasks (columns, single keys), special-piece combos, more chapters, and a bot that plays levels and reports win rates.

## 🎵 Credits

- Music: ["GoodNight - Lofi"](https://opengameart.org/content/goodnight-lofi) by migfus20, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- Tiles: Kenney, [Puzzle Pack II](https://opengameart.org/content/puzzle-pack-2-795-assets), CC0
- Buttons, panels and sliders: Kenney, [UI Pack](https://kenney.nl/assets/ui-pack), CC0
- Button icons: Kenney, [Game Icons](https://kenney.nl/assets/game-icons), CC0
- Keyboard sounds: StavSounds ([766625](https://freesound.org/s/766625/), [766621](https://freesound.org/s/766621/), [766609](https://freesound.org/s/766609/), [766617](https://freesound.org/s/766617/), [766627](https://freesound.org/s/766627/), [766639](https://freesound.org/s/766639/)), CC0
- Game sounds: Kenney, [Interface Sounds](https://kenney.nl/assets/interface-sounds) and [Music Jingles](https://kenney.nl/assets/music-jingles), CC0
- Fonts: Kenney Future, from the UI Pack, CC0

## 🧰 Built with

Unity 6, C#, URP 2D, [PrimeTween](https://github.com/KyryloKuzyk/PrimeTween), TextMeshPro, Unity Test Framework.
