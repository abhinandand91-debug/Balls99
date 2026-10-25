# Art Brief — Neon Brick-Breaker (portrait mobile)

Everything a designer needs to redo the game's art in Figma (or with Figma AI / an image generator) and drop it straight into the Unity project.

- `screenshots/` — the current build: loader, menu, aiming, board, shooting, pause, shop, flat and 3D views (540x1170, scale up 2x for a 1080x2340 frame).
- `current_assets/ui/` — every current UI sprite at its export size. Use them as size and silhouette references.
- `current_assets/world/` — soft textures used in the 3D scene (glows, sparks, trails). These are optional.
- **Delivery:** export PNGs with the exact file names below into `Assets/Balls99/Art/Custom/`, then run **Balls99 ▸ Build Project**. Custom files replace the generated ones, keep their 9-slice borders and are packed into the UI atlas automatically.

> **Name and logo:** "99 Balls" belongs to another studio. Design an original title and logo (placeholder: **NEON DROP**) before publishing. The prompts below avoid the trademark.

---

## 1. Style guide

**Mood:** 80s synthwave arcade. A dark night sky, a striped retro sun on the horizon, a magenta perspective grid, and neon tubes that glow. It should feel premium and juicy, not cluttered.

**Palette**

| Role | Hex | Use |
|---|---|---|
| Ink (glass fill) | `#0D031F` at 94% | button and card fills |
| Night top | `#03000D` | sky top |
| Horizon magenta | `#6B086B` | horizon band, grid floor |
| Neon pink | `#FF33BF` | primary accent, home, titles glow |
| Neon cyan | `#26F2FF` | secondary accent, shop, rails |
| Neon violet | `#9E52FF` | settings, pause, borders |
| Neon yellow | `#FFE033` | play button, stars, trophy, best score |
| Neon lime | `#B3FF4D` | speed badge |
| Neon green | `#33FF99` | revive, toggles on, selected |
| Sun gradient | `#FF9E1F` → `#F21480` | retro sun |

**Block tiers** (hit points 1, 2-3, 4-7, 8-15, 16-31, 32-63, 64-127, 128+):
`#FF3373` `#FF801F` `#FFE626` `#73FF40` `#1AF2FF` `#4D80FF` `#AD52FF` `#FF40F2`

**Type:** Baloo 2 ExtraBold (SIL OFL, already in the project). Titles are italic with a white-to-pink/cyan vertical gradient and a soft pink glow. Numbers are bold white with a coloured glow.

**Neon recipe for every widget:**
1. Dark glass fill (Ink).
2. A 6-8 px bright neon outline.
3. A soft outer glow in the same colour (blur 24-40, about 45% opacity).
4. A small white gloss arc at the top-right.
5. The icon in a lighter tint of the neon colour (mix in about 45% white).

**Rules**
- Export on a transparent background, sRGB, no drop shadow baked in unless it's listed.
- Keep glows inside the canvas. Leave 4 px of empty padding at the edges.
- Draw white or greyscale where "tintable" is listed. The game tints those at runtime, so one asset serves every colour.

---

## 2. Screens (reference: `screenshots/`)

| Screen | File | What's on it |
|---|---|---|
| Loader | `0_loading.png` | Sky, sun and grid. The logo drops in, a ball hops along the progress bar, tips cycle underneath. |
| Menu | `1_menu.png` | Star counter, settings, logo, Play (yellow), Shop (cyan), trophy and best score. |
| Aiming | `2_aim.png` | Score, pause, "Slide to shoot" hint above the board, hand under the ball. |
| Board | `3_board.png`, `7_flat_shooting.png` | Flat top-down board: neon grid, puck blocks with numbers, +1 rings, stars. |
| 3D view | `8_tilted.png` | Same board inclined under the synthwave sun. |
| Pause | `5_pause.png` | Glass card with Resume, Restart and Home pills. |
| Shop | `6_shop.png` | 3-column grid of ball skins with star prices. |
| Game over / Settings | *(not captured)* | Score, best, Revive (★ cost), Restart and Home; Sound, Music, Vibration and 3D View toggles. |

The canvas reference is **1080 x 1920 portrait**, matched on width. Taller phones get extra height at the top and bottom, so keep key UI inside the central 1080x1920.

---

## 3. Asset list (exact names and export sizes)

`9-slice L/R` = border in pixels on the left and right that must stay unstretched. Pills have round end caps exactly half their height.

### UI shapes (tintable, white or greyscale)

| File | Size (px) | 9-slice | Notes |
|---|---|---|---|
| `pill.png` | 512x256 | L/R 128 | Button fill. Vertical greyscale gradient (white top → ~80% bottom). |
| `pill_outline.png` | 512x256 | L/R 128 | Ring only, 12 px stroke, inset 5% from the edge. |
| `pill_glow.png` | 512x256 | L/R 192 | Soft outer glow of a pill, fading to 0 at the edges. |
| `card.png` | 256x256 | 96 all sides | Popup card fill, corner radius ~96 px. |
| `card_outline.png` | 256x256 | 96 all sides | Card border ring, 9 px stroke. |
| `circle.png` | 512x512 | — | Solid disc (round buttons, toggle knob). |
| `ring.png` | 512x512 | — | Ring for round buttons and the shop "selected" mark, ~18 px stroke. |
| `glow.png` | 256x256 | — | Radial soft glow, white centre → transparent. |
| `ball.png` | 512x512 | — | Shaded sphere in greyscale, key light top-left, specular dot, darker lower rim. |
| `gloss.png` | 128x128 | — | Thin white arc highlight (top-right quarter of a circle). |

### Icons (white, tintable, 256x256, centred with ~10% padding)

`star.png` `play.png` `pause.png` `gear.png` `cart.png` `trophy.png` `home.png` `restart.png` `arrow_down.png` (recall) `fast.png` (fast-forward) `close.png` `check.png`

### Character / illustration

| File | Size | Notes |
|---|---|---|
| `hand.png` | 512x512 | Cartoon pointing hand, index finger up, white fill with dark ink outline (`#1F1433`), fingertip near the top centre. Not tinted. |

### World textures (optional, white on transparent, tintable)

| File | Size | Notes |
|---|---|---|
| `spark.png` | 64x64 | Soft round spark |
| `ring_soft.png` | 256x256 | Soft glowing ring (shockwave, +1 pickup) |
| `streak.png` | 64x128 | Ball trail: bright at the top edge, fading downwards and to the sides |
| `glowline.png` | 32x32 | Horizontal gaussian band (rail light spill), tileable vertically |
| `blob.png` | 64x64 | Soft radial falloff |

### New assets the project doesn't have yet (recommended)

| Asset | Size | Notes |
|---|---|---|
| App icon | 1024x1024 | Plus an Android adaptive icon: 432x432 foreground and background layers, safe zone 264 px |
| Logo lockup | 1400x700 | Original title in neon style, transparent background |
| Store feature graphic | 1024x500 | Google Play |
| Store screenshots | 1080x1920 | 5-8 frames using the screenshots as a base |

---

## 4. Prompts

### 4.1 Figma AI — design system page (paste first)
```
Create a mobile game UI design system page in a neon synthwave style for a portrait 1080x1920 arcade brick-breaker.
Background: deep night sky #03000D fading to magenta horizon #6B086B, a striped retro sun (#FF9E1F to #F21480) and a magenta perspective grid floor.
Components, each as a separate frame on transparent background:
- Pill buttons 460x210: dark glass fill #0D031F at 94%, 8px neon outline, soft outer glow in the same colour, small white gloss arc top-right, centred icon in a light tint of the colour. Variants: yellow #FFE033 (play), cyan #26F2FF (shop/restart), pink #FF33BF (home), green #33FF99 (revive with label).
- Round icon buttons 140x140 in the same style: violet #9E52FF (settings gear, pause), pink (recall arrow, close X).
- Popup card 820x1120: dark glass with rounded corners (60px), 4px neon border, soft glow.
- Toggle switch 190x96: pill track green when on, muted violet #402666 when off, white knob.
- Star counter and trophy with best score in yellow with glow.
Typography: Baloo 2 ExtraBold; titles italic with white-to-pink gradient and pink glow.
Clean, premium, juicy, high contrast, no clutter, no text other than labels.
```

### 4.2 Figma AI — screens
```
Using the neon synthwave design system, design these portrait 1080x1920 mobile game screens:
1) Loading screen: logo of two neon rings with the number 9 inside each (pink and cyan) above an italic gradient title "NEON DROP", retro sun and grid floor behind, a rounded neon progress bar with a small glowing ball hopping on it, percentage below, a one-line tip at the bottom.
2) Main menu: star counter top-left, settings gear top-right, the logo centred in the upper third, a large yellow Play pill, a smaller cyan Shop pill below it, a glowing trophy with the best score near the bottom.
3) In-game HUD over a dark glass board with a faint violet cell grid: big white score top-centre, star counter top-left, pause top-right, "SLIDE TO SHOOT" hint in the gap above the board, a pointing hand under the launch line, a pink recall button bottom-right, a lime "x2" speed badge bottom-left.
4) Pause popup: "PAUSED" title, Resume (yellow), Restart (cyan), Home (pink) pills.
5) Game over popup: "GAME OVER", "NEW BEST!" tag, huge score, "BEST 51", green Revive pill with star cost, Home round button and a yellow Restart pill.
6) Shop popup: title, star balance, 3-column grid of 12 glowing ball skins in cards with star prices, the selected one ringed in green.
7) Settings popup: Sound, Music, Vibration and 3D View rows with neon toggles.
Keep all interactive elements at least 120px tall. Use the provided screenshots as layout reference.
```

### 4.3 Single-asset prompts (Figma AI "make image" or any image generator)
Generate each one separately on a transparent background, then export at the size in section 3.
```
Icon set, 13 icons, flat white glyphs on transparent, rounded friendly geometry, consistent 10% padding and stroke weight, mobile game style: star, play triangle, pause, gear, shopping cart, trophy, home, circular restart arrow, down arrow, fast-forward, close X, check mark.
```
```
Cartoon pointing hand, index finger up, three fingers curled, thumb to the left, chunky friendly mobile-game style, white fill with dark purple #1F1433 outline 14px, transparent background, 512x512.
```
```
Glossy 3D sphere in greyscale for runtime tinting: soft key light from top-left, small sharp specular highlight, slightly darker lower rim, no background, 512x512.
```
```
Neon arcade game logo: two overlapping glowing rings, pink #FF33BF and cyan #26F2FF, each containing a bold white number 9, above an italic chunky title "NEON DROP" with a white-to-pink gradient and soft pink glow, synthwave style, transparent background, 1400x700.
```
```
Android app icon 1024x1024: two glowing neon balls (pink and cyan) bouncing off a neon puck block with a white number, dark synthwave sky with a striped retro sun behind, bold and readable at small sizes, no text.
```

### 4.4 Optional 3D-scene prompts (for later, not needed for the drop-in)
```
Top-down neon puck game piece: short cylinder with a softly bevelled top edge, dark glass cap with a bright coloured rim ring, glowing sides, for a synthwave brick-breaker, transparent background, orthographic.
```

---

## 5. Hand-off checklist
- [ ] PNG, sRGB, transparent, exact file names and sizes from section 3
- [ ] Tintable assets are white or greyscale (no colour baked in)
- [ ] Pills have end caps exactly half their height; cards use a ~96 px corner at 256 px
- [ ] Copy into `Assets/Balls99/Art/Custom/`, then run **Balls99 ▸ Build Project (assets + scene)**
- [ ] Check every screen in Play mode (it starts from Boot) in both flat and 3D views
