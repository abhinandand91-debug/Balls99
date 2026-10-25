# Neon Drop (portrait, Android) — Unity 6000.3.10f1, URP 17.3

A portrait remake of the 99 Balls 3D playable, built only from Unity primitives (sphere, cylinder, quad, cube),
custom URP shaders and sprites drawn from code. No Asset Store content.

## Look and sound (neon synthwave)
- **World:** synthwave sky (stars, striped sun, scrolling grid floor) whose horizon is locked to the board's far edge. Dark glass board with an anti-aliased cell grid that pulses on every row shift and glows red when blocks reach the last row. Neon tube rails that spill light onto the glass.
- **Blocks and balls:** neon pucks (dark cap, bright rim, coloured light pool) that flash white and squash on hit. Energy balls with a light pool and a velocity streak, all GPU-instanced. URP bloom (quarter resolution) and a vignette.
- **VFX:** one emit-only particle system each for stretched sparks, cube shards that bounce off the board, and flat shockwave rings. Combo popups at 3/5/8/12… breaks with a screen flash and camera shake. Green flash on revive, red on game over.
- **SFX:** everything is synthesised at startup (`Runtime/Synth.cs`: oscillators, filter, envelopes, echo). Hits and breaks climb a pentatonic ladder during a volley, so combos sound higher. There's a bass-thump break, an arpeggio pickup, a bell star and a riser for combos. An original 4-bar synthwave music loop renders on a worker thread. Sound, music and vibration each have a toggle in Settings.
- **UI:** dark glass widgets with neon outlines and glow, TMP glow font presets (cyan/pink/yellow), and a chrome-gradient italic logo.

## Rhythm and Daily (the hook)
- **Rhythm volleys:** `BeatClock` runs on the audio DSP clock at the music's 100 BPM, adjusted for output latency, and the music loop is scheduled onto its bar lines. Each release is judged: **PERFECT** (within ±75 ms) volleys hit for 2 damage and raise the groove multiplier x1→x4; **GOOD** (within ±150 ms) keeps it; **OFF BEAT** resets it to x1.
- **Cues:** a gold approach ring shrinks onto the launch ball and lands on the beat. The pucks, grid, sun, floor, aim dots and groove meter all pulse with the music, and a banner shows each judgement.
- **Points:** each hp of damage and each break (+5) is multiplied by the groove; a PERFECT release adds a 25 × groove bonus. The HUD shows points large, plus the row and groove.
- **Audio sync:** Settings ▸ AUDIO SYNC ▸ TUNE plays a sample-accurate metronome on the beat grid. You tap along 8 times, and the median offset (clamped to ±250 ms) becomes `BeatClock.UserOffset`. It covers speaker and Bluetooth delay plus touch latency, and is saved as `audioOffsetMs`.
- **Daily:** `DailySeed` seeds the row generator from the UTC date, so everyone gets the same board. Today's best is tracked separately, and revive is disabled to keep it fair.

## Boot and camera
- **Boot scene** (`Scenes/Boot.unity`, first in the build): synthwave backdrop and a neon loader. The two "9" rings drop in with a bounce and the title pops in. A glowing ball hops along the progress bar with a trail, and tips cycle underneath. `BootLoader` streams the Game scene asynchronously, holds activation for a short minimum so the intro plays, then fades to black, and `SceneFader` fades the game in.
- **Views:** **Flat** (default) looks straight down with a narrow lens, like a clean 2D playfield where the pucks keep a hint of depth. **3D VIEW** in Settings switches to the inclined synthwave view. The choice is saved.
- **Living camera:** while aiming, the camera orbits a couple of degrees towards your aim, a parallax that shows the sides of the pucks. Breaks punch the lens in (harder on combos), big hits shake, and a slow breathing drift keeps the frame from ever being static. World labels and stars billboard to whichever view is active.

## Open and play
1. Open this folder in Unity Hub with **6000.3.10f1** (Android Build Support is installed for it).
2. Open `Assets/Balls99/Scenes/Boot.unity` (or `Game.unity` to skip the loader), set the Game view to a portrait size (for example 1080x1920), and press Play.
3. Controls: press anywhere and slide sideways to aim, then release to shoot. The ↓ button recalls the balls. The game speeds up ×2 / ×3 after 6 s / 12 s.

## Android build
`File ▸ Build Profiles ▸ Android ▸ Switch Platform`, then Build. Player settings are already applied:
portrait only, IL2CPP, ARM64, package `com.balls99.game`, linear colour space, no Unity splash.

## Rules (same as the original)
- Balls move at a constant speed with no gravity or friction and reflect perfectly off the walls and the round blocks.
- Every hit removes 1 from a block. A block's colour shows its hit points (log2 tiers: red → orange → yellow → green → cyan → blue → purple → pink).
- Each new row has blocks worth the level (sometimes ×2 from level 6), exactly one **+1 ball** pickup, and sometimes a ★.
- The first ball to land sets the next launch point. The others roll to it.
- The run ends when a block crosses the line. ★ buy ball colours in the shop, or a revive (20 ★, once per run, clears the 3 lowest rows).

## Architecture
```
Scripts/Core      pure C#, unit tested: no scenes, no MonoBehaviours
  BoardRules        geometry + physics constants (board plane, Vector2.y = world Z)
  BoardModel        row-major grid of Cell {kind, hp}; ShiftDown / WillCrossLine
  RowGenerator      seeded row builder (pickup, blocks, star)
  BallSimulation    sub-stepped constant-speed physics, 3x3 grid-cell broad phase, aim ray-cast
Scripts/Data      GameConfig (ScriptableObject: rules, turn timing, palette, skins, render assets)
Scripts/Runtime   GameController (turn state machine) + views and services
  BoardView         pooled block / pickup views, row-shift slide on one shared transform
  BallsView         every ball + shadow via Graphics.RenderMeshInstanced (no GameObjects per ball)
  AimController     slide-to-aim, dotted trajectory with one bounce (instanced)
  CameraRig         solves camera distance/offset so the board fits any portrait aspect; screen shake
  FxService         one ParticleSystem.Emit for every burst + pooled floating "+1" texts
  AudioService      synthesised SFX (no audio files), voice pool, per-sound throttling
  Haptics           Android VibrationEffect through cached JNI objects
  SaveService       PlayerPrefs JSON (best, stars, skins, settings)
Scripts/UI        UIManager routes GameState → screens; Menu, Hud, Pause, GameOver, Shop, Settings
Shaders           NeonBlock, NeonBall, Unlit (glows/trails/particles/rails), Board (grid), Background (synthwave sky), Toon (legacy)
Editor            ProjectBuilder + SpriteFactory: rebuild every asset, prefab and the scene from code
```
Data flows one way: `BallSimulation` → `ISimulationListener` (GameController) → views/FX/audio. UI reads the controller's events and calls its public API.

### Performance notes
- Block bodies (a generated 64-segment bevelled puck) and their glow pools are GPU-instanced from the board model, with one draw per hp tier plus one for flashing blocks. Only the number labels are objects, and they share one TMP material so URP dynamic batching merges them.
- All UI sprites are packed into `Art/UI.spriteatlasv2` (ASTC 4x4 on Android), so the canvas renders from one texture. World materials load their source textures directly, because `sprite.texture` returns the atlas page.
- The GPU Resident Drawer is off: its shader variants get stripped from player builds, which gave a black screen, and the game already instances its own geometry.
- The frame rate follows the display (60-120 Hz).
- Physics cost is O(balls × substeps × 9 cells), with no PhysX, no colliders and no allocations per frame.
- Balls, shadows and aim dots are drawn instanced: a few draw calls for any number of balls.
- Views animate in a single owner `Update` (or enable their own `Update` only while animating). Every view is pooled.
- URP is set to one forward pass with no shadow maps, HDR, depth or opaque texture, and 4x MSAA. Target frame rate is 60.

## Custom art (UI revamp)
- Designer PNGs live in `Assets/Balls99/Art/Custom/`. `SpriteFactory` uses them instead of drawing its own, scales their 9-slice borders to the exported size, and imports them as Full Rect so the atlas never trims their transparent margins (trimmed glows showed hard edge lines).
- Branding is in `Assets/Balls99/Art/Branding/`. `AppIcons` sets the 1024 icon as the default/legacy/round icon and the 432 px foreground/background layers as the Android adaptive icon. Editable SVG sources are in `Docs/ArtSource/`.
- The play icon only gets the +8 px optical nudge when it's the generated version; the designer's is already centred.

## Rebuilding generated content
`Balls99 ▸ Build Project (assets + scene)` regenerates sprites, the TMP font asset, materials, config, prefabs and the scene.
From the command line, run it as two editor launches:
```
Unity -batchmode -nographics -quit -projectPath . -executeMethod Balls99.EditorTools.ProjectBuilder.CreateAssets
Unity -batchmode -nographics -quit -projectPath . -executeMethod Balls99.EditorTools.ProjectBuilder.BuildScene
```
Tune gameplay in `Assets/Balls99/Data/GameConfig.asset`. If you rebuild, re-apply edits to the config's skins list or change them in `ProjectBuilder.BuildConfig`.

## Tests
- EditMode `Tests/EditMode/CoreTests` (9 tests): bounces, block destruction, shallow-angle escape, balls staying on the board at 3× speed, recall, pickups, row generation, shifting and the aim cast.
- PlayMode `Tests/PlayMode/GameFlowTests`: plays a full run to game over and restarts, and checks recall. `CaptureScreens` is opt-in: set `BALLS_SHOTS=<dir>` and run with graphics on.

## Fonts
The original's display font is the game's own asset and is not available, so this uses **Baloo 2 ExtraBold** (SIL OFL, licence in `Fonts/OFL.txt`). It is the closest free heavy, rounded match. To use a different font, drop a TTF in `Assets/Balls99/Fonts`, point `FontTtf` in `ProjectBuilder` at it, delete the old `SDF` asset and rebuild.

## Name and package
The game ships as **Neon Drop** (`com.jsstudios.neondrop`), set in `ProjectBuilder.ApplyProjectSettings`. The menu and boot screens use `Art/Branding/neon_drop_logo.png`. The repository and C# namespaces still use the working name `Balls99`.
