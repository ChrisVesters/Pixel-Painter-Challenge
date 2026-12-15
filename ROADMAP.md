# Roadmap

**The game:** paint a grid to match a pixel art image using a limited number of strokes. A stroke is a closed shape, and everything on or inside it is painted in the selected color.

**Assumptions:** phone-first (the project comes from Unity's mobile template), single player, offline, and levels made by hand. Changing any of these mostly affects phases 4 to 7.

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
- [x] **Undo the last stroke (M).** Restores cells, count and move. It is free, but only the last stroke can be undone: paint another one before undoing again. With an outline in progress, it discards that outline instead. *Removed in phase 6.*

**Done when** someone who has never seen the game can win, lose and retry without help.

## Phase 2: Safe to change

*Goal: rules that can be tested without opening a scene.*

- [x] **Separate the rules from Unity (M).** Outlines, filling, counting and win/lose are plain C# classes in `Assets/Rules/`. `RenderGrid` and `LevelManager` only handle input and display.
- [x] **Add assembly definitions and tests (S).** In `Assets/Tests/`. Cover valid and crossing outlines, filling, counting and win/lose.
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
- [x] **Look, sound and feedback (L).** Fill animation, completed picture reveal, sound effects, vibration, and settings to turn them off. The sounds are generated tones for now; real sound files can replace them in `Feedback`. The settings are only on the main menu.
- [x] **More levels (L).** 100 levels in 10 packs of 10, in `Assets/Resources/Packs.json`. Levels 06, 08, 09 and 11 to 100 are designed in `Tools/levels/designs.py`. Levels 32 to 100 were made for convex strokes and no undo, with the order as the puzzle: shapes cut out of bigger ones, one-cell lines left over from larger strokes, things passing behind and in front of each other. 44 to 100 are ordered by the number of strokes (4 to 10), with the themes mixed, so the packs are not themed; the 3-star limits are the designs' stroke counts and not proven to be the fewest.

**Done when** testers finish the first pack and choose to start the next.

## Phase 6: More challenge

*Goal: finding the order to paint in is the puzzle, and 3 stars takes thought.*

Testers find the game too easy. Mostly because any outline can be painted in one stroke: a concave shape (an L, a staircase, a plus) does the work of several simple ones, so the order of the strokes hardly matters. 12 of the 31 levels use such a stroke in their solution. On top of that, stars have no use and the limits are generous.

- [x] **No undo (S).** A painted stroke is final; only restarting goes back. Corners of the outline in progress can still be removed by tapping the last one. The undo buttons are gone from the top bar and the end panel, and the tutorial says to tap the last corner or to restart.
- [x] **Restrict the shapes (M).** Strokes must be convex. `Outline` refuses an inward corner while drawing and says why, like a blocked line, and `Tools/levels/outline.py` follows it. The 12 levels with concave solutions got new ones, with the same pictures and 1 to 5 strokes more; Heart and Fish are now designed in `Tools/levels` too. Tulip (7 strokes) is now out of order by difficulty.
- [x] **Tighter star limits (S).** 1 star at the solution +2 instead of +3, for all 100 levels and as the default for new ones, so a level is lost after two strokes too many. `solve.py` already lowered 16 of them. Still to do after testing: when testers beat a 3-star limit, lower it to their result.
- [x] **Stars unlock packs (S).** Each pack of 10 opens at a total number of stars: 2 per level before it on average (0, 20, 40 … 180), set per pack in `Packs.json`. In an open pack the levels unlock in order. The level select screen shows each pack with its stars, or the stars still needed; the end panel says how many more stars the next pack needs instead of showing Next. Tune the numbers after testing.
- [x] **Levels built around the order (M).** Levels 32 to 100 were designed with the order as the puzzle: details cut out of bigger shapes, one-cell lines left over from larger strokes, things behind and in front of each other. `Tools/levels/solve.py` searches backwards from the picture for shorter solutions than the recorded one. It found them for 16 levels (1 or 2 strokes shorter), which now use them, so their 3-star limits are lower. It can miss solutions: for 12 levels it does not even find the recorded one, so testers can still beat a limit.

**Done when** testers need more than one try for most 3-star results after the first pack, without getting stuck.

## Phase 7: Release

- [x] **Main menu (S).** The first screen: the title in paint colors, a painting that fills in pictures of unlocked levels in a sweep (not stroke by stroke, which would show the solutions), the stars earned, and Play (or Continue), Levels and Settings. The settings moved here from the level select screen, which has a Menu button instead.
- [ ] **App identity (S).** Name, icon, splash screen, and an application ID to replace the `com.DefaultCompany...` template value. The ID cannot change after publishing.
- [ ] **Clean up (S).** Remove unused template packages and the leftover `Assets/Main.unity` if it is not needed.
- [ ] **Monetization (L).** Free with ads, and a one-time purchase to remove them. Not started:
  - [ ] **When ads show.** Only between levels, when leaving a won or lost level; never in the first pack; at most one per few finished levels and some minutes apart; never after the purchase. Keep the rule in `Assets/Rules/` so it can be tested.
  - [ ] **Ad network.** Choose one (Unity LevelPlay or Google AdMob), create the account and ad units, add its package, and keep it behind an interface so the Editor can use a stand-in.
  - [ ] **Consent.** Ask for consent to personalized ads before loading any (GDPR, through the network's consent tool such as Google UMP), with a way to change it in the settings.
  - [ ] **Purchase.** Add Unity IAP, set up a `remove_ads` product in Google Play (and App Store), and add Remove ads and Restore purchases to the settings.
  - [ ] **Check the balance.** Watch whether testers find the ads too often, and tune when they show.
- [ ] **Store preparation (M).** Developer accounts, signing, screenshots, description, privacy policy (covering the ad network and its tracking), age rating, and the data safety form, which ads affect.
- [ ] **Beta, then launch (M).** TestFlight and/or Google Play testing. Fix crashes and levels where people get stuck.

## Later, if the game proves itself

Daily puzzle, player-made levels and sharing, hints based on recorded solutions, symmetry as a mechanic, tablet and web versions. Rules per level: optional settings in the level file, so a pack can introduce one: at most N corners per stroke, no diagonal lines, locked cells that can not be painted over once correct, or a number of strokes per color.

## Decisions

| Decision | Needed by | Suggestion |
| --- | --- | --- |
| Is undo free? | Phase 1 | **Decided:** yes, but only for the last stroke. That fixes a slip without replacing planning. **Changed in phase 6:** no undo, as it made trial and error free. |
| What happens when moves run out? | Phase 1 | **Decided:** a panel with "restart" ("undo" until phase 6). |
| Tap corners or drag? | Phase 4 | **Decided:** both work. Watch which one testers use. |
| Android, iOS or both first? | Phase 4 | The phone you own; testing is easiest there. |
| Star limits for the first levels? | Stars | **Decided:** 3 stars at the recorded solution, 2 with one stroke more, 1 with three more. This is also the default for new levels. **Changed in phase 6:** 1 star with two more. |
| What are stars used for? | Phase 6 | **Decided:** unlocking packs of 10 levels, so that the stars are worth earning. |
| Which shapes can a stroke have? | Phase 6 | **Decided:** convex only, to try out. Options were **convex only:** rectangles, triangles, diamonds and octagons still work, but no L, staircase or plus, so overlapping shapes need an order; drawing stays as it is. **A fixed set** (rectangle, triangle, diamond) is the strictest, and could be drawn by dragging instead of tapping corners, but changes the input. **At most N corners** is easy to explain, but a 4-corner shape can still be concave. A corner limit can still come as a rule per level. |
| Free, paid or ads? | Phase 7 | **Decided:** free with ads between levels, and a one-time purchase to remove them. Ads add privacy and consent work. |
