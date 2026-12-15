# Roadmap

**The game:** paint a grid to match a pixel art image using a limited number of strokes. A stroke is a closed shape, and everything on or inside it is painted in the selected color.

**Assumptions:** phone-first (the project comes from Unity's mobile template), single player, offline, and levels made by hand. Changing any of these mostly affects phases 4 to 6.

Phases are in order, and each ends with something playable. Sizes are relative: S, M, L.

## Where we are

Working: drawing outlines, filling shapes, choosing colors, counting correct cells and moves, loading one level from JSON.

Checked by simulating the drawing and fill rules outside Unity:

- **The fill is reliable.** It matched an independent fill on 40,000 random valid shapes, so it can be kept as is.
- **The current level is solvable** in 4 strokes; it allows 5.
- **A stroke cannot be a straight line.** The smallest is a 3-cell triangle, so thinner details only appear by painting around them. The final stroke always leaves at least 3 touching cells of one color, so some images (a checkerboard, for example) can never be solved. Level design has to respect this.

## Phase 1: A complete game loop

*Goal: one level that can be won, lost and replayed.*

- [x] **Win and lose (S).** Check once after each whole stroke, never per cell. Check for a win first, so that winning with the last stroke counts.
- [x] **End screens and restart (S).** Block drawing while a screen is open.
- [x] **Fix: changing color cancels the outline (S).** The grid ignores taps on UI, and an outline in progress takes the new color.
- [x] **Fix: no color selected at the start (S).** The first palette color is selected, and the active button is larger.
- [x] **Fix: white targets are never counted (S).** White cells count as correct from the start, since they already match the picture.
- [x] **Undo the last stroke (M).** Restores cells, count and move. It is free, but only the last stroke can be undone: paint another one before undoing again. With an outline in progress, it discards that outline instead.

**Done when** someone who has never seen the game can win, lose and retry without help.

## Phase 2: Safe to change

*Goal: rules that can be tested without opening a scene.*

- [x] **Separate the rules from Unity (M).** Outlines, filling, counting, undo and win/lose are plain C# classes in `Assets/Rules/`. `RenderGrid` and `LevelManager` only handle input and display.
- [x] **Add assembly definitions and tests (S).** In `Assets/Tests/`. Cover valid and crossing outlines, filling, counting, undo and win/lose.
- [ ] **Run the tests on GitHub (S, optional).** Postponed. Needs a Unity license set up in CI.

**Done when** the rules have passing tests and the game plays as before.

## Phase 3: Real levels

*Goal: going from a picture to a playable level takes minutes.*

- [x] **Flexible grid size (M).** Width and height are in the level file, from 2 to 32 cells. The grid is scaled to fit the same area on screen.
- [x] **Import from PNG (M).** In the Levels window (**Pixel Painter > Levels**), one pixel per cell and at most 8 colors.
- [x] **Recorded solutions (M).** Win a level in the editor and save the strokes with it from the Levels window. A test replays every solution, which proves each level can be won within its limit. This is far simpler than writing a solver.
- [x] **First 10 levels (M).** In `Assets/Resources/Levels/`. Teach one idea at a time: one shape, two colors, overpainting, diagonals, thin details.

**Done when** 10 levels pass the replay test and other people have played them.

> **Stop and check:** is it fun? Watch 3 to 5 people play these levels before building further. If it isn't, change stroke limits, grid sizes or drawing rules now, while it is cheap.

## Phase 4: Works well on a phone

*Goal: comfortable to play with a finger.*

- [x] **Test on a real device early (S).** Android build support is installed and the game runs on a phone. Android builds use IL2CPP and ARM64, since recent Android versions warn about 32-bit apps.
- [x] **Responsive layout (M).** Everything fits inside the safe area on phones and tablets, upright and rotated. On wide screens the preview and numbers are next to the grid instead of above it.
- [x] **Touch drawing (M).** The outline is shown before the finger lifts, the starting corner has its own marker, and a message explains why a line is not allowed. Both tapping corners and dragging lines work.
- [x] **Show the target picture (S).** A small preview of the finished picture.
- [x] **Color-blind support (M).** The Symbols button shows a symbol per color, on the paint buttons and on every cell that is not correct yet.

**Done when** the 10 levels are playable on a small and a large phone.

## Phase 5: A game to come back to

- [x] **Level select and saved progress (M).** The game starts on a level select screen. Levels unlock in order, show their picture once unlocked and the fewest strokes once completed. Progress is saved per level name, so adding levels keeps it. The Levels window can reset it.
- [x] **Stars (M).** During play a bar above the grid shows the strokes left, with a star at each limit. Replace the single move limit with three per level. Winning within the tightest limit earns 3 stars, the middle one 2, and the loosest 1; going past the loosest loses, as now. Show during play which stars are still within reach, show the stars earned on the end screen, and save the best result per level. The replay test checks that the recorded solution earns 3 stars. Do this before making more levels, since every level needs the three limits.
- [x] **Interactive tutorial (M).** Built into the first levels. Short hints above the grid in levels 1 to 4; in the first three, the next corner of the solution glows and the paint button to use pulses.
- [x] **Look, sound and feedback (L).** Fill animation, completed picture reveal, sound effects, vibration, and settings to turn them off. The sounds are generated tones for now; real sound files can replace them in `Feedback`. The settings are only on the level select screen.
- [ ] **More levels (L).** Aim for 40 to 60, grouped into themed packs with rising difficulty. There are 31 so far, ordered by the number of strokes; packs are not built yet. Levels 09 and 11 to 31 are designed in `Tools/levels/designs.py`.

**Done when** testers finish the first pack and choose to start the next.

## Phase 6: Release

- [ ] **App identity (S).** Name, icon, splash screen, and an application ID to replace the `com.DefaultCompany...` template value. The ID cannot change after publishing.
- [ ] **Clean up (S).** Remove unused template packages and the leftover `Assets/Main.unity` if it is not needed.
- [ ] **Store preparation (M).** Developer accounts, signing, screenshots, description, privacy policy, age rating.
- [ ] **Beta, then launch (M).** TestFlight and/or Google Play testing. Fix crashes and levels where people get stuck.

## Later, if the game proves itself

Daily puzzle, player-made levels and sharing, hints based on recorded solutions, new mechanics (locked cells, limited paint per color, symmetry), tablet and web versions.

## Decisions

| Decision | Needed by | Suggestion |
| --- | --- | --- |
| Is undo free? | Phase 1 | **Decided:** yes, but only for the last stroke. That fixes a slip without replacing planning. |
| What happens when moves run out? | Phase 1 | **Decided:** a panel with "undo" and "restart". |
| Tap corners or drag? | Phase 4 | **Decided:** both work. Watch which one testers use. |
| Android, iOS or both first? | Phase 4 | The phone you own; testing is easiest there. |
| Star limits for the first levels? | Stars | **Decided:** 3 stars at the recorded solution, 2 with one stroke more, 1 with three more. This is also the default for new levels. |
| What are stars used for? | After stars work | Open. Only collect and show them at first. |
| Free, paid or ads? | Phase 6 | Decide after the fun check. Ads add privacy and consent work. |
