# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Unity **6000.7.0f1** 2D puzzle game (created from the mobile 2D template). The player has to paint a grid (currently 12×12) so that it matches a pixel art image, using a limited number of strokes. A stroke is one closed shape: the player outlines it on the grid, and every cell on or inside the outline is painted with the currently selected color, including cells that were already correct. The puzzle is therefore finding shapes, and an order to overpaint them in, that reproduce the image within the stroke limit.

Strokes are called "moves" in the code and level file. The target image is shown as the colored border of each cell. Planned work and open design decisions are in `ROADMAP.md`.

## Commands

Normal development happens in the Unity Editor: open `Assets/Scenes/Level.unity` and press Play. There is no lint config, build script or CI.

There are no tests or `.asmdef` files yet, though `com.unity.test-framework` is installed. Game scripts therefore compile into the default `Assembly-CSharp`, which test assemblies cannot reference: adding tests means first giving the game scripts an `.asmdef` (it will need to reference `Unity.TextMeshPro`, `UnityEngine.UI` and `Unity.InputSystem`).

From the command line (default Unity Hub path on macOS). Batch mode cannot open a project that is already open in the Editor, so check for `Temp/UnityLockfile`; if it is open, copy `Assets`, `Packages` and `ProjectSettings` to a temporary directory and use that as `-projectPath`.

```sh
UNITY=/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/MacOS/Unity

# Compile check: exits 1 on script errors (look for "error CS" in the log)
"$UNITY" -batchmode -quit -projectPath . -logFile -

# Once tests exist (do not pass -quit); drop -testFilter to run all.
# Exits 2 if any test fails; details are in the results file
"$UNITY" -batchmode -projectPath . -runTests -testPlatform EditMode \
  -testFilter "ClassName.TestName" -testResults results.xml -logFile -
```

## Architecture

Game scripts sit directly in `Assets/`; `Assets/TextMesh Pro/` is imported vendor content.

Rendering uses the Universal Render Pipeline with the 2D renderer, configured by `Assets/Settings/URP.asset` and `Renderer2D.asset`. Custom shaders and materials must be URP-compatible.

- **`LevelManager`** is the singleton holding all game state: target colors, the selected paint color, correct-cell count, moves left and whether the level is being played, won or lost (`state`, with a `stateChanged` event). It also updates the two HUD labels. It parses the level in `Awake`; everything else reads `LevelManager.Instance` from `Start` or later, so keep that ordering.
- **`RenderGrid`** (on the Tilemap) handles input (through the Input System's `Pointer.current`, which covers mouse, pen and touch; the old `Input` class is disabled), outline validation, highlighting and filling, and reports results to `LevelManager`.
- **`LevelScreen`** (on the Canvas) handles the undo and restart buttons and the end panel. Restarting reloads the scene.
- **`CanvasSetup`** instantiates one `Paint` prefab button per level color; **`ColorPicker`** on that prefab sets `LevelManager.currentColor` from the button's image color. The canvas scales with screen height to a reference height of 510, twice the camera's orthographic size of 255, so one canvas unit equals one world unit and the UI lines up with the grid. Change the two together.

Tiles and the `Paint` prefab are loaded by name with `Resources.Load`, so renaming anything in `Assets/Resources/` breaks code without a compile error. The level file and HUD labels are instead Inspector references stored in `Level.unity`.

### Grid and tilemap conventions

- `gridSizeX`/`gridSizeY` (6) are **half**-extents. Cells run from `-gridSize` to `gridSize - 1`, so the grid is 12×12 and array indices need `+ gridSize`.
- One Tilemap holds three layers separated by tile Z: 0 = painted fill, 1 = in-progress highlight, 2 = border, tinted with the cell's target color.
- `SetColor` only takes effect after `SetTileFlags(pos, TileFlags.None)`, and flags must be cleared again whenever a tile is set.

### Drawing and filling

`points` holds the outline's corners. Segments must be horizontal, vertical or exactly 45° and may not cross earlier ones. Clicking the last corner undoes it, clicking off-grid cancels, and clicking the first corner closes the shape, fills it and uses a move.

`FillShape` is a row-by-row scanline fill that uses the **highlight layer** as the shape's edge, so highlights must only be cleared after filling. Corners and horizontal edges are special-cased by comparing the vertical direction of the neighbouring segments.

`SetCellColor` keeps the correct-cell count incrementally by comparing old, new and target colors, so every color change must go through it. `Fill(cell)` also records the old color in `lastStroke`, as only the last stroke can be undone. Win and lose are checked once per stroke, in `LevelManager.finishStroke`, because the count is not meaningful halfway through a fill.

### Level format

`Assets/Resources/Level.json` is deserialized into `LevelData` with `JsonUtility`: `moves`, `colors` (the palette, also used for the paint buttons) and `grid`, a flat row-major array of palette indices. It must contain 144 entries to match the grid size, which is not stored in the file. The first row in the file is the **bottom** row on screen.
