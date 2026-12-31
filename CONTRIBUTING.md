# Contributing

## Setup
Open the project in **Unity 6000.2.8f1**, open `Assets/Scenes/MainMenu` and press Play.

## Tests
- In Unity: **Window → General → Test Runner → EditMode → Run All**.
- Without Unity (.NET 8): `dotnet test ci/Match3.Core.Tests/Match3.Core.Tests.csproj`

GitHub Actions runs the second command on every pull request to `main`. It compiles the core, the bot and their tests only, so the Unity scripts are checked by opening the project and playing.

## Branches and pull requests
- Branch from `main` and open a pull request. Do not commit to `main` directly.
- Name the branch by kind: `feature-`, `fix-`, `refactor-`, `perf-`, `chore-` or `ci-`, for example `fix-web-page-size`.
- Keep commits small, each with a message that says what changed.

## Review checklist
- Game rules are in `Match3.Core`, with tests. MonoBehaviours only show and forward.
- No `UnityEditor` namespace outside an `Editor/` folder.
- No new singletons; use serialized references and events.
- Renamed or retyped `[SerializeField]` fields are called out, because they break Inspector links.
- New assets have a licence that allows their use, and are listed in the README credits.
