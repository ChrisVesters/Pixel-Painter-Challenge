# Google Play release

What the Play Console asks for, with the answers for this game, in the order it's done. The graphics in this folder are drawn by `python3 Tools/icon/make_icon.py`.

## 1. Developer account

- Create it at https://play.google.com/console ($25 once, and an identity check, which can take a few days). Publish as **CVesters**, with the contact address vesters.chris@gmail.com.
- **A personal account created after 13 November 2023 has to run a closed test with at least 12 testers, who stay opted in for 14 days in a row, before it can apply for production.** Plan the beta (step 6) around this. An organization account (needs a D-U-N-S number) doesn't have to.

## 2. Upload key

Google Play signs the app with its own key (Play App Signing). You sign each upload with an upload key that you keep. Create it once, **outside the repository**:

```sh
mkdir -p ~/keys
keytool -genkeypair -v -keystore ~/keys/pixelpainter-upload.jks -alias upload \
  -keyalg RSA -keysize 2048 -validity 10000
```

Back up the file and both passwords (a password manager is enough). A lost upload key can be reset through Play support, but that takes days. `.gitignore` ignores `*.jks` and `*.keystore` in case one ends up in the project.

In Unity: **Player Settings > Android > Publishing Settings**, turn on **Custom Keystore**, pick the file, enter its password, choose the alias `upload` and enter its password. Unity forgets the passwords whenever it restarts.

## 3. Build

1. Make sure **File > Build Profiles > Android** is the active profile, and turn off **Engine Diagnostics** there if it's on (it's saved per profile in `Library/`; the privacy policy says it's off).
2. Raise **Version** and **Version code** in Player Settings if needed. Every upload needs a higher version code than the last one.
3. Choose **Pixel Painter > Build for Google Play**. It checks the application ID, IL2CPP, ARM64, the target API level and the signing, and then builds `Builds/PixelPainterChallenge-<version>-<code>.aab`, with native debug symbols included so that Play can read the crash reports.

Already set: application ID `com.cvesters.pixelpainterchallenge`, minimum API 26, target API Automatic (36), IL2CPP, ARM64 only.

## 4. Store listing

**App name** (30 characters at most): Pixel Painter Challenge

**Short description** (80 at most):

> Paint pixel art in as few strokes as you can. A puzzle of shapes and order.

**Full description** (4000 at most):

> Every picture is a puzzle. Paint the grid to match the pixel art, using as few strokes as you can.
>
> A stroke is one shape: tap its corners on the grid, close it, and every cell on or inside it gets your color, including cells that were already right. So the question isn't only which shapes to paint, but in which order. Paint the background first and cut the details out of it? Paint big and fix the edges? Every level has a solution, and the stars tell you how close you are to it.
>
> • 100 hand-made levels in 10 packs, from a simple square to detailed pictures
> • Earn up to 3 stars per level by finishing in fewer strokes
> • Stars open new packs of harder pictures
> • Lines go straight or at 45°, and every shape has to be convex: no L-shapes, no shortcuts
> • A short tutorial shows the ropes in the first levels
> • Color symbols for color-blind players
> • Sound, vibration and animations can each be turned off
> • Plays offline
>
> No timers, no energy and no lives: take as long as you like, and restart as often as you need.
>
> Free, with an ad every few levels after the first pack.

Check the description against the game before publishing: change it whenever packs, levels or rules change.

**Graphics**

- App icon: `Icon 512.png` (512 × 512).
- Feature graphic: `Feature Graphic.png` (1024 × 500, no transparency).
- Phone screenshots: at least 2, best 4 to 8, portrait. Set the Game view to a fixed 1080x1920 resolution, press Play and choose **Pixel Painter > Take Store Screenshot** (Cmd+Shift+K) on each screen; they are saved without transparency in `screenshots/`. From a phone, `adb exec-out screencap -p > shot.png` works too. Suggested: the main menu, a level being drawn (outline in progress), a level almost done, the end panel with 3 stars, the level select with packs. Turn the test device's ads off or take them before an ad shows. Tablet screenshots (7" and 10") are optional but needed to be featured on tablets.

**Category:** Game > Puzzle. **Tags:** puzzle, logic, pixel art (pick from Play's list). **Contact:** vesters.chris@gmail.com. **Website:** see app-ads.txt below.

## 5. App content (Policy > App content)

- **Privacy policy:** https://chrisvesters.github.io/Pixel-Painter-Challenge/privacy
- **Ads:** yes, the app contains ads.
- **App access:** all functions are available without special access.
- **Target audience:** 13 and older (the privacy policy says the game isn't directed at children under 13). Choosing any age under 13 puts the app under the Families policy, which needs a Families self-certified ad setup and other ad settings.
- **Content rating:** fill in the IARC questionnaire as category *Game*; no violence, sexual content, language, drugs, gambling or user interaction. Expect PEGI 3 / Everyone.
- **Advertising ID:** yes, used for *Advertising or marketing* (the AdMob SDK adds the `AD_ID` permission).
- **Data safety:** the game itself collects nothing; everything comes from the AdMob and UMP SDKs. Check this against Google's current AdMob disclosure (https://developers.google.com/admob/android/privacy/play-data-disclosure) before submitting:
  - Data collected: **Location** > approximate location (from the IP address); **App activity** > app interactions; **App info and performance** > crash logs and diagnostics; **Device or other IDs** > device or other IDs (advertising ID).
  - Purposes: advertising or marketing, analytics, fraud prevention, security and compliance.
  - Shared: no (Google is the service provider processing it on the app's behalf, per Google's guidance).
  - Processed ephemerally: no. Required or optional: required.
  - Encrypted in transit: yes.
  - Account deletion: not applicable, the game has no accounts.
- **Government app, financial features, health, news:** no.

## 6. app-ads.txt

AdMob checks an `app-ads.txt` at the root of the developer website set in the store listing; without it, fewer advertisers bid. GitHub Pages serves this repository under a path, `chrisvesters.github.io/Pixel-Painter-Challenge/`, but the file has to be at the root of the host. So:

1. Create a repository named `chrisvesters.github.io` with Pages turned on, containing a file `app-ads.txt`:
   ```
   google.com, pub-3447797339147191, DIRECT, f08c47fec0942fa0
   ```
2. Set the store listing's website to `https://chrisvesters.github.io`.
3. AdMob checks it within a day or so after the app is published (Apps > app-ads.txt in AdMob).

## 7. Testing, then production

1. **Internal testing** first: up to 100 testers by email, available within minutes. Install from Play on a phone and check the consent form, an ad (on a registered test device), the Privacy button in Settings, and progress saving.
2. **Closed testing** with at least 12 testers for 14 days (required for a new personal account, see step 1). Collect where people get stuck and which 3-star limits they beat.
3. **Production**: apply for access in the Dashboard, then send the release for review (a few days for a new app). Consider a staged rollout.

Watch **Android vitals** (crashes, ANRs) in the Play Console after each release.
