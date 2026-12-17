# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Unity **6000.7.0f1** 2D puzzle game (created from the mobile 2D template). The player has to paint a grid so that it matches a pixel art image, using a limited number of strokes. A stroke is one closed shape: the player outlines it on the grid, and every cell on or inside the outline is painted with the currently selected color, including cells that were already correct. The puzzle is therefore finding shapes, and an order to overpaint them in, that reproduce the image within the stroke limit.

Strokes are often called "moves" in the code. Each level has three stroke limits: winning within the first earns 3 stars, within the second 2 and within the third 1; using up the third without completing the picture loses. The target image is shown as the colored border of each cell. Planned work and open design decisions are in `ROADMAP.md`.

## Commands

Normal development happens in the Unity Editor: open `Assets/Scenes/MainMenu.unity` (the first scene of a build) or `Assets/Scenes/Level.unity` (plays the first level directly) and press Play. There is no lint config, build script or CI.

The rules have edit mode tests in `Assets/Tests/`; in the Editor they run from the Test Runner window. They also replay the recorded solution of every level, so a level without a working solution fails. Only `Assets/Rules/` can be tested this way: the scripts directly in `Assets/` have no `.asmdef`, so they compile into `Assembly-CSharp`, which test assemblies cannot reference.

From the command line (default Unity Hub path on macOS). Batch mode cannot open a project that is already open in the Editor, so check for `Temp/UnityLockfile`; if it is open, copy `Assets`, `Packages` and `ProjectSettings` to a temporary directory and use that as `-projectPath`.

```sh
UNITY=/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity

# Compile check: exits 1 on script errors (look for "error CS" in the log)
"$UNITY" -batchmode -quit -projectPath . -logFile -

# Run the tests (do not pass -quit); drop -testFilter to run all.
# Exits 2 if any test fails; details are in the results file
"$UNITY" -batchmode -projectPath . -runTests -testPlatform EditMode \
  -testFilter "LevelGameTests.RunningOutOfMovesLoses" -testResults Logs/results.xml -logFile -
```

New levels can also be designed in code with the Python scripts in `Tools/levels/` (no packages needed). A design is a list of strokes: painted in order they make the picture, and they are saved as the solution.

```sh
python3 Tools/levels/designs.py preview "26 Rainbow"   # print pictures as letters
python3 Tools/levels/designs.py write                  # save new designs as level files
python3 Tools/levels/check_port.py                     # check outline.py against every level file
python3 Tools/levels/solve.py ["41 Chain"]             # look for solutions shorter than the recorded ones
```

`outline.py` is a port of `Outline`'s line and fill rules; if those change in C#, change it too and run `check_port.py`. `write` skips existing files unless given `--force`, which would undo edits made in the Levels window. `solve.py` searches backwards from the picture for shorter solutions (several minutes for all levels); it can miss one, so finding none proves nothing. A shorter solution means the 3-star limit is too loose: make it the level's solution.

The app icon (with the Android adaptive layers) and the splash screen logo are drawn by `python3 Tools/icon/make_icon.py` into `Assets/Sprites/App/`, which the Player Settings use, and the Google Play icon and feature graphic into `docs/store/`.

## Architecture

`Assets/Rules/` contains the game rules and the screen layout calculation as plain C# classes in their own assembly, without scenes or `MonoBehaviour`s. The scripts directly in `Assets/` connect them to Unity. `Assets/TextMesh Pro/` is imported vendor content.

Rendering uses the Universal Render Pipeline with the 2D renderer, configured by `Assets/Settings/URP.asset` and `Renderer2D.asset`. Custom shaders and materials must be URP-compatible.

- **`Outline`** (rules) is the shape being drawn: which corners are allowed (and otherwise why not, as a `LineProblem`), and which cells the closed shape covers.
- **`LevelGame`** (rules) is the state of a level: target and current colors, correct cells, strokes used, the stars still in reach or earned, and won/lost. A stroke can not be undone; only restarting goes back.
- **`LevelManager`** is the singleton that loads the current level in `Awake` and owns the `LevelGame`, the selected color and the strokes used so far. The current level is a static index, because restarting and going to the next level reload the scene; `LevelManager.Play` sets it and loads the scene. Winning saves the result through `SavedProgress`. Everything else reads `LevelManager.Instance` from `Start` or later, so keep that ordering. Change the game through its `paint`, not directly on `LevelGame`, so that the labels update and the `changed` event fires.
- **`RenderGrid`** (on the Tilemap) draws the grid and turns taps and drags into an `Outline`. It also animates: the cells of a stroke pop in from the middle of the shape, and on a win the borders fade away to reveal the picture, with timings from `AnimationTiming` (rules). The end panel appears at once, and the animations continue behind it. It uses the Input System's `Pointer.current`, which covers mouse, pen and touch; the old `Input` class is disabled.
- **`LevelScreen`** (on the Canvas) handles the restart and quit buttons (in the top bar; quit goes to the main menu), the symbols button, the Android back button (like quit), the message about blocked lines and the end panel, whose Levels button goes to the level select.
- **`LevelLayout`** (on the Canvas) places the grid and all UI whenever the screen size or safe area changes, using the areas calculated by `ScreenLayout` (rules). Positions set in the scene are therefore overwritten: change the layout in `ScreenLayout`. It also sets the canvas scale and camera size such that one canvas unit equals one world unit, so do not add a `CanvasScaler`, and keep the camera and the grid outside the Canvas object, where they would be scaled as well.
- **`CanvasSetup`** instantiates one `Paint` prefab button per level color; **`ColorPicker`** on that prefab sets `LevelManager.currentColor` from the button's image color.
- **`Symbols`** maps each color to a tile in `Assets/Resources/Symbols/`, by its position in the palette. There must be at least `LevelImporter.MAX_COLORS` of them.
- **`Tutorial`** (rules) picks the hint for the current progress from the level's tutorial steps and, for guided steps, the next corner and color of the recorded solution. `LevelScreen` shows the text in the message row (a blocked line takes priority), and the hint through `RenderGrid.ShowHint` and `LevelManager.hintColor`, which makes `ColorPicker` pulse.
- **`StrokeTrack`** (above the grid) shows the strokes left as a bar that starts full at the 1-star limit and shrinks per stroke, with a star at each star limit. It builds its parts in code, since their number depends on the level.
- **`StarRow`** colors a row of star images; it is used in the end panel and on the level buttons.
- **`MainMenu`** (on the Canvas of `MainMenu.unity`, the first scene) shows the title in paint colors, the stars earned, and buttons to play the next level (Play, or Continue once a level is completed), open the level select and open the settings. **`MenuPainting`** paints pictures of the levels from `LevelList.GetShowcaseLevels` into a texture, in a diagonal sweep rather than stroke by stroke, so that it does not give the solutions away. It is placed by `MainMenuLayout` (rules), with the same pixels per unit as the level screen. The Android back button closes the settings or quits.
- **`LevelSelect`** (on the Canvas of `LevelSelect.unity`) has a Menu button (and the Android back button) back to the main menu, and lists every level with a `LevelButton` from `Assets/Prefabs/`, under a header per pack (copies of the title label, made in code) with the pack's stars or the stars still needed to open it. It places them like `LevelLayout` does, using `LevelSelectLayout` (rules) with the same pixels per unit as the level screen.
- **`Progress`** (rules) is which levels were completed and in how few strokes, keyed by level name. **`SavedProgress`** stores it as JSON in `PlayerPrefs`. **`LevelList`** (rules) puts the levels in packs and decides from the progress what is unlocked: a pack opens once the stars of all levels together reach its minimum, and in an open pack the first level and every level after a completed one can be played. `LevelManager.LoadLevelList` builds it from the files. The Next button on the end panel only shows when the next level is unlocked.
- **`Feedback`** plays a sound and a short vibration per `FeedbackEvent`. The sounds are generated by `SoundSynth` (rules), so there are no audio files; vibration uses Android's `Vibrator` through JNI, and the unused-looking `Handheld.Vibrate` fallback is what makes Unity add the vibrate permission.
- **`Ads`** is called by `LevelManager` at every level start, restarts included, and shows an interstitial ad when **`AdSchedule`** (rules) says one is due: every 5 starts, outside the first pack. The ads come from Google AdMob (the `com.google.ads.mobile` package from OpenUPM). When the game starts, Google's User Messaging Platform asks for consent where required, and ads are only loaded after that; `SettingsPanel` then adds a Privacy button to change it. The ad unit ID is in `Ads` and the app IDs in `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset`; the Android ones are the game's own, the iOS ones still Google's test IDs. Test on a phone registered as a test device in AdMob, never with real ads. In the Editor the plugin shows placeholders. The plugin's build step keeps the Gradle templates in `Assets/Plugins/Android/` up to date. The Levels window's reset also resets the count. Unity's Engine Diagnostics ("Diagnostic Data Collection") is turned off to match the privacy policy in `docs/privacy.md`; it is saved per build profile in `Library/`, so it has to be turned off again on a fresh checkout.
- **`GameSettings`** keeps the player's choices in `PlayerPrefs`: symbols, sound, vibration and animations. **`SettingsPanel`** on the main menu toggles the last three.
- **`LevelsWindow`** (editor only, menu **Pixel Painter > Levels**) plays a chosen level, imports a PNG, saves the strokes of a won level as its solution and resets the saved progress. Playing from it skips the lock.
- **`ReleaseBuild`** (editor only, menu **Pixel Painter > Build for Google Play**) checks the application ID, IL2CPP, ARM64, target API level and signing, and builds the `.aab` into `Builds/`. The Play Console steps and answers are in `docs/store/README.md`.

Tiles and the `Paint` prefab are loaded by name with `Resources.Load`, so renaming anything in `Assets/Resources/` breaks code without a compile error. The HUD labels and buttons are instead Inspector references stored in `Level.unity`.

### Grid and tilemap conventions

- Cell (0, 0) is the bottom left, and `LevelGame.Bounds` is the size of the level. `RenderGrid.Place` scales and centers the grid, so that every level fits in the same square.
- One Tilemap holds six layers separated by tile Z: 0 = painted fill, 1 = in-progress highlight, 2 = border, tinted with the cell's target color, 3 = symbol of the target color (if turned on and the cell is not correct yet), 4 = markers of the outline in progress, 5 = the pulsing cell the tutorial points at.
- `SetColor` only takes effect after `SetTileFlags(pos, TileFlags.None)`, and flags must be cleared again whenever a tile is set.

### Drawing and filling

Lines must be horizontal, vertical or exactly 45° and may not cross earlier ones. The shape must be convex: a corner that would point inwards (an L, a staircase, a plus) is refused with `LineProblem.Concave`, checked on the shape so far as if it were closed. `new Outline(bounds, convexOnly: false)` lifts this, only so that `OutlineTests` can check the fill on any shape. Tapping adds a corner, and dragging shows the line and adds it on release. Tapping the last corner removes it, tapping off-grid cancels the outline, and ending on the first corner closes the shape, fills it and uses a move. Up to half a cell outside the grid counts as the nearest cell.

`Outline.GetShape` fills row by row, flipping between outside and inside at each edge. Corners and horizontal edges are special-cased by comparing the vertical direction of the neighbouring lines. `OutlineTests` checks it against an independent method on random shapes.

`LevelGame` updates the correct-cell count per cell, but only checks for win and lose after the whole stroke, with a win taking priority. Unpainted cells are white, so cells with a white target are correct from the start.

### Level format

Every file in `Assets/Resources/Levels/` is a level, played in the order of the number their file name starts with (`LevelList.Sort`, so that 100 comes after 99), and the names are shown to the player. They are deserialized into `LevelData` with `JsonUtility`, and written by `LevelData.ToJson` to keep them readable:

- `width` and `height`.
- `stars`: the most strokes for 3, 2 and 1 stars, never decreasing. The first saved solution sets them to its length, +1 and +2; `LevelData.FixStars` keeps them valid when edited in the Levels window.
- `colors`: the palette, also used for the paint buttons.
- `grid`: a flat row-major array of palette indices. The first row in the file is the **bottom** row on screen.
- `tutorial` (optional): steps, each with a `text` of at most `Tutorial.MAX_TEXT_LENGTH` characters, shown until the player has painted `strokes` strokes and then added `corners` corners. With `guide` the next corner and color of the solution are shown, and straying from it shows a hint to remove the corner or, after a wrong stroke, to restart. Edited by hand; the Levels window keeps it.
- `solution`: strokes that win the level with 3 stars, each with a palette index and its corners.

`Assets/Resources/Packs.json` groups the levels, in order, into packs with a `name`, a number of `levels` and the `stars` needed in total to open it. Levels beyond the last pack are added to it, but `LevelTests` requires the packs to add up to the levels, so update it when adding levels.

The smallest stroke is a triangle of 3 cells, so thinner details are only possible by painting around them, and some images have no solution at all.
