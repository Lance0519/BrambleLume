# Asset Register: BRAMBLELUME

Record of all third-party art, fonts, audio, and placeholders used in the project.

## 1. Imported Unity Asset Store Packs

| # | Pack Name | Author / Publisher | Target Usage | License / Source | Status & Verification Notes |
|---|---|---|---|---|---|
| 1 | **Hero Knight - Pixel Art** | NoChaos (Asset Store) | Hero player character (run, jump, attack 1-3, block, roll, wall slide, ledge grab, hurt, death, FX) | Asset Store Standard License | Verified: All 16 animation clips present. Point filter, PPU 32, bottom-center pivot. |
| 2 | **Monsters Creatures Fantasy 2** | Luizmelo (Asset Store) | Enemies | Asset Store Standard License | **ADAPTED FOR CHOICE 2:** Uses Bat, Mimic, Rat, Slime. Slime (patrol, replaces Mushroom), Rat (chaser, replaces Goblin), Mimic (shield/guard, replaces Skeleton), Bat (flying swooper, replaces Flying Eye). Giant Mimic replaces Skeleton Warden. |
| 3 | **2D Pixel Art Platformer \| Biome: American Forest** | Pixel_Salad (Asset Store) | Stages 3 & 5 biome tiles, parallax backgrounds, decor | Asset Store Standard License | Verified: 16x16 tiles, PPU 16 (1 tile = 1 unit), Point filter, parallax layers included. |
| 4 | **Platformer Tileset - Pixelart Grasslands** | BigManJD (Asset Store) | Stages 1, 2 & 4 terrain, spikes, checkpoints (sign), Lantern Post (stump) | Asset Store Standard License | Verified: 8x8 tiles, PPU 8 (1 tile = 1 unit), Point filter, prefab props (sign, stump, trees, rocks). |
| 5 | **Pixel UI Icons Free: 16x16 Icons Sampler** | HeyHeyThere (Asset Store) | Pickups, HUD counters, buttons, stage select, toggles | Asset Store Standard License | Verified: 20 icons present (coin, gem, apple, potion, heart, mana, star, sword, shield, key, chest, etc.). |
| 6 | **2D Simple UI Pack** | OArielG (Asset Store) | Panels, dialogs, buttons, health/stamina UI | Asset Store Standard License | Verified: Sliced panels, horizontal/vertical large buttons, small buttons present. |
| 7 | **UI button pack 2** | (Imported in Assets) | Additional button color variants | Asset Store Standard License | Auxiliary UI buttons. |
| 8 | **Pixel Art Platformer - Village Props** | Cainos (Asset Store) | Lantern Post (`PF Village Props - Road Lamp` with unlit/lit flame & glow states), animated chests (wooden, iron, silver, golden), training dummy, stone of recall, bridges, jump platforms, spike balls, village props & ground tiles | Asset Store Standard License | Verified: Point filter, PPU 32 (exact match for Hero Knight PPU 32), pre-assembled prefabs with unlit/lit states, full chest animation controllers, 160-tile palette `TP Ground.prefab`. |
| 9 | **Fire 001 (VFX)** (`Assets/N2Studio`) | N2Studio (Asset Store) + Nova Shader (CyberAgent MIT) | Blazing flame & rising sparks VFX on `Torch.prefab`, `LanternPost_Goal.prefab`, and reusable `Fire001_Campfire_2D.prefab` | Asset Store Standard License + MIT (Nova Shader) | **URP 2D Adapted**: Source `Assets/N2Studio` kept untouched; dedicated URP 2D particle materials (`Assets/Game/Art/VFX/Fire001/Mat_Fire001_*_2D.mat`, `Universal Render Pipeline/Particles/Unlit`) bind `FireSeq1.png`, `PointGlow.png`, and `Smoke1.png` with 2D sorting layers (`Decor`/`Pickups`) and Hierarchy scaling. |

---

## 2. Fonts

| Font Name | Author / Source | License | Usage | Status |
|---|---|---|---|---|
| *To be selected* (e.g. Pixelify Sans / Press Start 2P) | Google Fonts | SIL Open Font License (OFL) | In-game UI, HUD, dialogs, stage banners | Pending import into `Assets/Game/Fonts/` |

---

## 3. Audio & Music (Section 9)

| ID | Name / File | Source / Author | License | Type | Status |
|---|---|---|---|---|---|
| 1 | **Action RPG Music Free v1.6** (`Assets/Action RPG Music 1.6`, Product ID `85434`) | Escalona Music ([escalonamusic.com](http://escalonamusic.com)) | Free for commercial and non-commercial use (PDF grant included in pack) | BGM & Stingers (28 main + 22 classic looping BGM tracks; `MS*NL` fanfares/stingers) | **Integrated**: Configured via `BramblelumeAudioSetup` (`Vorbis`, `Streaming` BGM / `CompressedInMemory` stingers), selectable in Settings music picker, wired to stages/victory/defeat/lantern/chest/torch/boss events |
| 2 | **Footstep (Snow and Grass) v1.0** (`Assets/Footstep(Snow and Grass)`, Product ID `90678`) | Asset Store | Asset Store Standard License | SFX (60 single grass/snow steps + 30 loops) | **Integrated**: Configured mono `DecompressOnLoad` `Vorbis`; grass steps (`Stepssingle sound/grass`) wired to Stages 1-3 & grass movement, crisp snow steps (`Stepssingle sound/snow`) adapted for Stages 4-5 rocky caverns & landing thuds |
| 3 | **Sword Sound Pack v1.0** (`Assets/SwordSoundPack`, Product ID `177824`) | Asset Store | Asset Store Standard License | SFX (`SWORD_01.wav`–`SWORD_28.wav`) | **Integrated**: Configured mono `DecompressOnLoad` `Vorbis`; sliced across Hero combo swings 1-3, shield block/parry clangs, guard breaks, enemy attack swings, and Mimic shield deflects |
| 4 | **Health & Damage System Sound Effects Pack v1.0** (`Assets/HealthAndDamageSystemSFX`, Product ID `332120`) | Asset Store | Asset Store Standard License | SFX (Damage light/medium/kick, Death cues, Healing risers/synthetic, HealthLowering, Heartbeat) | **Integrated**: Configured mono `DecompressOnLoad` (Death `CompressedInMemory`) `Vorbis`; wired to player/enemy damage, heavy slams, defeat cues, Apple healing, Stamina Orbs, low-HP heartbeat, and stamina depleted alerts |
| 5 | **Collectables Sound Effects Pack** (`Assets/Collectables Sound Pack`) | Asset Store | Asset Store Standard License | SFX (10 `Collectable_00..09.wav` + `Sound_1..3` Notes/Intervals/Runs) | **Integrated**: Configured mono `DecompressOnLoad` `Vorbis`; replaces procedural Coin & UI sounds (`coinPickups` with streak pitch climb, `gemCollectSparkles`, `keyCollectChimes`, crisp `uiClickClips` & `uiToggleClips`) |
| 6 | **Still Missing SFX** | Pending free / CC0 sourcing | — | Remaining SFX Gaps | **Needs Sourcing**: (1) Hero Jump / Wall-Slide / Roll whoosh, (2) Creature-specific SFX (Slime squish, Rat squeak, Bat flap/screech, King Slime roar), (3) Spike/trap poke & subtle forest/cavern/fire crackle ambience |

---

## 4. Placeholders & Asset Exceptions

- **Monsters Pack Decision (Choice 2 Confirmed by Martin):** Because *Monsters Creatures Fantasy Part 1* is unavailable/paid, the game officially adopts the creatures from *Monsters Creatures Fantasy 2*:
  - **Slime:** Basic ground patrol, 2 HP (concept behavior of Mushroom).
  - **Rat:** Fast agile chaser (3.5 tiles/s), 3 HP (concept behavior of Goblin).
  - **Mimic:** Grounded enemy with closed-chest shield posture, 4 HP (concept behavior of Skeleton with shield; broken by Attack 3).
  - **Bat:** Sine-wave floating and swoop attacker, 2 HP (concept behavior of Flying Eye).
  - **Giant Mimic / Corrupted Warden:** Stage 5 elite boss, 12 HP (concept behavior of Skeleton Warden).
