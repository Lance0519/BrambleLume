---
title: BRAMBLELUME: Knight of the Last Lantern (Game Concept, basis for the whole game)
version: 1.0
updated: 2026-11-21
project_owner: Justine Lance S. Martin
partner: Jaron R. Condes
platform: Android (mobile), landscape, offline, free
engine: Unity 2D URP (one fixed LTS), pixel art
asset_packs: 6 Unity Asset Store packs (section 3.2)
ai_mode: builder   # see AGENTS.md; approval record at the top of that file
---

# BRAMBLELUME: Knight of the Last Lantern

> A pixel-art 2D action platformer for Android. A lone knight carries the last ember of light through the Bramblewood, fighting mushrooms, goblins, skeletons and flying eyes, to relight the Heartlantern.

**This file replaces the earlier LUX PROTOCOL concept.** The earlier energy-diamond design is retired because the game now uses six Asset Store packs (hero knight, monsters, tilesets, biome and UI). Files named `LUX_*`, `SECTOR_01_LAYOUT.md`, `MECHANICS_FLOW.md`, `GAME_FLOW.md`, `GRID_TOPOLOGY_MAP.md` and `LUX01_MODEL_v2.md` are **archived** (keep them in `/Docs/archive`; ideas such as the editable-scene rule, the flow structure and the screen router are reused here).

---

## 0. Agent quick reference

**Read order:** `AGENTS.md` (rules) then this file (the single source of truth for the game). If a chat message and this file disagree, say so and ask which wins. Never invent a value: every number marked **TUNE** may be changed after playtests and must live in a ScriptableObject.

**Facts that must not be guessed**

| Fact | Value |
| --- | --- |
| Title | BRAMBLELUME: Knight of the Last Lantern |
| Genre | 2D side-scrolling action platformer (pixel art) with melee combat |
| Platform | Android, landscape, offline, free, no ads, no in-app purchases |
| Stages in the first release | **5** (section 5) |
| Hero health | 5 hearts. Stamina: 3 orbs |
| Stars | 3 per stage (15 total): clear, all 3 gems, no defeat |
| Enemies | Mushroom, Goblin, Skeleton (shield), Flying Eye (+ elite Skeleton Warden in stage 5) |
| Art | Only the six imported packs. Placeholders only where a pack has no asset (section 3.3) |
| Scenes | Boot, Menu, LoadingScene, Stage_01 to Stage_05 |
| Team | Martin (mechanics, scripts, hero, screens, stages 1 to 3), Jaron (enemies, stages 4 and 5, audio, release items): proposal in section 4 |

**Editable-scene rule (mandatory):** everything built in a scene is a normal, visible, editable object (see `AGENTS.md` section 6). Nothing is generated at run time.

---

# 1. Game Title and Genre

| Item | Detail |
| --- | --- |
| Working title | **BRAMBLELUME** (bramble = the thorny forest, lume = light) |
| Subtitle | Knight of the Last Lantern |
| Genre | 2D side-scrolling **action platformer** (classification: 2D Platformer) |
| Perspective | Side view, pixel art, parallax forest backgrounds |
| Platform | Android phones, landscape, offline, free to play |
| Session | 5 to 15 minutes; one stage is about 2 to 4 minutes |
| Audience | Ages 10 and up; fantasy action without gore (enemies fade or fall apart) |
| Name check | A quick web search found no existing game with this exact name (November 2026). Check Google Play and trademark records again before publishing |

**Story (short).** The Bramblewood was kept safe by lanterns whose light never failed. A creeping dark put the lanterns out, and the forest filled with mushrooms, goblins, skeletons and wandering eyes. One knight carries the last ember. Through five places, from the Mossy Trailhead to the Heartlantern Hollow, the knight relights the lanterns and the forest wakes again.

**Pillars**

1. **Readable, fair combat.** Every enemy attack has a clear windup you can block, roll or interrupt.
2. **Move well.** Run, jump, roll, wall slide and ledge grab feel good on a touch screen.
3. **Small and finishable.** Two developers, one month, five polished stages with the assets we have.
4. **Always editable.** Scenes and prefabs are hand-placed so the team can adjust everything.

---

# 2. Core Gameplay Mechanics

## 2.1 Objective and core loop

**Objective of a stage:** fight enemies to earn the **Sacred Torch** (escalating drop chance per kill, guaranteed on the final foe), reach the **interactable Lantern Post** atop an elevated landmark platform, and ignite it (`LIGHT` / `E`). Optional: find 3 gems.

**Core loop**

1. Enter a stage (intro banner).
2. Move and jump through the level, using ledges, walls and rolls.
3. Fight enemies with a 3-hit sword combo, a block and a roll until a **Torch** drops (safe-snapped to solid ground) into your HUD inventory pouch.
4. Collect coins, gems, apples, orbs, and chest keys (tracked in your 2-slot HUD pouch alongside the Torch).
5. Climb to the **elevated Lantern Post**, tap **LIGHT** (`E`/`F`) to ignite it, clear the stage, and earn stars (if defeated while carrying the Torch, you respawn at `PlayerStart` and the Torch returns to where you picked it up).
6. Unlock the next stage and repeat; after stage 5 the Heartlantern is relit.

## 2.2 Controls (mobile, landscape)

| Control | Position | Action |
| --- | --- | --- |
| LEFT / RIGHT buttons | Lower left | Move. Hold toward a wall in the air to wall slide |
| JUMP | Lower right | Jump (variable height). In the air against a wall: wall jump |
| ATTACK | Lower right | Tap to attack. Tap again in the window for combo 2 and 3 |
| BLOCK | Lower right | Hold to block. Press just before a hit for a **perfect block** |
| ROLL | Lower right | Roll in the facing direction (short invulnerability) |
| LIGHT (contextual) | Lower right (beside Attack/Block) | Appears near an unlit Lantern Post; ignites it with the Torch (or warns `NEED TORCH!`) |
| PAUSE | Upper right | Open the pause screen |
| HUD | Upper left + Top center | Hearts, orbs, and **Item Pouch (Torch always shown; Stage 2 Chest Key shown dynamically when held)**; top center: coins and gems |

Rules: every button is at least 24 canvas px (48 px on screen at 844 x 390) and its hit area is larger than the icon; multi-touch is required (move + jump + attack at once); the Android Back button opens Pause; the game pauses when the app loses focus. The layout can be mirrored, resized and repositioned in Settings (section 6.4). Keyboard in the editor only: A/D or arrows, Space (jump), J (attack), K (block), L (roll), **E / F (interact/light)**, Esc (pause).

## 2.3 Hero abilities and animations (Hero Knight pack)

Animation clips come from the pack. Frame rates are starting values (TUNE).

| Action | Frames | Rate | Loop | Rule |
| --- | --- | --- | --- | --- |
| Idle | 8 | 10 | yes | Default |
| Run | 10 | 14 | yes | Speed 6 tiles per second |
| Jump | 3 | 12 | no | Rising; holds the last frame |
| Fall | 4 | 12 | yes | Falling |
| Attack 1 | 6 | 14 | no | 1 damage; active frames 3 to 4 |
| Attack 2 | 6 | 14 | no | 1 damage; active frames 3 to 4 |
| Attack 3 | 8 | 14 | no | 2 damage, knockback, **breaks shields**; active frames 4 to 6 |
| Block Idle | 8 | 10 | yes | Held block |
| Block | 5 | 14 | no | Block start; first 0.15 s is the perfect window |
| Roll | 4 | 12 | no | Costs 1 orb; invulnerable 0.35 s |
| Ledge Grab | 4 | 10 | no | Hang on a ledge; Jump or Up climbs |
| Wall Slide | 4 | 10 | yes | Fall speed capped at 2 tiles per second |
| Hurt | 3 | 12 | no | Brief stagger, then 1 s of invulnerability (blink) |
| Death | 10 | 10 | no | Plays when hearts reach 0 |
| Block Effect | 10 | 20 | no | Spark effect on a blocked or perfect-blocked hit |
| Slide Dust | 10 | 20 | no | Dust while wall sliding and on landing |

**Movement values (TUNE):** run 6 tiles/s; jump height 3.2 tiles; jump distance about 6 tiles; coyote time 0.1 s; jump buffer 0.1 s; wall slide cap 2 tiles/s; wall jump launches away from the wall; roll distance 3 tiles. Level rule: gaps use at most 80% of the maximum jump.

## 2.4 Health, stamina and combat

| Item | Rule |
| --- | --- |
| Hearts | 5 maximum. Each normal hit takes 1 heart. Hearts at 0 means defeat |
| Orbs (stamina) | 3 maximum. Regenerate 1 orb every 2.0 s after 0.6 s without spending |
| Roll | Costs 1 orb. No orb, no roll |
| Block | Blocking a hit costs 1 orb and takes no damage. With 0 orbs the guard breaks and the hit lands |
| Perfect block | Press Block within 0.15 s before the hit: no orb cost (refund), attacker is stunned 0.8 s |
| Combo | Attack 1 then 2 then 3 within a 0.35 s window; missing the window restarts at Attack 1 |
| Hit stop | 0.05 s freeze on a hit for feel (toggle in Settings) |
| Invulnerability | 1 s after being hurt; during the roll |
| Hits | Hitbox triggers are switched on during the active frames (animation events) |

## 2.5 Enemies (Monsters pack)

| Enemy | Frames used | HP | Behavior | Counter | Drops |
| --- | --- | --- | --- | --- | --- |
| **Mushroom** | Idle 4, Run 8, Attack 8, Take Hit 4, Death 4 | 2 | Patrols 4 tiles, chases within 4 tiles, slow melee windup | Block, then hit | coin |
| **Goblin** | Idle 4, Run 8, Attack 8, Take Hit 4, Death 4 | 3 | Fast chaser (3.5 tiles/s), quick attack, short cooldown | Roll through, hit from behind | coin, small chance apple |
| **Skeleton** | Idle 4, Walk 4, Attack 8, Shield 4, Take Hit 4, Death 4 | 4 | Walks, raises a **shield** against frontal hits when you are near, then attacks | Hit from behind, or Attack 3 to break the shield | coin, gem (optional) |
| **Flying Eye** | Flight 8, Attack 8, Take Hit 4, Death 4 | 2 | Floats on a sine path; swoops at you from 6 tiles; 3 s cooldown; ignores ground hazards | Time the swoop, block or hit in the air | coin |
| **Skeleton Warden** (stage 5 elite) | Skeleton frames, tinted, larger knockback | 12 | Alternates shield and heavy attack (2 hearts), faster shield | Perfect blocks, Attack 3 | gem + opens the Lantern Post |

All damage to the hero is 1 heart unless stated. Take Hit staggers an enemy 0.33 s. Enemy attack hitboxes are active only on the strike frames (animation events). Enemy statistics live in `EnemyData` ScriptableObjects (TUNE).

## 2.6 Hazards, pickups and checkpoints

| Object | Source | Rule |
| --- | --- | --- |
| **Spikes** | Spikes tilemap | 1 heart, short knockback, return to the last safe ground, 1 s invulnerability |
| Pits | Level gaps and a kill zone | Fall = lose 1 heart and return to the last checkpoint |
| Coin | Pixel UI Icons (coin) | +1 coin (score) |
| Gem | Pixel UI Icons (gem) | 3 per stage; counts for the second star |
| Apple | Icons (apple) | +1 heart (maximum 5) |
| Potion | Icons (potion) | Refills all orbs and +1 heart; rare |
| Orb pickup | UI pack orb | Refills 1 orb |
| Key and chest | Icons (key, chest) | A key (shown in Inventory Slot 2) opens a chest that holds one gem (Stage 2) |
| **Torch** | Village Props Torch + HUD Slot 1 | Dropped by stage enemies (~5% first kill -> ramping curve -> **100% guaranteed on final foe**, safe-snapped to solid ground); held in Inventory Slot 1 to light the Lantern Post |
| **Lantern Post** | Road Lamp / Stump goal atop elevated stage peak | **Interactable (`LIGHT` / `E`)** when nearby; consumes the held Torch to ignite and clear the stage (if missing Torch, displays remaining foes count) |

Icons are 16 x 16 px; scale by whole numbers (x2 or x3) so they stay crisp.

## 2.7 Winning and losing

| Condition | Rule |
| --- | --- |
| **Win a stage** | Claim a **Torch** from defeated foes, reach the elevated **Lantern Post**, and tap **`LIGHT`** (`E`) to ignite it. The Stage Complete screen shows stars and stats |
| **Win the game** | Clear stage 5 (defeat King Slime for the Torch and relight the Heartlantern atop the Altar Spire). The Game Complete screen follows |
| **Lose (defeat)** | Hearts reach 0 (or a fatal fall). The hero plays Death (10 frames) and the **Defeated** panel appears |
| **After defeat** | Respawn at **`PlayerStart`** (0 checkpoints per continuous-run policy) with full hearts and orbs. If you held a **Torch**, it drops from your pouch and reappears at the exact spot you originally picked it up |
| Restart | Pause or Defeated panel: **Restart Stage** reloads the stage from zero |
| Game over | There is no permanent game over and there are no lives. Progress and unlocked stages are never lost |

**Stars (up to 3 per stage, best result kept):** 1 star for clearing the stage, 2 stars for collecting all 3 gems, 3 stars for clearing without being defeated. Total 15 stars.

**Adaptive assist (optional, on by default):** after 3 defeats at the same checkpoint, the game offers a one-time **+1 heart** for the next attempt. Taking it does not stop the player from earning stars.

**Score (for display only):** coin 10, gem 100, enemy 20 to 50 depending on type, no-damage bonus 100.

---

# 3. Visuals and Illustrations

## 3.1 Art direction

Charming, readable pixel-art fantasy: lush green forest, warm wood-framed UI, bright pickups. The camera is side view with layered parallax. Everything uses **point filtering** and whole-number scaling so pixels stay sharp. Colors come from the packs; the HUD uses warm wood and gold with red hearts and blue orbs. No text is baked into images; text uses a free pixel font (for example Pixelify Sans or Press Start 2P, both open licence).

## 3.2 The six asset packs (what each is used for)

| # | Pack | Provides (from the listing) | Used for |
| --- | --- | --- | --- |
| 1 | **Hero Knight: Pixel Art** | Hero: Idle 8, Run 10, Attack1 6, Attack2 6, Attack3 8, Block Idle 8, Block 5, Jump 3, Fall 4, Roll 4, Ledge Grab 4, Wall Slide 4, Hurt 3, Death 10, Block Effect 10, Slide Dust 10 | The player and its effects |
| 2 | **Monsters_Creatures_Fantasy 2** | Skeleton (Idle 4, Walk 4, Attack 8, Shield 4, Take Hit 4, Death 4), Mushroom (Idle 4, Run 8, Attack 8, Take Hit 4, Death 4), Goblin (same), Flying Eye (Flight 8, Attack 8, Take Hit 4, Death 4) | All enemies and the elite |
| 3 | **2D Pixel Art Platformer \| Biome: American Forest** | Forest biome tiles, backgrounds, trees and details | Stage 3 and stage 5 look, parallax, extra decoration |
| 4 | **Platformer Tileset: Pixelart Grasslands** | 4 tilemaps (grass, dirt, dirt background, spikes) and 14 decorations (5 grass tiles, 3 rocks, 2 trees, 2 bushes, 1 wooden sign, 1 stump) | Stages 1, 2 and 4 terrain; spikes; checkpoint sign; Lantern Post stump |
| 5 | **Pixel UI Icons Free: 16x16 Icons Sampler** | 20 outlined 16 x 16 icons: sword, bow, shield, helmet, potion, apple, coin, gem, key, chest, wood, pickaxe, map, heart, mana, star, poison, freeze, settings, check mark | Pickups, HUD counters, buttons, stage select, toggles |
| 6 | **2D Simple UI Pack** | 6 small buttons, horizontal large buttons, vertical large buttons, hearts and orbs (life and mana), panels | All screens, HUD hearts and orbs |

### 3.3 What the packs do not contain (decisions)

| Need | Decision |
| --- | --- |
| Jump, roll, arrow glyphs on touch buttons | Use the pixel font glyphs or small placeholder sprites; sword and shield icons for Attack and Block |
| Sliders, toggles, tabs, progress bar | Build from 9-sliced panels and small buttons; the check-mark icon is the toggle mark |
| Lantern Post art | Tree stump + floating gem icon (scaled x2) with a gentle pulse; lit state tints warm and adds sparks |
| Checkpoint states | The wooden sign: dim when inactive, warm tint when active |
| Enemy projectile or hit sparks | Not needed; use Block Effect and a 3-frame white flash on hit |
| Logo | Title text in the pixel font with an outline, placed on a UI panel |
| Audio and music | Not in the packs: source free-licence audio (section 9) |
| Missing decorations | Reuse and mirror pieces; if a stage needs more, use the Biome pack |

## 3.4 Camera and pixel settings (TUNE after import)

| Setting | Value |
| --- | --- |
| Tile size | Assumed 16 x 16 px. **Confirm after import** |
| Pixels Per Unit | Equal to the tile size (16) so 1 tile = 1 unit |
| Reference resolution | 422 x 195 (exactly half of 844 x 390). Pixel Perfect Camera on |
| Visible area | About 26 x 12 tiles |
| UI canvas | Canvas Scaler Scale With Screen Size, reference 422 x 195 (UI sprites at native pixel size), safe area respected |
| Texture import | Sprite (2D and UI), Filter Point, Compression None (or high quality), Mip maps off |
| Hero scale | Set the hero's PPU so it stands about 2 tiles tall. Confirm the visible character against the tile size after import (the sprite frames often have transparent padding) |
| Parallax | 3 to 4 layers from the Biome pack, slow horizontal scroll |

## 3.5 Concept mockups (what the game will look like)

These are wireframe concept mockups built with simple placeholder shapes in the intended layout. The final graphics come from the imported packs.

**Gameplay HUD:** hearts and orbs top left, coins and gems top center, Pause top right, move buttons lower left, Jump, Attack, Block and Roll lower right.

![Gameplay HUD](mockups/bl_01_hud.png)

**Main menu**

![Main menu](mockups/bl_02_main_menu.png)

**Stage select** (5 stages, stars per stage, locked stages greyed)

![Stage select](mockups/bl_03_stage_select.png)

**Pause**

![Pause](mockups/bl_04_pause.png)

**System settings** (controls tab with live preview)

![System settings](mockups/bl_05_settings.png)

**Loading scene** (knight runs along the progress bar, rotating tips)

![Loading scene](mockups/bl_06_loading.png)

**Defeated panel** (with the optional assist)

![Defeated](mockups/bl_07_defeat.png)

**Stage complete**

![Stage complete](mockups/bl_08_stage_complete.png)

---

# 4. Team Structure and Task Allocation

The group has **2 members** (no special permission for more than 3 members is needed). This is a proposal; confirm it together.

| Member | Role | Owns |
| --- | --- | --- |
| **Justine Lance S. Martin** | Lead Gameplay Programmer, Screens and Stages 1 to 3 | Project and asset import setup; hero controller, combat, health and stamina; Animator controllers; hazards, pickups, checkpoints, stage manager; save system; screen inventory (all screens), loading scene, settings; Stages 1, 2 and 3; builds |
| **Jaron R. Condes** | Enemies, Stages 4 and 5, Audio and Release items | Enemy prefabs, Animators and AI (Mushroom, Goblin, Skeleton, Flying Eye, Warden); Stages 4 and 5; audio sourcing and hookup; icon, store listing, privacy policy, credits; playtests and balancing notes |

Shared: playtesting, bug reports, asset register, Git hygiene, final documentation and presentation. Each member reviews the other's merges and is the other's backup.

## Task list

| ID | Task | Owner | Week |
| --- | --- | --- | --- |
| M1 | Project setup, repository, import and organize the 6 packs, pixel settings, layers and tags | Martin | 1 |
| M2 | Hero controller (run, jump, coyote, wall slide, ledge grab, roll) and Animator | Martin | 1 |
| M3 | Hero combat (combo, block, perfect block), hearts and orbs, hit feedback | Martin | 1 to 2 |
| M4 | Hazards (spikes, pits), pickups, checkpoints, Lantern Post, StageManager, StageData | Martin | 2 |
| M5 | Save system and settings data | Martin | 2 |
| M6 | Screen inventory: Boot, Loading, Menu, Stage Select, HUD, Pause, Defeated, Stage Complete | Martin | 2 to 3 |
| M7 | Settings screen with dynamic options, Edit Controls mode | Martin | 3 |
| M8 | Stages 1, 2 and 3 (tilemaps, decor, enemies placed, gems, checkpoints) | Martin | 2 to 3 |
| J1 | Enemy prefabs and Animators from the Monsters pack (4 enemies), EnemyData assets | Jaron | 1 to 2 |
| J2 | Enemy AI (patrol, chase, attack, shield, swoop), Take Hit and Death | Jaron | 2 |
| J3 | Skeleton Warden elite and Stage 5 arena logic | Jaron | 3 to 4 |
| J4 | Stages 4 and 5 | Jaron | 3 to 4 |
| J5 | Audio sourcing, AudioManager hookup, volume and mix | Jaron | 3 |
| J6 | Credits screen, icon, feature graphic, store listing, privacy policy | Jaron | 4 |
| B1 | Balancing, playtests every Friday, bug list | Both | 2 to 5 |
| B2 | Builds, closed test, release, final documents and presentation | Both (owner to confirm) | 4 to 5 |

---

# 5. The five stages (first release)

All stages: left to right traversal, 3 gems each, 0 checkpoints (continuous run), about 30 coins, escalating **Torch** drop from stage enemies, and an **interactable Lantern Post** perched on a dedicated **2-step Floating Sky Shrine** above the mid-late path (`Stage 1-4`) or post-arena Summit (`Stage 5`). Lengths are in tiles (TUNE). Build each stage from one-screen chunks so chunks can be reused.

| Stage | Name | Terrain and look | Length | Enemies | Hazards | New mechanic | Music | Est. time |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | **Mossy Trailhead** | Grasslands tileset, grass and dirt, tree and bush decor, sign as checkpoint | 150 | 5 Mushrooms | none, one pit | Move, jump, attack, combo, checkpoint | Bright, gentle | 2 min |
| 2 | **Goblin Meadow** | Grasslands tileset with rocks, dirt background cave entrance | 180 | 4 Mushrooms, 5 Goblins | Spikes | Roll, spikes, stamina orbs | Lively | 3 min |
| 3 | **Hollow Canopy** | American Forest biome, tall trees, vertical sections | 200 | 3 Goblins, 4 Flying Eyes | Spikes, pits | Wall slide, wall jump, ledge grab, flying enemies | Mysterious | 3 min |
| 4 | **Rootbone Cavern** | Dirt background tilemap, roots and stone, darker palette | 190 | 5 Skeletons, 2 Mushrooms | Spikes | Shields, block, perfect block, Attack 3 breaks shields | Tense | 3 to 4 min |
| 5 | **Heartlantern Hollow** | Forest biome and dirt background, glowing lantern area | 140 + arena | Mixed groups, then arena waves, **Skeleton Warden** | Spikes, pits | Mix of all; final arena | Epic | 4 to 5 min |

### Per-stage beats

| Stage | Beats |
| --- | --- |
| 1 | Run and jump over a 2-tile gap; first Mushroom (block it, then attack); combo practice; first checkpoint sign; gem on a high ledge; Lantern Post |
| 2 | Goblin ambush (roll through); spike corridor with a coin trail; key and chest side path; stamina orb pickups; two checkpoints; Lantern Post |
| 3 | Climb with wall slide and wall jump; ledge-grab shortcuts; Flying Eye gauntlet over pits; hidden gem behind a tree; Lantern Post |
| 4 | Single shielded Skeleton (teach block); pair of Skeletons; spike pits between ledges; perfect-block gem challenge; Lantern Post |
| 5 | Mixed run to the clearing; three arena waves (Mushrooms and Goblins, Skeletons, Flying Eyes); Skeleton Warden fight; relight the Heartlantern; ending |

### Difficulty curve
Stage 1 teaches (no hazards), 2 adds pressure (goblins, spikes, roll), 3 adds verticality (wall, ledge, air enemies), 4 adds defense (shield and block), 5 tests everything. Cut order if time is short is in section 8.4.

### Stage data (`StageData` ScriptableObject per stage)
`stageNumber`, `displayName`, `sceneName`, `biome`, `lengthTiles`, `checkpointCount`, `gemCount (3)`, `parTimeSeconds`, `musicId`, `tips[]`, `introBannerText`.

---

# 6. Screen inventory and flow

## 6.1 Screen list

| ID | Screen | Lives in | Purpose |
| --- | --- | --- | --- |
| P01 | Boot / Splash | Boot scene | Logo, load save and settings, init managers |
| P02 | **Loading scene** | LoadingScene (additive, persistent) | Between all scenes; dynamic (6.3) |
| P03 | Main Menu | Menu scene | Play, Settings, Credits, How to Play |
| P04 | Stage Select | Menu scene | 5 stages, stars, locks, total stars |
| P05 | Gameplay HUD | Stage scene | Hearts, orbs, coins, gems, Pause, touch controls |
| P06 | Pause | Stage scene | Resume, Restart Stage, Settings, Main Menu |
| P07 | **System Settings** | Menu and Stage scenes (same prefab) | Dynamic settings (6.4) |
| P08 | Defeated | Stage scene | Respawn, Restart Stage, Main Menu, assist |
| P09 | Stage Complete | Stage scene | Stars, stats, Next Stage, Retry, Stage Select |
| P10 | Confirm Dialog | Same scene as caller | Confirm Reset Progress and quit to menu |
| P11 | How to Play | Menu scene and first-run overlay | Controls and tips |
| P12 | Credits | Menu scene | Asset pack credits and team |
| P13 | Game Complete | Menu scene | Ending after stage 5 |
| P14 | Edit Controls | Settings child | Drag and resize touch buttons |
| P15 | Stage intro banner | Stage scene | 2 s banner `STAGE N: NAME` |

All screens are **hand-placed panels** driven by one `ScreenRouter` per scene (shows one main panel at a time, keeps a back stack, handles Back).

## 6.2 Flow

```mermaid
flowchart LR
  P01[P01 Boot] --> P03[P03 Main Menu]
  P03 -->|PLAY| P04[P04 Stage Select]
  P03 --> P07[P07 Settings]
  P03 --> P12[P12 Credits]
  P03 --> P11[P11 How to Play]
  P04 -->|tap unlocked stage| P02[P02 Loading]
  P02 --> P15[P15 Stage banner]
  P15 --> P05[P05 HUD / gameplay]
  P05 -->|Pause / Back / focus lost| P06[P06 Pause]
  P06 -->|RESUME| P05
  P06 -->|RESTART STAGE| P02
  P06 --> P07
  P06 -->|MAIN MENU| P03
  P05 -->|hearts 0| P08[P08 Defeated]
  P08 -->|RESPAWN| P05
  P08 -->|RESTART STAGE| P02
  P05 -->|Lantern lit| P09[P09 Stage Complete]
  P09 -->|NEXT STAGE| P02
  P09 -->|RETRY| P02
  P09 -->|STAGES| P04
  P09 -->|after stage 5| P13[P13 Game Complete]
  P13 --> P03
```

Back button: P01, P02 ignore; P03 press twice within 2 s to exit; P04 to P03; P05 opens Pause; P06 resume; P07 previous screen; P08 ignore (use buttons); P09 to P04; P10 cancel; P11, P12, P13 to P03.

Progress rules: stage 1 is unlocked at the start; clearing stage N unlocks N+1; best stars are kept; the CURRENT stage is the lowest unlocked stage with 0 stars and shows a NEXT tag. Restart and Retry skip the intro banner. No mid-stage save: if the app is killed, the attempt is lost; stars and unlocks are saved only on a stage clear.

## 6.3 Loading scene (dynamic)

A single **LoadingScene** is used for every scene change (menu to stage, stage to stage, restart).

| Element | Behavior |
| --- | --- |
| Background | Forest parallax (Biome pack), slow scroll; picks the biome of the **destination stage** |
| Title | `STAGE N` and the stage name, from `StageData` |
| Progress bar | 9-sliced panel with a gold fill driven by `AsyncOperation` progress (0 to 0.9 mapped to 0 to 100%) |
| Running knight | The Hero Knight **Run** animation (10 frames) runs along the bar; its x position follows the progress; on 100% it plays **Attack 1** once |
| Percent | `62%`, updated only when the integer changes (no per-frame allocations) |
| Tips (dynamic) | A rotating tip every 3 s chosen from `TipData` by context: stage number, first-time mechanics, number of recent defeats and the last defeat cause (e.g. after skeleton defeats show the shield tip). Never repeats the same tip twice in a row |
| Min display time | 1.2 s so the screen never flashes |
| Stuck guard | If loading takes over 8 s, show a small spinner and the text `STILL LOADING...` |
| Finish | Brief fade; `allowSceneActivation` only after the min time and 100% |
| Performance | Static bar (no running animation) when Battery Saver is on |
| Time | Uses unscaled time so it works with `Time.timeScale = 0` |

**Tip pool (examples, edit in `TipData`)**

| Tag | Tip |
| --- | --- |
| general | Tap Attack three times for a strong finishing blow |
| stage 1 | Press Block just before a hit for a perfect block |
| stage 2 | Roll through goblins; it costs one orb |
| stage 3 | Hold toward a wall while falling to slide, then jump |
| stage 4 | Skeletons raise their shield. Finish the combo to break it |
| stage 5 | Perfect blocks stun the Warden |
| after defeat | Collect apples to heal and signs to save your progress |
| spikes | Spikes cost a heart. Roll or jump over them |
| low orbs | Orbs refill over time. Do not run out before a fight |

## 6.4 System settings (dynamic)

Five tabs. Every change applies **immediately** (live preview) and is saved. The same `Panel_Settings` prefab is used from the Menu and from Pause.

| Tab | Setting | Type | Default | Dynamic behavior |
| --- | --- | --- | --- | --- |
| **Audio** | Master, Music, SFX | Sliders | 80, 70, 100 | Plays a sample sound when a slider is released; mute toggle; auto-mutes in the background |
| | Haptics | Toggle + strength (Low/High) | On, Low | Plays a short buzz as a preview |
| **Controls** | Layout | Presets: Right-handed, Left-handed | Right | Live preview mini-screen mirrors immediately |
| | Button size | Slider 80 to 130% | 100% | Preview resizes live |
| | Button opacity | Slider 40 to 100% | 80% | Live |
| | **Edit Controls** | Mode | n/a | Opens drag mode: move and resize each button on the real screen; Reset button; positions saved per aspect ratio |
| | Attack mode | Tap combo / Hold to auto-combo | Tap combo | Accessibility option |
| **Display** | Performance | Auto / High / Battery Saver | Auto | **Auto** watches frame time for 5 s and drops quality one step if below target; Battery Saver caps 30 fps and reduces particles and parallax |
| | Pixel Perfect | Toggle | On | Applies to the camera immediately |
| | Screen shake | Off / Low / High | Low | |
| | Show FPS | Toggle | Off | Developer aid |
| **Gameplay** | Difficulty | Story / Normal / Hard | Normal | Story +2 hearts; Hard -2 hearts and enemies 15% faster |
| | Adaptive assist | Toggle | On | Offers +1 heart after 3 defeats at one checkpoint |
| | Hit stop and flash | Toggle (Reduce flashing) | On | Reduced flashing lowers hit-flash intensity |
| | HUD scale | Slider 80 to 130% | 100% | Live |
| **Data** | Reset Progress | Button + confirm | n/a | Opens the Confirm dialog; keeps settings |
| | Language | English | English | Hook for more languages later |

**System-driven dynamic behavior (mobile)**

- **Battery saver suggestion:** when the battery is under 20% and not charging, show a toast `ENABLE BATTERY SAVER?` once per session.
- **Auto performance:** average frame time over 5 s; if below the target fps by 15%, lower the quality tier (particle density, parallax layers); never raises it without the player pressing High.
- **Aspect ratio awareness:** control positions are stored for 844 x 390, 960 x 360 and 780 x 360 families and re-anchored to the safe area.
- **Focus and interruptions:** pause automatically; resume only on tap.
- **Settings data:** `SettingsData` JSON with a version number; unknown or corrupted data resets to defaults without crashing.

## 6.5 Data saved

```
SaveData { version, stages[5] { number, unlocked, stars, bestScore, gems[3] }, settings { ... }, controlLayout { positions per aspect } }
```

---

# 7. Technical setup (Unity)

## 7.1 Project

| Item | Value |
| --- | --- |
| Unity | One fixed LTS version for both members; URP 2D template |
| Packages | 2D Sprite, 2D Tilemap Editor, 2D Pixel Perfect (URP), TextMeshPro, Input System (or legacy Input with UI events), 2D Animation not required |
| Build | Android, landscape, IL2CPP, ARM64, signed AAB, minimum API per Unity LTS defaults |
| Source control | Private Git repository, Force Text, Visible Meta Files, Git LFS for art and audio |
| Asset Store licence | Download each pack with your own account; keep the licence receipt; do not put third-party packs in a public repository |

## 7.2 Folders (under Assets/)

```
ThirdParty/        (imported packs untouched: HeroKnight, MonstersCreaturesFantasy2, BiomeAmericanForest, PixelartGrasslands, PixelUIIcons, SimpleUIPack)
Game/
  Art/             (sprite atlases, tile palettes, animator controllers, our prefab variants)
  Audio/           Music/ Sfx/
  Data/            StageData/ EnemyData/ TipData/ Config/
  Prefabs/         Player/ Enemies/ Hazards/ Pickups/ Level/ UI/ FX/
  Scenes/          Boot, Menu, LoadingScene, Stage_01 ... Stage_05
  Scripts/         Core/ Player/ Enemies/ Level/ UI/ Audio/ Save/
  Fonts/
Docs/              asset-register, ai-log, balance, api
```

## 7.3 Layers, tags and sorting

| Type | Names |
| --- | --- |
| Physics layers | Ground, Platform (one-way), Player, Enemy, Hazard, Pickup, Trigger, PlayerAttack, EnemyAttack |
| Tags | Player, Enemy, Checkpoint, LanternPost |
| Sorting layers (back to front) | BackgroundFar, BackgroundMid, BackgroundNear, DirtBackground, Ground, Decor, Pickups, Enemies, Player, VFX, Foreground, UI |

## 7.4 Scripts (names to keep so tools and prompts agree)

| Script | Responsibility |
| --- | --- |
| `GameManager` | Game state, scene loading through the loading scene, pause |
| `SaveManager`, `SettingsManager`, `AudioManager` | Save data, settings events, sound and music |
| `ScreenRouter` | Panels, back stack, Back button |
| `SceneLoader` / `LoadingScreen` | Loading scene logic (6.3) |
| `PlayerController` | Run, jump, coyote, buffer, wall slide, ledge grab, roll (state machine) |
| `PlayerCombat` | Combo, block, perfect block, hit windows |
| `PlayerHealth`, `PlayerStamina` | Hearts and orbs with events |
| `Hitbox`, `Hurtbox` | Damage dealing and taking via triggers |
| `EnemyBase` + `EnemyData` | Shared enemy behavior; types: Mushroom, Goblin, Skeleton (shield), FlyingEye, Warden |
| `Hazard` | Spikes, kill zone |
| `Pickup`, `Chest`, `Checkpoint`, `LanternPost` | Collectibles and stage objects |
| `StageManager` | Stage state, checkpoints, respawn, stars, score |
| `CameraFollow`, `ParallaxLayer` | Camera and backgrounds |
| `HUDController`, `TouchControls`, `ControlLayoutEditor` | HUD and touch buttons |

Conventions: values in ScriptableObjects, events not polling, subscribe in `OnEnable` and unsubscribe in `OnDisable`, no per-frame allocations, everything works with `Time.timeScale = 0` (UI) and with multi-touch. See `AGENTS.md`.

## 7.5 Player state machine

States: Idle, Run, Jump, Fall, WallSlide, LedgeGrab, Roll, Attack1, Attack2, Attack3, Block, Hurt, Dead.

| From | To | Condition |
| --- | --- | --- |
| Idle / Run | Jump | Jump pressed (or buffered) while grounded or in coyote time |
| Jump | Fall | Vertical velocity below 0 |
| Fall | WallSlide | Airborne, touching a wall, holding toward it |
| WallSlide | Jump | Jump pressed (wall jump) |
| Fall | LedgeGrab | Ledge sensors detect a grabbable edge |
| LedgeGrab | Idle | Jump or Up (climb) |
| Idle / Run / Fall | Attack1 | Attack pressed; Attack2 and Attack3 within the combo window |
| Idle / Run | Block | Block held; perfect window the first 0.15 s |
| Idle / Run / Block | Roll | Roll pressed with at least 1 orb |
| any | Hurt | Damage taken and not invulnerable |
| any | Dead | Hearts 0 |

Priorities: Dead over Hurt over Roll over Attack over Block over movement.

Animator parameters: `speedX` (float), `yVelocity` (float), `isGrounded`, `isWallSliding`, `isLedgeGrabbing`, `isBlocking` (bool); triggers `attack`, `roll`, `hurt`, `death`.

---

# 8. Development process

## 8.1 Phases (about 4 weeks; adjust dates to your real deadline)

Starting date proposal: **Sun Nov 22, 2026**. Each phase ends with something playable on a real phone.

| Phase | Dates | Goal | Done when |
| --- | --- | --- | --- |
| 0 Setup | Nov 22 to 24 | Repo, Unity project, import the six packs, pixel settings, verification checklist (10.1) | Both members open the same project; all packs in `ThirdParty` |
| 1 Hero | Nov 24 to 30 | Hero moves, jumps, wall slides, grabs ledges, rolls, attacks, blocks; hearts and orbs | A test scene on a phone plays the full move set |
| 2 Enemies and stage kit | Nov 29 to Dec 5 | 4 enemy prefabs with AI, spikes, pickups, checkpoints, Lantern Post, StageManager, Stage 1 | Stage 1 playable start to finish |
| 3 Stages and screens | Dec 6 to 12 | Stages 2 and 3, Stage 4 started; Boot, Menu, Stage Select, HUD, Pause, Defeated, Stage Complete, Loading scene | Flow from menu to stage and back works |
| 4 Settings and content | Dec 13 to 19 | Stages 4 and 5, Warden, Settings with dynamic options, audio, credits | All 5 stages clear; settings change the game live |
| 5 Polish and release | Dec 20 to 26 | Balancing, bug fixing, performance on 3 phones, build, closed test, store listing | No crash bugs; release candidate AAB |

## 8.2 Working agreements

- A feature is **done** only when it works on a real Android phone, is merged to main, and causes no new console errors.
- Daily 10 minute check-in; shared tracker (issues with owner, reviewer, due date). Task IDs from section 4.
- Pull before opening a scene; avoid two people editing the same scene; new content goes into prefabs and chunk prefabs.
- Every asset (pack, AI or other) is recorded in the asset register on the day it is added. Log every AI consultation in `/Docs/ai-log.md`.

## 8.3 Testing

| Area | Checks |
| --- | --- |
| Hero | Coyote, buffer, wall slide cap, ledge grab, roll i-frames, combo window, perfect block window |
| Enemies | Each enemy's windup, hit frames, take hit, death, respawn rule after defeat |
| Stage | Checkpoint refills, gems count, stars rules, Lantern Post clears |
| Defeat and restart | Respawn at checkpoint; Restart reloads clean; no mid-stage save |
| Screens | Back button matrix; focus loss; three aspect ratios (844 x 390, 960 x 360, 780 x 360) |
| Settings | Every setting changes live and survives a restart; Edit Controls positions persist |
| Performance | Stable frame rate on a low-end phone; no GC spikes in Update |
| Release | Signed AAB, Play Console forms, privacy policy, closed test |

## 8.4 If time runs short (cut order)

1. Skeleton Warden becomes a normal Skeleton with more HP.
2. Adaptive assist and Attack mode options.
3. Edit Controls drag mode (keep presets and sliders).
4. Key and chest gems (keep 3 gems in other places).
5. Shorten stages 1 and 2 (keep all **5 stages**; the release never has fewer).

---

# 9. Audio (not included in the packs)

Source free-licence audio (for example from freesound or itch.io packs); record each file's source and licence in the asset register and the credits.

| Event | Sound |
| --- | --- |
| Footstep (optional), jump, land | Soft pixel thud, short boing |
| Sword swing 1, 2, 3 | Three rising whooshes; hit impact |
| Block, perfect block | Metal clang; bright ping |
| Roll | Cloth whoosh |
| Hurt, death | Short grunt, descending tone |
| Enemy hit, death (per enemy) | Squish (mushroom), clink (skeleton), yelp (goblin), screech (eye) |
| Coin, gem, apple, potion, orb | Chime, sparkle, crunch, gulp, bubble |
| Checkpoint, Lantern lit | Warm bell; swelling chime |
| UI click, back, toggle, slider tick | Small clicks |
| Stage complete, game complete, defeated | Jingles |
| Music | `music_menu`, `music_forest` (stages 1 to 3), `music_cavern` (stage 4), `music_final` (stage 5) |

Rules: OGG, SFX mono, music stereo; separate Music and SFX sliders; at most 8 sounds at once; 50 ms repeat guard; duck music during jingles; low-pass the music when paused.

---

# 10. Risks, verification and open decisions

## 10.1 Verification after importing the packs (do this first)

| Check | Why |
| --- | --- |
| Tile size, Pixels Per Unit and tile palettes of Grasslands and Biome | Decide the one PPU used by the whole game |
| Hero and monster frame size and transparent padding; pivot at the feet | Colliders, scale and ground contact |
| Frame counts match the lists in section 2.3 and 2.5 | Animator clips |
| Do the Grasslands and Biome tiles share the same tile size and style? | Mixing biomes in stages 3 and 5 |
| Rule Tiles, backgrounds and parallax layers included? | Environment building |
| UI pack: 9-slice borders, available sizes; does it include sliders, toggles, tabs, a bar? | Settings and loading bar (3.3) |
| Icon sampler: exact names (sword, shield, etc.) | Mapping to HUD and pickups |
| Licence terms per pack; any attribution required | Credits |

## 10.2 Risks

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Packs use different pixel scales | Mismatched characters and tiles | Set per-pack PPU early; one test scene with hero, enemy and tiles |
| Large sprite frames hurt performance | Low frame rate | Sprite atlases, crop transparent padding, test on a low-end phone |
| Mobile combat feels hard to control | Frustration | Generous windows, auto-face, assist options, early phone tests |
| Heavy workload on Martin | Missed deadline | Cut order (8.4), Jaron owns enemies and stages 4 and 5, daily check-in |
| Audio licensing | Release blocker | Record licences in the register; use clearly licensed sources only |
| Merge conflicts in scenes | Lost work | One person per scene, prefab-first, pull before editing |

## 10.3 Open decisions (defaults until decided)

| Decision | Default |
| --- | --- |
| Final tile size and PPU | 16 (confirm at import) |
| Stage lengths and enemy counts | Section 5 values (TUNE) |
| PLAY button | Opens Stage Select |
| Game Complete screen | Shown the first time stage 5 is cleared |
| Difficulty modes | Story, Normal, Hard as in 6.4 |
| Team split | Section 4 proposal |
| Mid-stage save | None |
| Final name | BRAMBLELUME (check Google Play and trademark before release) |

---

# 11. AI agent working agreement (summary; full rules in AGENTS.md)

- Build everything in scenes and prefabs as **editable objects** (no run-time generation). Editor tools must be idempotent, undoable and never overwrite the user's edits.
- Use the six packs for all art. Create placeholders only where section 3.3 says a pack has no asset, and mark them in the asset register.
- Keep names, numbers and events from this file. Ask before changing a rule marked as decided.
- After scene work, give the **Editable notes** block (what you can change now, safe to re-run, do not change, validate).
- Test on a real Android phone; be honest when something is untested; log the consultation in `/Docs/ai-log.md`.

---

# Appendix A. Credits list (draft)

Hero Knight: Pixel Art; Monsters_Creatures_Fantasy 2; 2D Pixel Art Platformer | Biome: American Forest; Platformer Tileset: Pixelart Grasslands; Pixel UI Icons Free: 16x16 Icons Sampler; 2D Simple UI Pack (names and authors as shown on each Asset Store page). Fonts: chosen pixel font (open licence). Audio: per the asset register. Developers: Justine Lance S. Martin and Jaron R. Condes.

# Appendix B. Glossary

| Term | Meaning |
| --- | --- |
| Heart | One point of health (5 maximum) |
| Orb | One point of stamina (3 maximum) |
| Perfect block | A block pressed within 0.15 s before a hit; no cost, stuns the attacker |
| Checkpoint | A wooden sign that saves position and refills hearts and orbs |
| Lantern Post | The stage goal; lighting it clears the stage |
| Chunk | A one-screen piece of level saved as a prefab for reuse |
