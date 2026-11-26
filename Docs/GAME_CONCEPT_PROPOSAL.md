# Game Concept Proposal: BRAMBLELUME — Knight of the Last Lantern

**Submitted by:** Justine Lance S. Martin & Jaron R. Condes  
**Date:** November 26, 2026  
**Engine & Target Platform:** Unity 2D URP (Pixel Art) — Android Mobile (Landscape, Offline, Free-to-Play)

---

## 1. Game Title & Genre

| Field | Details |
| :--- | :--- |
| **Working Title** | **BRAMBLELUME: Knight of the Last Lantern** *(bramble = thorny forest, lume = light)* |
| **Classification** | **2D Platformer** (2D side-scrolling pixel-art action platformer with melee combat) |
| **Perspective & Visual Style** | Side-scrolling 2D pixel art with multi-layer parallax environments and URP 2D lighting/VFX |
| **Target Platform** | Android smartphones (landscape orientation, offline single-player, no ads or microtransactions) |
| **Target Audience** | Ages 10+ (classic fantasy action without gore; defeated creatures dissolve cleanly) |
| **Session Length** | 5–15 minutes per session; 2–5 minutes per stage across 5 handcrafted stages |

### High-Concept Premise
The Bramblewood was once protected by sanctuary lanterns whose flames kept the dark at bay. When a creeping shadow extinguished the lanterns, creatures overran the mossy trails, high canopies, and underground caverns. Armed only with a sword, a shield, and the last surviving ember, a lone knight journeys across five handcrafted biomes—from **Mossy Trailhead** to **Heartlantern Hollow**—to reclaim the **Sacred Torch**, defeat **King Slime**, and relight the **Heartlantern**.

### Design Pillars
1. **Readable, Fair Melee Combat:** Every enemy attack telegraphs clearly so players can react with a 3-hit sword combo, a timed **Perfect Block** parry, or an invulnerable **Dodge Roll**.
2. **Fluid Mobile Platforming:** Coyote time, jump buffering, variable jump height, wall sliding, wall jumping, and ledge grabs tuned specifically for multi-touch mobile controls.
3. **Rewarding Exploration & Replayability:** Every stage hides 3 optional Gems (plus Stage 2's Key & Chest side path), 30 Coins, and a 3-Star mastery system (15 stars total).
4. **Full Accessibility & Mobile Polish:** Five live-updating Settings tabs (Controls, HUD, Audio with a 50-track Music Picker, Gameplay Difficulty/Assist, and Data) plus a drag-and-drop **Edit Controls** layout editor.

---

## 2. Core Gameplay Mechanics

### 2.1 Mobile Controls (Landscape Multi-Touch)
All touch controls are sized for reliable thumb ergonomics (minimum `24` canvas px / `48` screen px at `844×390`), respect phone display cutouts/safe areas, support simultaneous **multi-touch** (moving, jumping, and attacking at once), and can be mirrored, scaled, or dragged to custom positions in **Settings → Edit Controls**.

| Control | Screen Position | Function |
| :--- | :--- | :--- |
| **LEFT / RIGHT** | Lower-left | Run (`6` tiles/s). Hold toward a wall while falling to **Wall Slide** (`2` tiles/s cap). |
| **JUMP** | Lower-right | Variable-height jump (`3.2` tiles high, `0.1s` coyote time, `0.1s` jump buffer). Press against a wall to **Wall Jump**, or climb from a **Ledge Grab**. |
| **ATTACK** | Lower-right | Tap in rhythm (`0.35s` combo window) for a **3-Hit Sword Combo**: Attack 1 (`1` dmg), Attack 2 (`1` dmg), and Attack 3 Finisher (`2` dmg + knockback + **breaks enemy shields**). |
| **BLOCK** | Lower-right | Hold to block hits (costs `1` Stamina Orb). Tap within `0.15s` before impact for a **Perfect Block** (refunds stamina and stuns the attacker for `0.8s`). |
| **ROLL** | Lower-right | Costs `1` Stamina Orb. Rolls in the held direction (`~4.6` tiles, `0.48s` invulnerability frames), phasing cleanly through enemies and dodge-canceling attack/block recovery to escape corners. |
| **LIGHT / REST** *(Contextual)* | Lower-right | Appears automatically near an unlit **Lantern Post** (`LIGHT` / `NEED`) or Stage 5's pre-boss **Checkpoint** (`REST`). |
| **PAUSE** | Upper-right | Freezes gameplay (`Time.timeScale = 0`), hides the gameplay HUD, muffles BGM, and opens Resume / Restart / Settings / Main Menu. Also triggered by the Android **Back** button or app focus loss. |

*(Keyboard controls—`A/D`/Arrows, `Space`, `J`, `K`, `L`, `E/F`, `Esc`—are included strictly for Unity Editor development and testing.)*

---

### 2.2 Player Objectives
- **Primary Stage Objective:** Traverse traps and elevated terrain, defeat creatures until a **Sacred Torch** drops into HUD Inventory Slot 1 (using an escalating drop curve that guarantees the Torch by the final enemy), climb to the elevated **Sky Shrine Lantern Post**, and tap **`LIGHT`** to ignite it and clear the stage.
- **Secondary Mastery Objectives:** Collect **3 hidden Gems** per stage (including Stage 2's locked Chest & Key detour and Stage 5's Boss Victory Trophy), gather **30 Coins** for display score, and finish without being defeated to earn all **3 Stars**.
- **Final Climax Objective (Stage 5):** Rest at the interactable **Pre-Boss Checkpoint**, enter the sealed Sovereign Arena, defeat **King Slime** (tracked by a live top-center Boss Health Bar), claim the Torch & Trophy Gem, and ignite the **Heartlantern** atop the summit.

---

### 2.3 Core Gameplay Loop

```mermaid
flowchart LR
  A[Select Stage & Confirm] --> B[Stage Intro Banner]
  B --> C[Platforming & Exploration<br/>Coins, 3 Gems, Key/Chest]
  C --> D[Melee Combat<br/>3-Hit Combo, Block, Roll]
  D --> E[Sacred Torch Drops<br/>Stored in HUD Pouch]
  E --> F{Stage 5 Climax?}
  F -- No --> G[Climb Sky Shrine &<br/>Tap LIGHT on Lantern Post]
  F -- Yes --> H[Interactable Checkpoint REST<br/>& Sealed King Slime Boss Fight]
  H --> G
  G --> I[Stage Complete Modal<br/>1-3 Stars & Score Saved]
  I --> J[Unlock Next Stage /<br/>Stage 5 Finale Ending]
```

1. **Enter Stage:** Choose an unlocked stage on **Stage Select**, confirm entry, and view the dynamic **Loading Scene** (with contextual gameplay tips and animated running knight).
2. **Explore & Fight:** Navigate pits, spikes, vertical shafts, and enemy encounters using the hero's 5 Hearts and 3 regenerating Stamina Orbs (`1` orb every `2.0s` after a `0.6s` delay).
3. **Claim the Sacred Torch & Collectibles:** Defeated enemies drop coins, healing apples, and the **Sacred Torch** (snapped safely onto solid ground). Stage 2 also features a **Key** (HUD Slot 2) that unlocks a gem chest.
4. **Conquer Stage 5's Boss Room:** Outside King Slime's chamber, interact with the reusable wooden **Checkpoint (`REST`)** to save your respawn point and refill hearts/stamina before taking on the boss.
5. **Ignite & Progress:** Tap **`LIGHT`** at the Lantern Post to trigger the golden flame & spark celebration, tally **1–3 Stars**, save progress locally as versioned JSON, and unlock the next stage.

---

### 2.4 Hero, Enemies & 5-Stage Progression

#### Implemented Enemy Roster (*Monsters Creatures Fantasy 2*)
| Enemy | HP | Damage | Behavior & Counterplay |
| :--- | :---: | :---: | :--- |
| **Slime** | 2 | 1 heart | Ground patrol & short melee windup. Counter: Block or quick combo. |
| **Rat** | 3 | 1 heart | Agile chaser (`3.5` tiles/s) with fast strikes. Counter: Roll through and strike from behind. |
| **Mimic** | 4 | 1 heart | Raises a frontal wooden shield blocking light hits. Counter: **Attack 3** combo finisher shatters the guard, or flank from behind. |
| **Bat** | 2 | 1 heart | Floats on a sine wave and swoops from `6` tiles away, ignoring ground hazards. Counter: Time jump-slashes or block the dive. |
| **King Slime** *(Stage 5 Final Boss)* | 10 | 1 heart contact / 2 hearts lunge | Towering `5.4×` Royal Sapphire sovereign with golden aura inside a sealed arena (`ArenaBarrier`), live Boss Health Bar, `0.75s` telegraphed lunge, and room-containment reset on defeat. Counter: Perfect Block or corner-escape Roll. |

#### Five Handcrafted Stages (First Release)
| Stage | Name | Biome & Length | Key Enemies & Hazards | Featured Mechanics |
| :---: | :--- | :--- | :--- | :--- |
| **1** | **Mossy Trailhead** | Grasslands (`150` tiles, par `120s`) | Slimes; gentle gaps | Run, Jump, 3-Hit Combo, Torch Quest, Sky Shrine Lantern Post |
| **2** | **Goblin Meadow** | Grasslands + Cavern entry (`180` tiles, par `180s`) | Slimes & Rats; Spikes | Dodge Roll, Stamina Orbs, Key & Locked Chest Gem side path |
| **3** | **Hollow Canopy** | American Forest (`200` tiles, par `180s`) | Rats & Bats; Spikes, Pits | Vertical climbs, Wall Slide, Wall Jump, Ledge Grab, Aerial Swoopers |
| **4** | **Rootbone Cavern** | Dark Cavern (`192` tiles, par `210s`) | Shielded Mimics & Slimes; Spikes | Shield Hall locked mini-arena, Block, Perfect Block, Attack 3 Guard Break |
| **5** | **Heartlantern Hollow** | Twilight Forest & Cavern (`210` tiles, par `270s`) | Mixed 3-pocket gauntlet + **King Slime Boss**; Spikes, Pits | Reusable Interactable Pre-Boss Checkpoint (`REST`), Sealed Boss Arena, Final Summit |

---

### 2.5 Winning & Losing Conditions

| Condition | Exact Game Rule |
| :--- | :--- |
| **Stage Victory** | Obtain the **Sacred Torch**, reach the stage's elevated **Lantern Post**, and tap **`LIGHT`**. Displays the **Stage Complete** summary (stars earned, coins, gems, score, clear time) and unlocks Stage `N + 1`. |
| **Game Victory** | Defeat **King Slime** in Stage 5 and relight the **Heartlantern** atop the Summit to trigger the **Game Complete** finale screen (with direct navigation back to Stage Select or Main Menu). |
| **Star Rating (15 Total)** | **★1:** Clear the stage · **★2:** Collect all 3 Gems · **★3:** Clear the stage with 0 defeats (best stars saved permanently per stage). |
| **Defeat Condition** | Reaching `0` Hearts (from enemy attacks, spikes, or falling into a pit KillZone) triggers the hero's 10-frame Death animation, freezes gameplay (`Time.timeScale = 0`), hides the gameplay HUD, and displays the **Defeated** modal (`RESPAWN`, `RESTART STAGE`, `MAIN MENU`). |
| **Respawn & Torch Rules** | **Stages 1–4** are continuous runs (0 checkpoints): tapping `RESPAWN` returns the hero to `PlayerStart` with full hearts & orbs. **Stage 5** features 1 interactable **Pre-Boss Checkpoint** (`Checkpoint_PreBoss`): once activated, `RESPAWN` places the hero safely outside King Slime's chamber (which resets cleanly to full HP). If defeated while holding the **Torch**, it drops back to its original pickup spot so the run stays fair. |
| **No Permanent Game Over** | There is no lives system and no permanent game over; unlocked stages and best stars are never lost. An optional **Adaptive Assist** (toggleable in Settings) helps players who struggle on repeated attempts. |

---

## 3. Visuals & Illustrations

### 3.1 Art Direction & Presentation
- **Crisp Pixel Art Pipeline:** Built in Unity 2D URP with `FilterMode.Point`, uncompressed crisp sprites, `422×195` native pixel reference resolution (scaling cleanly across `844×390`, `960×360`, and `780×360` Android aspect ratios), and `Global Light 2D` + additive unlit flame VFX (`Fire 001` adapted to URP 2D).
- **Clean Menu & Modal Discipline:** `Menu.unity` stays completely uncluttered (typographic gold-on-wood headers over twilight parallax forests—never showing gameplay HUD clutter), and all in-game modals (`Pause`, `Defeated`, `Stage Complete`) hide the gameplay HUD while open.
- **Visual Contrast:** Lush forest greens and earthy wood UI frames contrast against bright red Hearts, blue Stamina Orbs, sparkling cyan Gems, golden Coins, blazing Torches, and Stage 5's Royal Sapphire King Slime.

### 3.2 Conceptual Mockups & In-Game Visual References
*(Note: The three widescreen mockups below are AI-assisted conceptual illustrations created to visualize our live implemented scenes, UI layouts, and HUD design. All final in-game sprites, tilesets, UI frames, VFX, and audio come from licensed Unity Asset Store packs listed in Section 3.3.)*

#### Figure 1 — Core Gameplay & Mobile HUD (Stage 1: Mossy Trailhead)
Shows the Hero Knight mid-combo against a Slime, coin trail to an elevated Gem ledge, dropped Sacred Torch, elevated Lantern Post shrine, top status HUD (Hearts, Stamina Orbs, Item Pouch, Coins, Gems, Pause), and lower multi-touch controls (`LEFT/RIGHT`, `JUMP`, `ATTACK`, `BLOCK`, `ROLL`).

![Stage 1 Gameplay and Mobile HUD Mockup](mockups/mockup_01_gameplay_hud.jpg)

#### Figure 2 — Stage 5 Final Boss Arena & Pre-Boss Checkpoint (Heartlantern Hollow)
Shows the twilight cavern arena, the glowing interactable wooden **Checkpoint** outside the left crimson energy barrier, the Hero Knight dodging past **King Slime**, and the top-center crimson-and-amber **Boss Health Bar** (`KING SLIME 8/10`).

![Stage 5 King Slime Boss Arena Mockup](mockups/mockup_02_boss_arena.jpg)

#### Figure 3 — Main Menu & 5-Stage Select UI
Shows the uncluttered typographic Main Menu (`PLAY`, `HOW TO PLAY`, `SETTINGS`, `CREDITS`) alongside the 5-card **Stage Select** screen with per-stage preview thumbnails, earned gold stars, lock indicators, and mandatory confirmation dialog before stage entry.

![Main Menu and Stage Select UI Mockup](mockups/mockup_03_menus_stages.jpg)

#### Existing In-Project Game Assets
- **Android App Icon & Logo:** `Assets/Game/Art/Logo/AppIcon_512.png`
- **Stage Select Preview Cards:** `Assets/Game/Art/StagePreviews/StagePreview_01.png` through `StagePreview_05.png`

### 3.3 Licensed Asset Packs & Audio Integration
| Category | Imported Packs / Sources Used in the Developed Build |
| :--- | :--- |
| **Characters & Enemies** | *Hero Knight - Pixel Art* (NoChaos — 16 hero clips); *Monsters Creatures Fantasy 2* (Luizmelo — Slime, Rat, Mimic, Bat, King Slime) |
| **Environments & Props** | *Platformer Tileset - Pixelart Grasslands* (BigManJD); *2D Pixel Art Platformer \| Biome: American Forest* (Pixel_Salad); *Pixel Art Platformer - Village Props* (Cainos — Lantern Post, Chests, Torch) |
| **UI, Fonts & VFX** | *2D Simple UI Pack* (OArielG); *Pixel UI Icons Free 16×16* (HeyHeyThere); *UI Button Pack 2*; *Fire 001* (N2Studio — URP 2D flame/sparks); *Pixelify Sans* (Google Fonts, SIL OFL) |
| **Music & Sound Effects** | *Action RPG Music Free v1.6* (Escalona Music — 50 selectable BGM tracks + stingers); *Footstep (Snow and Grass)*; *Sword Sound Pack*; *Health & Damage System SFX*; *Collectables Sound Pack* |

---

## 4. Team Structure & Task Allocation

**Group Size:** **2 Members** *(within the standard 3-member limit; no special permission for >3 members is required).*

Both members share playtesting, bug tracking, Git hygiene (private repo with Force Text & Visible Meta Files), asset licensing documentation (`Docs/asset-register.md`), and final presentation preparation, while owning distinct technical and content pipelines so work runs cleanly in parallel without merge conflicts.

| Member | Primary Role | Detailed Responsibilities & Owned Deliverables |
| :--- | :--- | :--- |
| **Justine Lance S. Martin** | **Lead Gameplay Programmer, UI/Systems & Stages 1–3** | • **Project Architecture & Import Pipeline:** Unity 2D URP project setup, PPU/Point-filter sprite import rules, physics layers, tags, sorting layers, and modular editable terrain tooling.<br>• **Hero Movement & Combat Systems:** `PlayerController` (run, jump, coyote time, jump buffer, wall slide/jump, ledge grab, directional corner-escape roll), `PlayerCombat` (3-hit combo, block, 0.15s perfect block parry), `PlayerHealth`, `PlayerStamina`, `Hitbox`/`Hurtbox`, and Hero Animator controller.<br>• **Core Level Systems & Progression:** `StageManager`, `StageData`, `Hazard` (spikes & kill zones), `Pickup` (coins, gems, apples, orbs, keys, Sacred Torch escalating drop curve), `StageChest`, interactable `Checkpoint`, and `LanternPost` with Fire 001 URP 2D ignition VFX.<br>• **Persistence & Full Screen Flow:** Versioned JSON `SaveManager` & `SettingsManager`, `ScreenRouter`, `Boot`, dynamic `LoadingScene`, `Menu`, `Stage Select` (with confirmation modal), `HowToPlay` interactive dojo, `HUDController`, `TouchControls`, live 5-tab `SettingsController` + `EditControlsMode`, `Pause`, `Defeated`, `Stage Complete`, and `Game Complete`.<br>• **Level Design & Android Builds:** Building and tuning **Stages 1, 2, and 3** (`Mossy Trailhead`, `Goblin Meadow`, `Hollow Canopy`), Android IL2CPP ARM64 signed AAB builds, and hardware phone testing. |
| **Jaron R. Condes** | **Enemy AI Programmer, Stages 4–5, Audio & Release** | • **Enemy Prefabs, Animators & AI:** `EnemyBase`, `EnemyHealth`, `EnemyShield`, `EnemyHitReaction`, `EnemyContactDamage`, `EnemyData` ScriptableObjects, and distinct AI scripts/Animators for **Slime**, **Rat**, **Mimic** (shielded guard & break), and **Bat** (sine-wave flight & swoop).<br>• **Final Boss & Sealed Arenas:** `ArenaBarrier` multi-enemy & boss chamber lockdown/containment logic, `BossHealthBar` integration, and **King Slime** balancing & boss room tuning in Stage 5.<br>• **Level Design (Late Game):** Building, decorating, and pacing **Stages 4 and 5** (`Rootbone Cavern` with Shield Hall mini-arena and `Heartlantern Hollow` gauntlet, Pre-Boss Checkpoint, Sovereign Boss Arena, and Heartlantern Summit).<br>• **Audio Integration & Mixing:** Sourcing and licensing BGM/SFX packs, configuring `BramblelumeAudioCatalog` & `AudioManager` (Vorbis mobile compression, 8-voice limit, 50ms repeat guard, pause low-pass muffle, stinger ducking, and surface-aware footsteps).<br>• **Release & Documentation Assets:** In-game **Credits** screen, Android app icon & store listing text, privacy policy draft, playtest balancing logs, and asset attribution compliance. |

### Milestone Schedule Breakdown
| Phase | Focus Area | Primary Owner(s) |
| :--- | :--- | :--- |
| **Phase 0 — Setup** | Unity URP 2D project, Git repo, asset pack import & pixel verification | Martin (Lead), Jaron (Verification) |
| **Phase 1 — Hero Core** | Hero movement state machine, 3-hit combo, block/parry, roll, hearts & stamina | Martin |
| **Phase 2 — Enemies & Stage Kit** | 4 enemy prefabs/AI, spikes, pickups, Torch quest, Lantern Post, Stage 1 playable | Jaron (Enemies), Martin (Stage Kit & Stage 1) |
| **Phase 3 — Stages & UI Flow** | Stages 2–3, full 15-screen UI flow, dynamic Loading Scene, How to Play dojo | Martin |
| **Phase 4 — Late Stages, Boss & Audio** | Stages 4–5, King Slime boss room, Pre-Boss Checkpoint, 5-tab Settings, full Audio/VFX packs | Jaron (Stages 4–5, Boss, Audio), Martin (Settings & UI) |
| **Phase 5 — Polish & Android Release** | Multi-phone playtesting, combat/pacing balancing, signed ARM64 AAB, final docs & presentation | Both |
