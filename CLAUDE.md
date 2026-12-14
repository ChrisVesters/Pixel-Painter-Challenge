# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Unity **6000.7.0f1** 2D puzzle game (created from the mobile 2D template). The player has to paint a grid so that it matches a pixel art image, using a limited number of strokes. A stroke is one closed shape: the player outlines it on the grid, and every cell on or inside the outline is painted with the currently selected color, including cells that were already correct. The puzzle is therefore finding shapes, and an order to overpaint them in, that reproduce the image within the stroke limit.

Strokes are called "moves" in the code and level file. The target image is shown as the colored border of each cell. Planned work and open design decisions are in `ROADMAP.md`.

## Commands

Normal development happens in the Unity Editor: open `Assets/Scenes/Level.unity` and press Play. There is no lint config, build script or CI.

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

## Architecture

`Assets/Rules/` contains the game rules as plain C# classes in their own assembly, without scenes or `MonoBehaviour`s. The scripts directly in `Assets/` connect them to Unity. `Assets/TextMesh Pro/` is imported vendor content.

Rendering uses the Universal Render Pipeline with the 2D renderer, configured by `Assets/Settings/URP.asset` and `Renderer2D.asset`. Custom shaders and materials must be URP-compatible.

- **`Outline`** (rules) is the shape being drawn: which corners are allowed, and which cells the closed shape covers.
- **`LevelGame`** (rules) is the state of a level: target and current colors, correct cells, moves left, undo and won/lost.
- **`LevelManager`** is the singleton that loads the current level in `Awake` and owns the `LevelGame`, the selected color and the strokes used so far. The current level is a static index, because restarting and going to the next level reload the scene. Everything else reads `LevelManager.Instance` from `Start` or later, so keep that ordering. Change the game through its `paint` and `undo`, not directly on `LevelGame`, so that the labels update and the `changed` event fires.
- **`RenderGrid`** (on the Tilemap) draws the grid and turns clicks into an `Outline`. It uses the Input System's `Pointer.current`, which covers mouse, pen and touch; the old `Input` class is disabled.
- **`LevelScreen`** (on the Canvas) handles the undo and restart buttons and the end panel.
- **`CanvasSetup`** instantiates one `Paint` prefab button per level color; **`ColorPicker`** on that prefab sets `LevelManager.currentColor` from the button's image color. The canvas scales with screen height to a reference height of 510, twice the camera's orthographic size of 255, so one canvas unit equals one world unit and the UI lines up with the grid. Change the two together, and keep the camera and the grid outside the Canvas object: inside it they would be scaled as well.
- **`LevelsWindow`** (editor only, menu **Pixel Painter > Levels**) plays a chosen level, imports a PNG and saves the strokes of a won level as its solution.

Tiles and the `Paint` prefab are loaded by name with `Resources.Load`, so renaming anything in `Assets/Resources/` breaks code without a compile error. The HUD labels and buttons are instead Inspector references stored in `Level.unity`.

### Grid and tilemap conventions

- Cell (0, 0) is the bottom left, and `LevelGame.Bounds` is the size of the level. `RenderGrid` scales and centers the grid, so that every level fits in the same `RenderGrid.SIZE` square between the buttons.
- One Tilemap holds three layers separated by tile Z: 0 = painted fill, 1 = in-progress highlight, 2 = border, tinted with the cell's target color.
- `SetColor` only takes effect after `SetTileFlags(pos, TileFlags.None)`, and flags must be cleared again whenever a tile is set.

### Drawing and filling

Lines must be horizontal, vertical or exactly 45° and may not cross earlier ones. Clicking the last corner removes it, clicking off-grid cancels the outline, and clicking the first corner closes the shape, fills it and uses a move.

`Outline.GetShape` fills row by row, flipping between outside and inside at each edge. Corners and horizontal edges are special-cased by comparing the vertical direction of the neighbouring lines. `OutlineTests` checks it against an independent method on random shapes.

`LevelGame` updates the correct-cell count per cell, but only checks for win and lose after the whole stroke, with a win taking priority. Unpainted cells are white, so cells with a white target are correct from the start.

### Level format

Every file in `Assets/Resources/Levels/` is a level, played in the order of the file names, which are also shown to the player. They are deserialized into `LevelData` with `JsonUtility`, and written by `LevelData.ToJson` to keep them readable:

- `width`, `height` and `moves`.
- `colors`: the palette, also used for the paint buttons.
- `grid`: a flat row-major array of palette indices. The first row in the file is the **bottom** row on screen.
- `solution`: strokes that win the level, each with a palette index and its corners.

The smallest stroke is a triangle of 3 cells, so thinner details are only possible by painting around them, and some images have no solution at all.
