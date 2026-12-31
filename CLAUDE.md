# CLAUDE.md

Instructions for AI assistants working in this repository. See also [README.md](README.md), [CONTRIBUTING.md](CONTRIBUTING.md) and [docs/DECISIONS.md](docs/DECISIONS.md).

## Project
Clack Match: a match-3 game where winning levels rebuilds a mechanical keyboard. Unity 6000.2.8f1, C#, URP 2D, PrimeTween, TextMeshPro.

## Architecture
- `Assets/Scripts/Core/` (assembly `Match3.Core`): all game and progression rules in plain C#, with `noEngineReferences` on.
- `Match3Game.TrySwap` resolves a whole turn and returns an ordered list of events. `GameBoard` animates them, so timing never changes a rule.
- `Board/`, `Managers/`, `HUD/`, `Tiles/`, `Progression/`: MonoBehaviours and view classes on top of the core.
- Views learn what happened through C# events and serialized references.
- Levels and keyboard chapters are ScriptableObjects. Randomness is injected through `IRandom`.
- `Assets/Scripts/Tools/` (assembly `Match3.Tools`, editor only): a bot that plays levels, run from `Assets/Editor/`.
- `Assets/Tests/EditMode/`: tests for the core and the bot, also run by `ci/Match3.Core.Tests`.

## Rules
1. Never edit `.unity`, `.prefab`, `.asset` or `.meta` files. Give exact Inspector steps instead.
2. Do not rename or retype a `[SerializeField]` field without saying so first.
3. No `UnityEditor` namespace in runtime code. Editor code goes under an `Editor/` folder.
4. Game rules stay in `Match3.Core`, which stays free of Unity, and come with tests.
5. No new singletons, no `FindFirstObjectByType`, no `GetComponent` in `Update`.
6. Build only what was asked. Suggest extras instead of adding them.
7. List the files to touch before changing them.
8. Say when something is uncertain. Never invent results or measurements.
9. One branch per task. Never push to `main`, force-push or merge.
