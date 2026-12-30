# Engineering decisions

Each entry: the problem, what was decided, what was rejected, and the trade-off. New decisions go at the bottom.

## 1. The rules live in a Unity-free core
**Problem:** Game rules mixed with MonoBehaviours are hard to test and slow to change.
**Decision:** All rules are plain C# in `Match3.Core`, in an assembly with `noEngineReferences` turned on, so the compiler rejects any `UnityEngine` use. Unity scripts are thin views.
**Rejected:** Rules inside MonoBehaviours (needs Play Mode to test).
**Trade-off:** Some mapping code between core types and Unity objects. In return the rules run in fast EditMode tests (173 at the time of writing) and could run in a bot.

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

## 9. WebGL build: portrait canvas, no compression for now (Dec 2026)
**Problem:** The default WebGL page uses a landscape 960 x 600 canvas, which cut off the portrait hub on desktop browsers. Compressed WebGL builds also need the right server headers, and it was unclear how the hosting site serves them.
**Decision:** Default canvas is 540 x 960 (portrait). Compression is disabled for the first builds. The build is about 64 MB (49 MB is the `.wasm` file).
**Result:** Tested on a real phone from a private itch.io page. Text is sharp, finger drags swap tiles, key clicks play, and saved progress survives a reload.
**Trade-off:** The download is bigger than it needs to be. Trying Gzip with decompression fallback is a later step, checked on the phone before it is kept.
**Lesson:** The pixelation seen in the editor Game view was only the small editor panel. It was not a real problem.

## 10. Splitting up GameBoard, step 1: obstacles, animation counter and goal text (Dec 2026)
**Problem:** `GameBoard` was 968 lines. Ice and blocks each had their own near-identical create, hit and destroy code, and the HUD wording was built inside the view.
**Decision:** `ObstacleLayer` is one plain class that draws one kind of obstacle; the board owns two instances (ice, blocks) that differ only in constructor numbers. `AnimationTracker` owns the "how many animations are still running" counter and each tile's latest move, so helper classes can share it without touching `GameBoard`'s fields. `GoalText` (in the core, tested) builds the goal lines.
**Rejected:** Making the layers MonoBehaviours (would need new scene wiring and break the rule that serialized fields stay as they are), and a static counter (hidden global state).
**Trade-off:** `ObstacleLayer` is given a host MonoBehaviour to run its fade-out coroutine, which is one more constructor argument. In return no Inspector link changed and the view lost about 190 lines.
**Next:** special-piece marks and flashes, and replacing the event if/else chain in `PlayTurn`.

## 11. Splitting up GameBoard, step 2: special-piece effects and an event table (Dec 2026)
**Problem:** `GameBoard.PlayTurn` was an 80-line chain of `as` casts and `else if`, one branch per core event, and the special-piece drawing code was mixed into the board view.
**Decision:** `SpecialEffectsView` (a plain class, like `ObstacleLayer`) draws the mark on a special tile and the flash when one fires. `PlayTurn` is now a short loop over a table from event type to an `EventStep` (the code that plays it, and whether consecutive events of that kind play together). Fall and spawn events share one step, so they still play as one wave.
**Rejected:** One class per event type with a common interface (more files and more wiring for handlers that all need the board's tile grid), and putting the playback in the core (the core must never wait for an animation).
**Trade-off:** The table is built in code at `Awake`, so a missing entry is only noticed when that event is played (unknown events are skipped, as before). In return, a new core event is one table line plus one handler instead of another branch.

## 12. Removing singletons, step 3a: the board raises events, others listen (Dec 2026)
**Problem:** `GameBoard` called `GameManager.Instance`, `ScoreManager.Instance` and `MoveManager.Instance` directly, and those called back. Everything found everything through a static, so no class could be understood or tested on its own.
**Decision:** `GameBoard` now raises C# events (`ScoreChanged`, `MovesChanged`, `LevelWon`, `LevelLost`) and knows nothing about who listens. `ScoreManager`, `MoveManager` and `GameManager` each hold a serialized `GameBoard` reference and subscribe in `OnEnable`/`OnDisable`. `InputManager` also takes a serialized board reference. `ScoreManager` and `MoveManager` are no longer singletons.
**Rejected:** UnityEvents wired in the Inspector (more clicking, and the connections are harder to see in code review), and a static event bus (a singleton in disguise).
**Trade-off:** The scene needs four new references dragged in by hand. A missing reference is reported with a clear error message instead of failing silently.
**Still singletons:** `GameBoard`, `GameManager` and `LevelManager`. `LevelManager` survives scene reloads, so it cannot hold references to scene objects. Step 3b removes that by restarting a level in place instead of reloading the scene.

## 13. Removing singletons, step 3b: restart in place, no persistent manager (Dec 2026)
**Problem:** `LevelManager` was `DontDestroyOnLoad` only so that "Restart" (a scene reload) could remember the current level. That forced it to find the level text with `GameObject.Find`, check a hard-coded scene name, and be reached through statics by `GameManager`, which in turn was reached through a static by `LevelManager`.
**Decision:** Restart now starts the current level again in place (`LevelManager.RestartLevel`), exactly what the `R` testing key already did, because `GameBoard.StartLevel` resets everything. With nothing to survive a reload, `LevelManager`, `GameManager` and `GameBoard` are ordinary scene objects with serialized references and no `Instance`. Dependencies now run one way: `GameManager` to `LevelManager` to `GameBoard`, and `GameManager` also listens to the board's events (a new `LevelStarted` event hides the end-of-level panels, so `LevelManager` does not need to know `GameManager`).
**Rejected:** A static "current level" holder (a singleton in disguise), and keeping the persistent object while adding more references to it (a persistent object cannot hold references to scene objects that are recreated on reload).
**Also removed:** dead code (`LoadNextLevel`, `ShowAllLevelsComplete`, the `victoryPanel` field).
**Trade-off:** Restart no longer gives a fresh scene, so anything that was not reset by `StartLevel` would now leak between attempts. Nothing has been found, and restarting with `R` has always worked this way.
**Result:** the game scene has no singletons.

## 14. Chapters screen (Dec 2026)
**Problem:** Once the player continued to the next keyboard, the finished one could not be seen or played again. After the last keyboard, the "Chapter complete" panel also had no button and blocked the whole hub.
**Decision:** A Chapters screen on the hub shows every keyboard as far as it has been built. "How much of chapter N is built" is a progression rule, so it lives in `PlayerProgress.TasksDoneIn` with tests. `ChapterGalleryView` only reads progress and reuses `KeyboardView`, so these keyboards look and sound like the hub one. On the last chapter, Continue now just closes the panel.
**Rejected:** Arrows that flip the hub keyboard between chapters (mixes "what I am looking at" with "what I am building"), and a separate scene (more loading and wiring for one screen).
**Trade-off:** One keyboard per chapter is placed in the scene by hand, so a third chapter needs one more entry. A scrolling list built from a prefab would be worth it with more chapters.

## 15. Level map (Dec 2026)
**Problem:** Players could not see the levels they had played or replay one.
**Decision:** Each chapter has a map of its levels, opened from the Chapters screen. A chapter owns as many levels as its tasks cost keycaps (`ProgressionPlan.FirstLevelOfChapter`, `LevelCountOfChapter`, tested), so no extra data is needed. The tapped level number is handed to the game scene through PlayerPrefs (`ChosenLevel`), read once and cleared; `LevelManager` only accepts it if the level is unlocked.
**Rejected:** A persistent object or static field that carries the choice (a singleton in disguise), and a separate list of levels per chapter (two places to keep in step).
**Trade-off:** The map does not scroll, so it fits about five levels per chapter. Levels are numbered straight through, so adding some to an early chapter shifts the later ones and old saves no longer line up.

## Planned: more kinds of build tasks
A build task currently adds whole keyboard rows. Later tasks could add columns, single keys, a mix, or the last few missing keys of a nearly full keyboard. The progression rules only count tasks and their keycap costs, so the change would be in the task data (`ChapterData.BuildTask`) and in how `KeyboardView` places keys.

## 16. Pause menu, settings and sound effects (Dec 2026)
**Problem:** There was no way to pause, leave a level or change the volume, and the game scene was silent.
**Decision:** Pausing sets the time scale to 0, which stops the tweens and waits; `InputManager` also ignores the board then, because it reads the mouse directly and a UI panel would not block it. The volume sliders are one prefab (`SettingsPanel`) used on the hub and in the pause menu, saved through `GameSettings`. `GameSounds` listens to two new board events (`PiecesSwapped`, `PiecesCleared`), so the board knows nothing about audio. Until real files exist the sounds are generated with `ClickSynth`. "Main Menu" in the game now means the keyboard hub.
**Rejected:** An AudioMixer (two volume numbers are enough, and I have not checked how well it works in a WebGL build), and playing sounds from inside `GameBoard`.
**Trade-off:** The Music slider saves a value but no music plays yet. Music that carries on between scenes will need an object that survives loading.

## 17. Stars on the level map (Dec 2026)
**Problem:** The 1 to 3 star rating was shown on the win panel and then forgotten.
**Decision:** `PlayerProgress` keeps the best rating per level (a replay can raise it, never lower it). The save format is now `v2` with one digit per completed level; `v1` saves still load, with no stars. Both are tested.
**Rejected:** A second PlayerPrefs key for stars (two saves that can disagree), and giving keycaps for stars (it would change the economy).
**Trade-off:** Levels won before this change show no stars until replayed. The stars are plain dots until there is star art.

## 18. Sliding across the keys (Dec 2026)
**Problem:** Each key needed its own tap, but running a finger over a keyboard is part of the fun.
**Decision:** `KeyView` also presses when a held pointer enters it, and releases when the pointer leaves or is let go. Clicks take turns on a few audio sources, so changing the pitch of one does not bend a click that is still playing.
**Rejected:** Checking every frame which key is under the pointer (Unity's pointer events already say so).
**Trade-off:** It follows one pointer. Several fingers at once were not designed for or tested.

## 19. Main menu: working settings and a portrait canvas (Dec 2026)
**Problem:** The Settings and How to Play buttons hid the menu and had no panel to show, so the player was stuck on a blank screen. The menu was also still laid out for landscape, so it was tiny on a phone. The title promised a roguelike.
**Decision:** Settings reuses the `VolumeSliders` prefab already used on the hub and in the pause menu, with a Back button. How to Play was removed, from the scene and from `MainMenuManager`. The Canvas Scaler now matches the hub (1080 x 1920, match width). The game is called Clack Match for now.
**Rejected:** Writing a How to Play screen (little value for a match-3), and only hiding its button (leaves dead code).
**Trade-off:** Changing the Product Name moves where PlayerPrefs are stored on a computer, so earlier local saves are no longer read. The menu is meant for portrait screens.

## 20. Game texts moved to TextMeshPro (Dec 2026)
**Problem:** The game scene still used legacy `Text` while the hub used TextMeshPro. The level name was printed from a data field that had quotation marks typed into it, the goals were small on a phone, and a four-digit score wrapped onto two lines.
**Decision:** The seven texts that scripts write are TextMeshPro, with the serialized field names unchanged. The level name is built from the level number. The win panel writes the star rating in words, because the default TextMeshPro font has no star glyph.
**Rejected:** Staying on legacy `Text` (two text systems to keep in mind), and removing the quotes from each level asset (the names would still be typed by hand).
**Trade-off:** `levelName` in the level data is no longer shown. Static button labels are still legacy `Text` and can move during the UI polish.

## 21. Game HUD on tall phones (Dec 2026)
**Problem:** On a 9:19.5 screen the level name ran into the move counter. Matching halfway between width and height left fewer than 1080 canvas units across.
**Decision:** The game canvas uses Screen Match Mode Expand, so it is never smaller than 1080 x 1920 units. The move counter sits on the second row, under the pause button, which keeps its corner; the level name has room in the middle of the top row.
**Rejected:** Matching width only (the text would grow on tablets and reach the board), and moving the pause button.
**Trade-off:** On tablets the HUD is a little smaller than before.

## 22. Background music (Dec 2026)
**Problem:** Each scene has its own audio objects, so music placed in a scene would restart on every change of scene.
**Decision:** One `MusicPlayer` object in the `MainMenu` scene is kept alive with `DontDestroyOnLoad`. Nothing loads that scene a second time, so there is one copy without a static instance. It reads the Music setting itself; no other script refers to it.
**Rejected:** A music object in every scene (the track restarts), and a singleton (not needed when nothing has to reach the object).
**Trade-off:** Pressing Play on the hub or the game scene in the editor gives no music. If a way back to the main menu is ever added, this has to change or there will be two tracks.

## 23. Button and slider art (Dec 2026)
**Problem:** Buttons and sliders used Unity's default pictures, so they looked unfinished and mostly alike.
**Decision:** Kenney's CC0 UI pack, with 9-slice borders so one picture fits any size. Green is the main action, blue other actions, red goes back or leaves. Settings, pause, back and close are icons, so they read without words.
**Rejected:** A separate picture per button size.
**Trade-off:** The art is applied object by object in each scene, so changing the style means editing each button again. Only the volume sliders are a shared prefab.

## 24. A win is saved when it is decided, not when it is shown (Dec 2026)
**Problem:** The win was saved when the win panel appeared, after all animations. Leaving from the pause menu during the leftover-move bonus lost the keycap.
**Decision:** The board raises `WinDecided` as soon as the core returns a won turn, and `GameManager` saves then. `LevelWon` still comes after the animation and only shows the panel. The core has already settled the whole turn, so score and stars are final at that point.
**Rejected:** Saving from the pause menu's Home button (it would miss other ways of leaving), and hiding the pause button during the bonus.
**Trade-off:** One more board event.

## 25. Panels and fonts (Dec 2026)
**Problem:** The pause, win and lose screens were loose text and buttons over the board, in Unity's default fonts.
**Decision:** Each panel has the same box, heading and button positions. Kenney Future is used for headings and Kenney Future Narrow for the rest, both CC0 from the UI pack already in use.
**Rejected:** LeeCaps and Keyboard Font (labelled shareware, and Keyboard Font's licence forbids distributing it without permission).
**Trade-off:** The panels are three separate copies, so a style change is made three times. The HUD, hub, keys and main menu were moved to the same fonts afterwards; only the unused victory screen keeps the old one.

## 26. The title is made of real keys (Dec 2026)
**Problem:** The game's name was plain text, and the main menu showed nothing of what makes the game different.
**Decision:** Ten instances of the hub's `Key` prefab, restyled in the scene, press and click like the keyboard. `TitleKeys` only switches them on and plays the sound, so `KeyView` is unchanged. The click-playing code moved out of `KeyboardView` into a plain `KeyClicker` that both use.
**Rejected:** A picture of the title (not pressable), and a second key script (two copies of the press behaviour).
**Trade-off:** The look is set by overrides on each instance, so restyling means editing ten keys. A change to the `Key` prefab also reaches the title.

## 27. Keycap art is one grey picture, tinted (Dec 2026)
**Problem:** The keyboard, its case and the level buttons were flat shapes, so the part of the game that should feel pressable did not look it.
**Decision:** Kenney's grey square button, 9-sliced, serves the keys, the case and the level buttons. Each takes its colour from data or the script (`ChapterData`, `LevelMapView`), so a new chapter needs colours, not art. Level stars use the pack's grey star, tinted the same way.
**Rejected:** A coloured picture per chapter, and separate key art.
**Trade-off:** All chapters share one key shape. The small keys need a higher Pixels Per Unit Multiplier than the large title keys, so the ten title keys override it.

## 28. A special piece is drawn as a whole tile (Dec 2026)
**Problem:** The small marks on special pieces were easy to miss, and the colour bomb sat on a coloured tile although it matches no colour.
**Decision:** Each picture covers the tile. Rockets and bombs get a white border and keep their colour visible, because they still match by it. The colour bomb is purple, which is not a tile colour. The pictures are still drawn in code.
**Rejected:** One dark background for all specials (it would hide the colour of rockets and bombs), and asset pack art (no suitable set was found).
**Trade-off:** The drawings are simple; real art can replace them in `SpecialMarks.GetSprite`.

## 29. Button clicks and game sounds (Dec 2026)
**Problem:** Buttons were silent, and the board's sounds were generated placeholders.
**Decision:** A `ButtonSound` component on each button raises a static `Pressed` event, and one `ButtonSoundPlayer` from `MainMenu` answers with a random keyboard click. It survives scene changes, so a button that loads a scene is not cut off. `GameSounds` has one clip per board event, including `SwapRejected` and `SpecialFired`. A good swap is silent so the match stands out.
**Rejected:** A sound source on every button (cut off by scene loads), and a singleton the buttons call (the static event needs no reference in either direction).
**Trade-off:** Every new button needs the component. Pressing Play on the hub or game scene in the editor gives no button clicks.

## 30. Drifting keycaps behind every screen (Dec 2026)
**Problem:** Every screen had a flat colour behind it, and the game felt still.
**Decision:** A near-black background with faint keycaps drifting upwards. One `DriftingKeycaps` prefab draws them as UI images, so it can sit inside any screen, including the opaque ones, and tuning the prefab changes them all. The game screen has a second canvas in camera space, sorted below the tiles.
**Rejected:** Drawing them as world sprites (they cannot appear in front of an opaque UI panel), and a video or animated picture (bigger build, one fixed shape).
**Trade-off:** Each full-screen panel needs its own copy.
