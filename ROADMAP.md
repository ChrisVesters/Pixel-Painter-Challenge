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
  - [x] **Name.** Pixel Painter Challenge, in the store and under the icon (Android shortens it there). The main menu title shows it on two lines, like the splash screen.
  - [x] **Icon.** A grid being painted in a diagonal sweep in the title colors, with the last cells still unpainted, drawn by `Tools/icon/make_icon.py`. On Android an adaptive icon, with the monochrome layer for themed icons.
  - [x] **Splash screen.** The grid above the name in pixel letters, on the dark background, without the Unity logo.
  - [x] **Application ID and company name.** `com.cvesters.pixelpainterchallenge` for every platform, and CVesters. The ID follows the reversed-domain convention without a domain behind it, which the stores allow; change it before the first upload if a domain comes along.
- [x] **Clean up (S).** Removed the unused template packages (Version Control, Multiplayer Center, Visual Scripting, Timeline, Adaptive Performance, Mobile Notifications, and the 2D tools other than the Sprite and Tilemap editors) with their settings, and the leftover `Assets/Main.unity`, tile palette and UI Toolkit settings. Android Logcat stays, for testing on a phone. The built-in engine modules are left as they are, since IL2CPP strips unused engine code from builds.
- [ ] **Monetization (L).** Free with ads, built in; what is left is mostly outside the code:
  - [x] **When ads show.** Done in `AdSchedule` and `Ads`. Not before or after every level: one ad every 5 level starts, shown before the level opens. Restarting counts as starting a level, so 5 tries of the same level also show one. Never in the first pack. Keep the rule and the count in `Assets/Rules/` so it can be tested, and save the count so that closing the game does not reset it.
  - [ ] **Rewarded ads (M, optional).** Ads the player chooses to watch for something useful, such as a hint that shows the next stroke of the recorded solution. A reward must not help to earn stars, or the stars that open packs can be bought with ads; for example, a level won with a hint gives at most 1 star.
  - [x] **Ad network.** Google AdMob, through the Google Mobile Ads Unity plugin (11.7.0, from OpenUPM). Interstitials load after consent and reload after each one. The Editor shows the plugin's placeholders. An Android build includes the ad and consent SDKs.
  - [x] **AdMob account.** The account, the Android app and its interstitial ad unit exist, and their IDs are in the project (the app ID in Assets > Google Mobile Ads > Settings, the ad unit ID in `Ads`); iOS still uses test IDs. The GDPR consent message is published, and the form shows on a phone in the EU. Keep using test ads on your own devices.
  - [x] **Consent.** Google's User Messaging Platform asks at the start where required, before any ad loads. The settings get a Privacy button where it was asked, to change it. The form shows on a phone in the EU; the Privacy button and the ads themselves still need a check on a device.
  - [ ] **Check the balance.** Watch whether testers find the ads too often, and tune when they show.
- [ ] **Store preparation (M).** Developer accounts, signing, screenshots, description, privacy policy (in `docs/privacy.md`, served by GitHub Pages at https://chrisvesters.github.io/Pixel-Painter-Challenge/privacy, and linked from the AdMob consent message), age rating, and the data safety form, which ads affect.
  - [x] **Release build.** **Pixel Painter > Build for Google Play** checks the settings Play needs and builds a signed `.aab` into `Builds/`.
  - [x] **Listing and answers.** `docs/store/README.md` has the description, the content rating, target audience and data safety answers, and the steps in order. The store icon and feature graphic are drawn by `Tools/icon/make_icon.py` into `docs/store/`.
  - [x] **Privacy policy.** In `docs/privacy.md`, served by GitHub Pages at https://chrisvesters.github.io/Pixel-Painter-Challenge/privacy, and linked from the AdMob consent message.
  - [ ] **Developer account and upload key.** A new personal account must run a closed test with 12 testers for 14 days before production.
  - [ ] **Screenshots.** From a phone, at least 2.
  - [ ] **app-ads.txt.** At the root of the developer website, which needs a `chrisvesters.github.io` repository.
- [ ] **Beta, then launch (M).** TestFlight and/or Google Play testing. Fix crashes and levels where people get stuck.

## Puzzle types to explore

*Goal: new packs that each add one mechanism, so the game keeps changing after the first 100 levels.*

Each is an optional setting in the level file, off by default, so existing levels keep working. A pack introduces one with a tutorial step, and later packs can combine them. Anything that changes what a stroke may do or paint also has to go into `Tools/levels/outline.py` and `solve.py`, and the replay test has to know about it. Not started; order and sizes are a first guess.

The items are grouped by what they change.

### Strokes

- [ ] **Straight lines only (S).** No diagonal lines: `Outline` refuses them with a new `LineProblem`, like a crossing line. Since strokes are already convex, every stroke becomes a rectangle, so triangles can no longer cut corners and pictures with diagonals need staircases built from overlapping rectangles.
- [ ] **At most N corners per stroke (S).** `Outline` refuses a corner beyond the limit, with its own `LineProblem`. With 3 only triangles are left, with 4 also rectangles and diamonds, so octagons and other large shapes have to be built from several strokes. Easy to explain, and it combines well with straight lines only.
- [ ] **Mirrored strokes (M).** Each stroke is also painted mirrored across an axis shown on the grid (vertical, horizontal or diagonal). The puzzle is finding shapes that work on both sides, or that overlap their own mirror image. A stroke whose mirror leaves the grid is clipped. It was "symmetry as a mechanic" under "Later".
- [ ] **Stroke size limits (S).** A stroke covers at most N cells, or at least N. A maximum stops one huge background stroke; a minimum stops small strokes that fix single cells. The size is shown while drawing, and a shape that breaks the limit is refused on closing.
- [ ] **Touching strokes (S).** Every stroke must overlap or touch the previous one, which forces a path through the picture and makes the order matter even more. The first stroke is free.
- [ ] **Stamps (L).** The level gives a fixed set of shapes, possibly to be used in a set order, and the player only chooses where each goes and in which color. This is a different input (dragging a shape into place, perhaps rotating it), so it suits a pack of its own. *To decide:* whether stamps can be rotated, and whether every stamp has to be used.

### Colors and paint

- [ ] **Limited paint per color (M).** Each color has an amount of paint, shown on its paint button, and every cell a stroke covers uses one unit, including cells that were already correct. This pushes towards small, precise strokes, against the stroke limit that pushes towards large ones. *To decide:* whether paint replaces the stroke limit or comes on top of it, and whether running out of a color that is still needed loses at once.
- [ ] **Mixing paint (L).** Instead of every color being ready, the palette holds a few base colors, and the target colors have to be mixed. Two variants: *on the palette*, where the player combines base colors into a new paint button before using it (perhaps costing a stroke or some paint), or *on the grid*, where painting over a cell blends the new color with the old one, so the overlaps and their order make the colors. The second changes the puzzle the most, but `LevelGame`, the solver and the level design tools all have to model it. Either way, mixing needs a small fixed table that players can learn (red and yellow make orange, yellow and blue make green, red and blue make purple), not continuous color blending. *To decide:* which variant, and how the mixing table is shown to the player.
- [ ] **Fixed color order (S).** The brush moves through the colors in a set order, for example red, then blue, then yellow, then red again. The player chooses the shapes but not the colors. The paint buttons show the order and the next color instead of being selectable.
- [ ] **No color twice in a row (S).** A lighter version of the fixed order, and easy to explain: the button of the color just used is disabled for one stroke.

### Cells and the canvas

- [ ] **Blocked cells (M).** Cells that no stroke may cover, on or inside the outline. The shape is refused while drawing as soon as it would contain one, as far as that can be known before it closes, and otherwise on closing. They are shown as a distinct tile (a new layer) and count as correct, so they work like holes in the picture: shapes have to fit around them, which allows thin details that a stroke could not paint on its own.
- [ ] **Locked cells (S).** A cell can not be painted over once it is correct; a stroke that covers it leaves it as it is. This takes away the penalty for overpainting, so it suits easier packs or levels with a tight paint limit.
- [ ] **Fragile cells (S).** Cells that can be painted only once, in any color. Painting one the wrong color means restarting, so they decide which stroke has to come first.
- [ ] **Pre-painted canvas (S).** The level starts from a picture instead of white, often the previous level's picture, and has to be turned into a new one: day into night, a tree through the seasons, a house being built. The level file gets a start grid next to the target grid. Cheap to build, and it gives packs a story.
- [ ] **Masking tape (L).** A tool that covers cells, uses a stroke, and protects them from the strokes after it until it is removed (all at once, at no cost, or when the level ends). Real painters work like this, and it lets the order of strokes leave concave shapes and holes that a convex stroke can not paint. *To decide:* whether tape has its own outline rules, and how removing it works.
- [ ] **Paint only on white (S).** A stroke only colors cells that are still unpainted. The opposite of overpainting, so the order flips: details first, background last.

### The grid

- [ ] **Sections (M).** The grid is split into sections by walls (blocked cells, or lines between cells), and a stroke stays within one section. Either only the current section can be painted, and the next opens when it is complete, or all are open but each has its own stroke limit. *To decide:* which of the two, and whether the stars count per section or for the whole level.
- [ ] **Large levels with a frame (L).** Pictures larger than the current 32 by 32 that the player zooms and pans, with pinch and two-finger drag, so that they do not conflict with drawing. Strokes can only be drawn inside a frame of limited size, for example the visible area at the closest zoom, which limits how large a single stroke can be. Needs changes to `RenderGrid.Place`, the layout, and a preview of the whole picture.
- [ ] **Wrap-around grid (M).** A shape that goes over one edge continues on the opposite side. It suits patterns and tiles more than pictures, and needs a way to draw across the edge, such as showing a copy of the grid's edge on each side. The fill in `Outline` has to handle it too.

### Tools

- [ ] **Fill bucket (M).** Uses a stroke and fills a connected area of one color with the selected color. It rewards painting areas that can later be refilled in one go. *To decide:* whether areas connect through diagonal neighbors.

### Ways to play

- [ ] **Memory mode (M).** The target is shown for a few seconds and then hidden, apart from the preview, or it is revealed bit by bit as neighboring cells become correct.
- [ ] **Exact count (S).** Win only with exactly N strokes, no more and no fewer. A finished picture before the last stroke is not a win yet, so the last strokes have to keep it correct.
- [ ] **Paint challenge (M).** An extra goal next to the stars, such as "use at most 60 cells of paint", for players who already have 3 stars. Shown on the level select screen once completed, and saved in `Progress`.

## Later, if the game proves itself

Daily puzzle, player-made levels and sharing, hints based on recorded solutions, tablet and web versions. New puzzle types are in the section above.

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
| Free, paid or ads? | Phase 7 | **Decided:** free with ads between levels. Ads add privacy and consent work. A one-time purchase to remove them is left out for now. |
| How often do ads show? | Monetization | **Decided:** one ad every 5 level starts, restarts included, not one per level. The alternative was **energy:** each level costs energy, which refills over time or by watching an ad. It earns more per player, but a puzzle game without undo is played by restarting, so energy would limit the core of the game, and players of puzzle games tend to dislike it. Rewarded ads for hints give a voluntary way to watch ads without it. |
