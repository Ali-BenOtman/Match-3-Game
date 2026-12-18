# Engineering decisions

Each entry: the problem, what was decided, what was rejected, and the trade-off. New decisions go at the bottom.

## 1. The rules live in a Unity-free core
**Problem:** Game rules mixed with MonoBehaviours are hard to test and slow to change.
**Decision:** All rules are plain C# in `Match3.Core`, in an assembly with `noEngineReferences` turned on, so the compiler rejects any `UnityEngine` use. Unity scripts are thin views.
**Rejected:** Rules inside MonoBehaviours (needs Play Mode to test).
**Trade-off:** Some mapping code between core types and Unity objects. In return the rules run in fast EditMode tests (160 at the time of writing) and could run in a bot.

## 2. The core returns events; the view animates them
**Problem:** Animation timing must not decide game rules.
**Decision:** `Match3Game.TrySwap` returns an ordered list of events (swap, clear, fall, spawn, ice hit, ...). `GameBoard` plays them. The core finishes the whole turn instantly.
**Rejected:** The core calling the view, or the rules waiting on animations.
**Trade-off:** The view must keep its own tile grid in step with the events.

## 3. Goals are small classes behind one base class
**Problem:** New goal types (collect, ice, blocks) should not touch the game loop.
**Decision:** An abstract `Goal` with notification methods (`OnPieceCleared`, `OnIceBroken`, ...). A new goal type is one subclass plus one line in `Goal.Create`.
**Trade-off:** The game loop calls every goal for every event, which is cheap on an 8x8 board.

## 4. Randomness is injected
**Problem:** Random boards make tests flaky and bugs hard to reproduce.
**Decision:** The core takes an `IRandom`. The game uses a seeded `XorShiftRandom` (the seed is logged); tests script exact values.
**Trade-off:** One more constructor argument.

## 5. Levels are data
**Decision:** Levels are `LevelData` ScriptableObjects (moves, goals, ice and block layouts as text). An optional start board and fixed seed replay an exact game for debugging. The core reads a plain `LevelConfig`, never the ScriptableObject.
**Trade-off:** Text layouts are easy to read and diff but have no visual editor yet.

## 6. Wins and cascades: checked after the board settles
**Decision:** Goals are checked only when the board is stable, so a cascade on the last move still counts. Leftover moves become specials that fire as a bonus.
**Rejected:** Ending the level the moment the goal is reached mid-cascade (cuts off the player's reward).

## 7. Progression is also plain C#, saved as one text line
**Decision:** `PlayerProgress`, `ProgressionPlan` and `ProgressSerializer` hold the rules. Saving sits behind `IProgressStore`; `PlayerPrefs` is one implementation. The format is `v1;keycaps;levelsCompleted;chapter;tasksDone`. Bad or outdated saves are rejected and the game starts fresh.
**Rejected:** A singleton progress manager (hidden global state); each screen loads and saves through the repository instead.

## 8. Two different "stars", kept separate (Dec 2026)
**Problem:** The code used the word "stars" for two ideas: the 1 to 3 score rating of a level, and the currency that pays for keyboard parts.
**Decision:** The currency is called **keycaps** (`PlayerProgress.Keycaps`). Stars stay as the per-level rating, computed in the core from the score. A first win of the next level gives exactly 1 keycap; replays give none. The win panel shows both.
**Research behind it:** Royal Match and Gardenscapes give one currency star per level and spend it on rebuilding tasks. Royal Kingdom's official help says its levels give *potions* instead (the amount varies). A 1 to 3 rating is a Candy Crush idea. Our game combines the two on purpose.
**Kept for compatibility:** `ChapterData.BuildTask.starCost` and `KeyboardHubController.starsText` keep their old names, because renaming serialized fields would silently break assets and scene links.
**Not done yet:** variable keycap rewards per level, and "buy extra moves" on the lose screen (needs a coin economy).
