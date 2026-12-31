<div align="center">

# Clack Match

**A match-3 puzzle where winning levels rebuilds a mechanical keyboard, and every key you build clicks when you press it.**

### [▶ Play it in your browser](https://m0nlo.itch.io/clack-match)

![Unity](https://img.shields.io/badge/Unity-6000.2-black?logo=unity)
![C#](https://img.shields.io/badge/C%23-engine--free%20core-512bd4)
[![Tests](https://github.com/Ali-BenOtman/Match-3-Game/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/Ali-BenOtman/Match-3-Game/actions/workflows/tests.yml)

[Screenshots](#-screenshots) · [The game](#-the-game) · [Architecture](#-architecture) · [Engineering highlights](#-engineering-highlights) · [Run it](#-run-it) · [Design decisions](docs/DECISIONS.md)

</div>

---

## 📸 Screenshots

| Main menu | Keyboard hub | Chapters | Level map |
|:---:|:---:|:---:|:---:|
| <img src="docs/images/menu.png" width="200" alt="Main menu with the title spelled in keycaps"> | <img src="docs/images/hub.png" width="200" alt="Keyboard hub with a partly built pink keyboard"> | <img src="docs/images/chapters.png" width="200" alt="Chapters screen with one keyboard locked"> | <img src="docs/images/level-map.png" width="200" alt="Level map with star ratings"> |

| Level | Special pieces | Level won |
|:---:|:---:|:---:|
| <img src="docs/images/level.png" width="200" alt="A level with ice blocks"> | <img src="docs/images/specials.png" width="200" alt="Colour bomb, bomb and rockets on a test board"> | <img src="docs/images/win.png" width="200" alt="Win panel with the star rating"> |

## 🎮 The game

| | |
|---|---|
| **Board** | 8×8, drag to swap, cascades, automatic shuffle when no move is left |
| **Special pieces** | 4 in a line makes a rocket, an L or T makes a bomb, 5 in a line makes a colour bomb. Specials chain into each other |
| **Goals** | Reach a score, collect a colour, break ice, break blocks, or several at once |
| **Obstacles** | Ice under a cell (1 or 2 hits) and blocks that fill a cell (1 to 3 hits) |
| **Fair endings** | A cascade on the last move still counts. Leftover moves turn into bonus specials |
| **Keyboard hub** | The first win of each new level earns a **keycap**, which pays to rebuild the keyboard |
| **Chapters** | Each keyboard is a chapter with its own colours and switch sound |
| **Level map** | Replay any unlocked level, with your best 1 to 3 stars |

```mermaid
flowchart LR
    H["⌨️ Keyboard hub"] -->|Play| L["🧩 Level"]
    L -->|win: +1 keycap| H
    H -->|spend keycaps| K["Build keys"] --> H
    H -->|Chapters| C["All keyboards"] -->|Select| M["Level map"] -->|replay| L
```

## 🏗 Architecture

The rules are plain C#. Unity is a thin layer that sends input in and draws what the rules report.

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

- **The core cannot use Unity.** Its assembly has `noEngineReferences` on, so the compiler rejects any `UnityEngine` use.
- **A turn is resolved at once, then animated.** `Match3Game.TrySwap(a, b)` returns an ordered list of events (swap, clear, fall, ice hit and so on). `GameBoard` looks each one up in a table and animates it. Animation timing can never change a rule.
- **Randomness is injected** through `IRandom`. Each level logs its seed, so a game can be replayed exactly.
- **Listeners, not singletons.** The board announces what happened through C# events. The HUD, sounds and panels subscribe through references set in the Inspector.
- **Content is data.** Levels and keyboard chapters are ScriptableObjects.

<details>
<summary><b>Folder layout</b></summary>

```
Assets/Scripts/
  Core/           Match3.Core: the rules, no UnityEngine
    Progression/  keycaps, chapters, stars, save format, keyboard layout
  Board/          GameBoard and the view classes it delegates to
  Managers/       input, level loading, win and lose panels
  HUD/ Tiles/     counters, pause menu, settings, sounds, background
  Progression/    keyboard hub, chapters screen, level map, keys
  Tools/          Match3.Tools: the level bot, editor only
Assets/Editor/           the Simulate all levels menu
Assets/Tests/EditMode/   tests for the core and the bot
docs/DECISIONS.md        why things are built the way they are
```
</details>

## 🔧 Engineering highlights

| Problem | What the code does |
|---|---|
| Leaving from the pause menu during the end-of-level animation lost the reward | The win is saved when the rules **decide** it (`WinDecided`), not when the panel appears |
| Saves must survive updates to the game | A versioned one-line save format: old versions still load, damaged data is ignored |
| Storage should be replaceable and testable | Progress goes through `IProgressStore`, so the rules are tested without `PlayerPrefs` |
| Phones and tablets have very different shapes | Camera framing is pure maths in the core (`CameraFit`), with unit tests |
| Sliding across keys distorted clicks still playing | Clicks take turns on several audio sources (`KeyClicker`) |
| A button that loads a scene cut off its own click | One click player survives scene changes; buttons only announce that they were pressed |
| Bugs on a random board are hard to reproduce | A level can fix its seed, starting board and special pieces |

Every significant choice, with what was rejected and the trade-off, is in [docs/DECISIONS.md](docs/DECISIONS.md).

## ➕ Adding content

| To add | What it takes |
|---|---|
| **A level** | A Level Data asset (moves, goals, text layouts for ice and blocks) added to the level list. No code |
| **A keyboard chapter** | A chapter asset (colours, switch sound, build tasks), its levels, and a slot for it on the Chapters screen. No code |
| **A goal type** | A `Goal` subclass and a few small registrations. The game loop does not change |
| **A new board event** | An event class in the core, then one table line and a handler in `GameBoard` |

## 🤖 Level bot

**Match3 → Simulate all levels** has a greedy bot play each level 200 times with fixed seeds, and writes the win rate and median moves to [docs/LEVEL_BALANCE.md](docs/LEVEL_BALANCE.md).

In the first report the bot won between 85% and 99.5% of games on every level, and levels 1 to 5 were flagged as possibly too easy. It only looks at the first clear of each swap, so its numbers compare levels and do not predict how a person will do.

## ✅ Tests

191 EditMode tests cover matching, gravity and refill, special pieces and chains, obstacles, goals, turn order, shuffling, camera fitting, progression, saving and the level bot.

In Unity: **Window → General → Test Runner → EditMode → Run All**.

They also run without Unity, with `dotnet test ci/Match3.Core.Tests/Match3.Core.Tests.csproj`. GitHub Actions does that on every pull request and on every push to `main`. See [CONTRIBUTING.md](CONTRIBUTING.md).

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

## 🗺 Known limits and next steps

- Special pieces are handled in `switch` statements and obstacle hits are written directly in `Match3Game`. With four specials and two obstacles that stays readable; adding more would justify small classes behind an interface.
- The special pieces and ice are drawn in code and could use real art.
- Layouts were checked in the Unity editor at tablet and tall-phone shapes, not on a range of real devices.
- Planned: more kinds of build tasks, special-piece combos, more chapters, and a bot that looks further ahead than one clear.

## 🎵 Credits

- Music: ["GoodNight - Lofi"](https://opengameart.org/content/goodnight-lofi) by migfus20, [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)
- Tiles: Kenney, [Puzzle Pack II](https://opengameart.org/content/puzzle-pack-2-795-assets), CC0
- Keys, buttons, panels, sliders, stars and fonts: Kenney, [UI Pack](https://kenney.nl/assets/ui-pack), CC0
- Button icons: Kenney, [Game Icons](https://kenney.nl/assets/game-icons), CC0
- Keyboard sounds: StavSounds ([766625](https://freesound.org/s/766625/), [766621](https://freesound.org/s/766621/), [766609](https://freesound.org/s/766609/), [766617](https://freesound.org/s/766617/), [766627](https://freesound.org/s/766627/), [766639](https://freesound.org/s/766639/)), CC0
- Game sounds: Kenney, [Interface Sounds](https://kenney.nl/assets/interface-sounds) and [Music Jingles](https://kenney.nl/assets/music-jingles), CC0

## 📄 Licence

The code is under the [MIT licence](LICENSE). Music, art, fonts, sounds and third-party packages keep their own licences; see Credits above for the assets.

## 🧰 Built with

Unity 6, C#, URP 2D, [PrimeTween](https://github.com/KyryloKuzyk/PrimeTween), TextMeshPro, Unity Test Framework.
