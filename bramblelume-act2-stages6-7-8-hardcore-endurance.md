# BRAMBLELUME: Act II Pure Hardcore Endurance Layouts (Stages 6–8)

Extended **10-zone, zero-checkpoint** hardcore endurance platform blueprints for **Stage 6: Bramble Bog (660 tiles)**, **Stage 7: Galewatch Spire (690 tiles)**, and **Stage 8: Gilded Catacombs (720 tiles)**. Each stage doubles the original length with **68 platforms**, **38 structural obstacles**, **three 4-tile wall-jump chimneys**, **two 3-tier split-route complexes**, and a **54-tile 3-tier Sealed Climax Courtyard** (\~9–13 minute single-run clear time with 3 fixed Hearts and **0 mid-stage checkpoints**).

All JSON beat sheets include **only platforms and stage-essential structures** (`zones`, `platforms`, `obstacles`, `gems`, `spawnPoint`, `lanternPost`) so you can graybox and playtest the full endurance length directly in Unity.

## Act II Hardcore Endurance Overview

| Stage | Biome | Length | Vertical Span | Zones | Platforms | Obstacles | 4-Tile Chimneys | Checkpoints | Est. Clear Time |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **Stage 6** | Bramble Bog | `660 tiles` | `Y = 1..20` | 10 | 68 | 38 | 3 | **0 (Pure Hardcore)** | \~9–11 min |
| **Stage 7** | Galewatch Spire | `690 tiles` | `Y = 1..21` | 10 | 68 | 38 | 3 | **0 (Pure Hardcore)** | \~10–12 min |
| **Stage 8** | Gilded Catacombs | `720 tiles` | `Y = 1..21` | 10 | 68 | 38 | 3 | **0 (Pure Hardcore)** | \~11–13 min |

**Verified Mobile Physics Guarantees:**

* Every standard horizontal jump gap is **≤ 4.0 tiles**; wider chasms use crumbling chains or bounce/updraft pads.
* Every wall-jump chimney (`Z4` shafts 1 & 2, `Z7` shaft 3) has an **exact 4-tile open interior**.
* **0 mid-stage checkpoints** across all 10 zones; two calm Breather/Sanctuary terraces (`Z3` and `Z8`) give thumbs a safe reset before the final 54-tile Sealed Climax Courtyard (`Z9`).

---

# Stage 6: Bramble Bog (660 Tiles — Pure Hardcore)

## 10-Zone Endurance Flow

| Zone | Name | X Range | Length | Key Structural Feature |
| :--- | :--- | :--- | :--- | :--- |
| **Z1** | Sunken Causeway | `0–74` | 74t | 24t entry deck + overhead shortcut + safe practice crumble pit + double bounce warm-up |
| **Z2** | Drowned Mire Canyon | `74–156` | 82t | Twin-span spike canyon + 18t mid-island with upper tier + high **Gem #1** detour |
| **Z3** | Willow Canopy & Crypt Split | `156–244` | 88t | First 3-tier split (High / Mid / Low 28t+20t+18t) reconverging on 18t Breather Terrace #1 |
| **Z4** | Twin Ruin Well-Shafts | `244–316` | 72t | Staggered **4-tile wall-jump chimneys #1 & #2** linked by an 18t upper bridge |
| **Z5** | Flooded Root Span | `316–396` | 80t | Mid-stage endurance canyon with multi-step descent, mid-island, and pillar bounce |
| **Z6** | Deep Marsh Split & Upper Bough | `396–482` | 86t | Second 3-tier split with overhead **Gem #2** bounce perch reconverging on Breather Terrace #2 |
| **Z7** | Overgrown Spire Chimney | `482–540` | 58t | Third **4-tile wall-jump chimney #3** rising to `Y = 15–18` upper catwalk |
| **Z8** | Mire Basin & Pre-Climax Sanctuary | `540–572` | 32t | Cascade descent into deep `Y = 2` trench, twin-bounce climb to 16t Pre-Climax Sanctuary (0 checkpoints) |
| **Z9** | Sealed Bramble Courtyard | `572–626` | 54t | 54-tile **3-tier Sealed Climax Courtyard** (`Y = 7 / 10 / 14`) + twin escape pads + **Gem #3** unlock |
| **Z10** | Bog-Watch Awakening Summit | `626–660` | 34t | 3-step ruin summit climb + celebratory bounce vault to **Lantern Post** (`Y = 16`) |

## Unity-Ready JSON Beat Sheet (Stage 6)

```json
{
  "stageId": "stage_06_bramble_bog_hardcore",
  "stageName": "Bramble Bog",
  "act": 2,
  "difficultyMode": "HARDCORE_ENDURANCE_NO_CHECKPOINT",
  "encounterType": "MOBS_ONLY",
  "checkpointsEnabled": false,
  "guaranteedTorchOnFinalMob": true,
  "bounds": {
    "minX": 0,
    "maxX": 660,
    "minY": 0,
    "maxY": 20
  },
  "spawnPoint": {
    "x": 3,
    "y": 5
  },
  "lanternPost": {
    "x": 653,
    "y": 17,
    "triggerDawnBloom": true
  },
  "zones": [
    {
      "id": "Z1",
      "name": "Sunken Causeway",
      "startX": 0,
      "endX": 74
    },
    {
      "id": "Z2",
      "name": "Drowned Mire Canyon",
      "startX": 74,
      "endX": 156
    },
    {
      "id": "Z3",
      "name": "Willow Canopy & Crypt Split",
      "startX": 156,
      "endX": 244
    },
    {
      "id": "Z4",
      "name": "Twin Ruin Well-Shafts",
      "startX": 244,
      "endX": 316
    },
    {
      "id": "Z5",
      "name": "Flooded Root Span",
      "startX": 316,
      "endX": 396
    },
    {
      "id": "Z6",
      "name": "Deep Marsh Split & Upper Bough",
      "startX": 396,
      "endX": 482
    },
    {
      "id": "Z7",
      "name": "Overgrown Spire Chimney",
      "startX": 482,
      "endX": 540
    },
    {
      "id": "Z8",
      "name": "Mire Basin & Pre-Climax Sanctuary",
      "startX": 540,
      "endX": 572
    },
    {
      "id": "Z9",
      "name": "Sealed Bramble Courtyard",
      "startX": 572,
      "endX": 626,
      "isSealedArena": true,
      "triggerX": 576,
      "westGateX": 573,
      "eastGateX": 625
    },
    {
      "id": "Z10",
      "name": "Bog-Watch Awakening Summit",
      "startX": 626,
      "endX": 660
    }
  ],
  "platforms": [
    {
      "id": "P1_1",
      "zone": "Z1",
      "x": 0,
      "y": 4,
      "width": 24,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P1_1_hi",
      "zone": "Z1",
      "x": 10,
      "y": 7,
      "width": 11,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P1_2_safe",
      "zone": "Z1",
      "x": 24,
      "y": 1,
      "width": 14,
      "height": 1,
      "type": "safeBog"
    },
    {
      "id": "P1_2_step",
      "zone": "Z1",
      "x": 36,
      "y": 3,
      "width": 2,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P1_3",
      "zone": "Z1",
      "x": 38,
      "y": 5,
      "width": 18,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P1_3_hi",
      "zone": "Z1",
      "x": 44,
      "y": 9,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P1_4",
      "zone": "Z1",
      "x": 58,
      "y": 6,
      "width": 16,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P2_pil1",
      "zone": "Z2",
      "x": 85,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P2_gem",
      "zone": "Z2",
      "x": 78,
      "y": 12,
      "width": 11,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_mid",
      "zone": "Z2",
      "x": 92,
      "y": 6,
      "width": 18,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P2_mid_hi",
      "zone": "Z2",
      "x": 97,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_pil2",
      "zone": "Z2",
      "x": 121,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P2_arch",
      "zone": "Z2",
      "x": 127,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_far",
      "zone": "Z2",
      "x": 138,
      "y": 7,
      "width": 18,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P3_H1",
      "zone": "Z3",
      "x": 158,
      "y": 13,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_H2",
      "zone": "Z3",
      "x": 184,
      "y": 14,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_H3",
      "zone": "Z3",
      "x": 204,
      "y": 12,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_M1",
      "zone": "Z3",
      "x": 166,
      "y": 8,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_M2",
      "zone": "Z3",
      "x": 192,
      "y": 8,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_L1",
      "zone": "Z3",
      "x": 156,
      "y": 2,
      "width": 28,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P3_L2",
      "zone": "Z3",
      "x": 184,
      "y": 3,
      "width": 20,
      "height": 3,
      "type": "solid"
    },
    {
      "id": "P3_L3",
      "zone": "Z3",
      "x": 204,
      "y": 4,
      "width": 18,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P3_B1",
      "zone": "Z3",
      "x": 226,
      "y": 6,
      "width": 18,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P4_base1",
      "zone": "Z4",
      "x": 244,
      "y": 4,
      "width": 12,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P4_w1L",
      "zone": "Z4",
      "x": 251,
      "y": 6,
      "width": 1,
      "height": 9,
      "type": "wallJump"
    },
    {
      "id": "P4_w1R",
      "zone": "Z4",
      "x": 256,
      "y": 4,
      "width": 1,
      "height": 11,
      "type": "wallJump"
    },
    {
      "id": "P4_alc1",
      "zone": "Z4",
      "x": 241,
      "y": 15,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P4_bridge",
      "zone": "Z4",
      "x": 257,
      "y": 13,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P4_base2",
      "zone": "Z4",
      "x": 275,
      "y": 8,
      "width": 10,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P4_w2L",
      "zone": "Z4",
      "x": 279,
      "y": 10,
      "width": 1,
      "height": 7,
      "type": "wallJump"
    },
    {
      "id": "P4_w2R",
      "zone": "Z4",
      "x": 284,
      "y": 8,
      "width": 1,
      "height": 9,
      "type": "wallJump"
    },
    {
      "id": "P4_top",
      "zone": "Z4",
      "x": 285,
      "y": 16,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P4_pil",
      "zone": "Z4",
      "x": 309,
      "y": 13,
      "width": 4,
      "height": 13,
      "type": "solid"
    },
    {
      "id": "P5_entry",
      "zone": "Z5",
      "x": 316,
      "y": 13,
      "width": 16,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P5_drop1",
      "zone": "Z5",
      "x": 336,
      "y": 9,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P5_island1",
      "zone": "Z5",
      "x": 352,
      "y": 6,
      "width": 16,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P5_island1_hi",
      "zone": "Z5",
      "x": 356,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P5_pil",
      "zone": "Z5",
      "x": 374,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P5_exit",
      "zone": "Z5",
      "x": 380,
      "y": 8,
      "width": 16,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P6_H1",
      "zone": "Z6",
      "x": 398,
      "y": 14,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_H2",
      "zone": "Z6",
      "x": 424,
      "y": 15,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_gem",
      "zone": "Z6",
      "x": 430,
      "y": 18,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_H3",
      "zone": "Z6",
      "x": 448,
      "y": 13,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_M1",
      "zone": "Z6",
      "x": 408,
      "y": 9,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_M2",
      "zone": "Z6",
      "x": 438,
      "y": 9,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_L1",
      "zone": "Z6",
      "x": 396,
      "y": 2,
      "width": 28,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P6_L2",
      "zone": "Z6",
      "x": 424,
      "y": 3,
      "width": 22,
      "height": 3,
      "type": "solid"
    },
    {
      "id": "P6_L3",
      "zone": "Z6",
      "x": 446,
      "y": 4,
      "width": 18,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P6_B2",
      "zone": "Z6",
      "x": 466,
      "y": 6,
      "width": 16,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P7_base",
      "zone": "Z7",
      "x": 482,
      "y": 4,
      "width": 13,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P7_w3L",
      "zone": "Z7",
      "x": 490,
      "y": 6,
      "width": 1,
      "height": 10,
      "type": "wallJump"
    },
    {
      "id": "P7_w3R",
      "zone": "Z7",
      "x": 495,
      "y": 4,
      "width": 1,
      "height": 12,
      "type": "wallJump"
    },
    {
      "id": "P7_top1",
      "zone": "Z7",
      "x": 496,
      "y": 15,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P7_top_hi",
      "zone": "Z7",
      "x": 500,
      "y": 18,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P7_pil",
      "zone": "Z7",
      "x": 522,
      "y": 12,
      "width": 4,
      "height": 12,
      "type": "solid"
    },
    {
      "id": "P7_exit",
      "zone": "Z7",
      "x": 528,
      "y": 14,
      "width": 12,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P8_mid",
      "zone": "Z8",
      "x": 542,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P8_trench",
      "zone": "Z8",
      "x": 546,
      "y": 2,
      "width": 16,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P8_step",
      "zone": "Z8",
      "x": 550,
      "y": 5,
      "width": 6,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P8_sanct",
      "zone": "Z8",
      "x": 556,
      "y": 7,
      "width": 16,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P9_main",
      "zone": "Z9",
      "x": 572,
      "y": 7,
      "width": 54,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P9_L",
      "zone": "Z9",
      "x": 577,
      "y": 10,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P9_R",
      "zone": "Z9",
      "x": 609,
      "y": 10,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P9_top",
      "zone": "Z9",
      "x": 592,
      "y": 14,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P10_1",
      "zone": "Z10",
      "x": 626,
      "y": 8,
      "width": 6,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P10_2",
      "zone": "Z10",
      "x": 632,
      "y": 10,
      "width": 6,
      "height": 10,
      "type": "solid"
    },
    {
      "id": "P10_3",
      "zone": "Z10",
      "x": 638,
      "y": 13,
      "width": 6,
      "height": 13,
      "type": "solid"
    },
    {
      "id": "P10_shrine",
      "zone": "Z10",
      "x": 646,
      "y": 16,
      "width": 14,
      "height": 16,
      "type": "solid"
    }
  ],
  "obstacles": [
    {
      "id": "O1_1",
      "zone": "Z1",
      "type": "crumblingPeat",
      "x": 27,
      "y": 4,
      "width": 4,
      "collapseDelay": 0.65,
      "respawnTime": 3.0
    },
    {
      "id": "O1_2",
      "zone": "Z1",
      "type": "crumblingPeat",
      "x": 33,
      "y": 4,
      "width": 3,
      "collapseDelay": 0.65,
      "respawnTime": 3.0
    },
    {
      "id": "O1_3",
      "zone": "Z1",
      "type": "bogCapBouncePad",
      "x": 42,
      "y": 5,
      "launchHeight": 5.5
    },
    {
      "id": "O1_4",
      "zone": "Z1",
      "type": "bogCapBouncePad",
      "x": 54,
      "y": 5,
      "launchHeight": 4.5
    },
    {
      "id": "O2_1",
      "zone": "Z2",
      "type": "crumblingPeat",
      "x": 77,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.6,
      "respawnTime": 3.0
    },
    {
      "id": "O2_2",
      "zone": "Z2",
      "type": "bogCapBouncePad",
      "x": 86,
      "y": 5,
      "launchHeight": 7.5
    },
    {
      "id": "O2_sp1",
      "zone": "Z2",
      "type": "thornBogSpikes",
      "x": 74,
      "y": 1,
      "width": 18
    },
    {
      "id": "O2_3",
      "zone": "Z2",
      "type": "crumblingPeat",
      "x": 113,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O2_4",
      "zone": "Z2",
      "type": "bogCapBouncePad",
      "x": 122,
      "y": 5,
      "launchHeight": 6.0
    },
    {
      "id": "O2_5",
      "zone": "Z2",
      "type": "crumblingPeat",
      "x": 131,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O2_sp2",
      "zone": "Z2",
      "type": "thornBogSpikes",
      "x": 110,
      "y": 1,
      "width": 28
    },
    {
      "id": "O3_up",
      "zone": "Z3",
      "type": "bogCapBouncePad",
      "x": 154,
      "y": 7,
      "launchHeight": 7.5
    },
    {
      "id": "O3_H_c1",
      "zone": "Z3",
      "type": "crumblingPeat",
      "x": 178,
      "y": 13,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O3_L_up",
      "zone": "Z3",
      "type": "bogCapBouncePad",
      "x": 220,
      "y": 4,
      "launchHeight": 5.0
    },
    {
      "id": "O4_sp1",
      "zone": "Z4",
      "type": "thornBogSpikes",
      "x": 250,
      "y": 15,
      "width": 1
    },
    {
      "id": "O4_c1",
      "zone": "Z4",
      "type": "crumblingPeat",
      "x": 304,
      "y": 15,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O4_up",
      "zone": "Z4",
      "type": "bogCapBouncePad",
      "x": 311,
      "y": 13,
      "launchHeight": 5.0
    },
    {
      "id": "O5_c1",
      "zone": "Z5",
      "type": "crumblingPeat",
      "x": 333,
      "y": 11,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_c2",
      "zone": "Z5",
      "type": "crumblingPeat",
      "x": 348,
      "y": 7,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_sp1",
      "zone": "Z5",
      "type": "thornBogSpikes",
      "x": 332,
      "y": 1,
      "width": 20
    },
    {
      "id": "O5_c3",
      "zone": "Z5",
      "type": "crumblingPeat",
      "x": 369,
      "y": 6,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_up",
      "zone": "Z5",
      "type": "bogCapBouncePad",
      "x": 375,
      "y": 5,
      "launchHeight": 5.5
    },
    {
      "id": "O5_sp2",
      "zone": "Z5",
      "type": "thornBogSpikes",
      "x": 368,
      "y": 1,
      "width": 12
    },
    {
      "id": "O6_up",
      "zone": "Z6",
      "type": "bogCapBouncePad",
      "x": 394,
      "y": 8,
      "launchHeight": 7.0
    },
    {
      "id": "O6_H_c1",
      "zone": "Z6",
      "type": "crumblingPeat",
      "x": 418,
      "y": 14,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O6_gem_up",
      "zone": "Z6",
      "type": "bogCapBouncePad",
      "x": 428,
      "y": 15,
      "launchHeight": 4.5
    },
    {
      "id": "O6_H_c2",
      "zone": "Z6",
      "type": "crumblingPeat",
      "x": 443,
      "y": 14,
      "width": 3,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O6_L_up",
      "zone": "Z6",
      "type": "bogCapBouncePad",
      "x": 462,
      "y": 4,
      "launchHeight": 5.0
    },
    {
      "id": "O7_c1",
      "zone": "Z7",
      "type": "crumblingPeat",
      "x": 516,
      "y": 14,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O7_up",
      "zone": "Z7",
      "type": "bogCapBouncePad",
      "x": 524,
      "y": 12,
      "launchHeight": 5.0
    },
    {
      "id": "O7_sp1",
      "zone": "Z7",
      "type": "thornBogSpikes",
      "x": 514,
      "y": 2,
      "width": 14
    },
    {
      "id": "O8_c1",
      "zone": "Z8",
      "type": "crumblingPeat",
      "x": 541,
      "y": 7,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O8_sp1",
      "zone": "Z8",
      "type": "thornBogSpikes",
      "x": 540,
      "y": 2,
      "width": 6
    },
    {
      "id": "O8_up1",
      "zone": "Z8",
      "type": "bogCapBouncePad",
      "x": 547,
      "y": 2,
      "launchHeight": 5.5
    },
    {
      "id": "O8_up2",
      "zone": "Z8",
      "type": "bogCapBouncePad",
      "x": 554,
      "y": 5,
      "launchHeight": 4.5
    },
    {
      "id": "O9_escL",
      "zone": "Z9",
      "type": "bogCapBouncePad",
      "x": 587,
      "y": 7,
      "launchHeight": 6.0
    },
    {
      "id": "O9_escR",
      "zone": "Z9",
      "type": "bogCapBouncePad",
      "x": 611,
      "y": 7,
      "launchHeight": 6.0
    },
    {
      "id": "O10_up",
      "zone": "Z10",
      "type": "bogCapBouncePad",
      "x": 642,
      "y": 13,
      "launchHeight": 5.5
    }
  ],
  "gems": [
    {
      "id": "Gem_1",
      "zone": "Z2",
      "x": 80,
      "y": 13,
      "unlockOnArenaClear": false,
      "hint": "High canopy bough above first bog-cap stump"
    },
    {
      "id": "Gem_2",
      "zone": "Z6",
      "x": 435,
      "y": 19,
      "unlockOnArenaClear": false,
      "hint": "Upper bog-cap perch above Zone 6 High Road"
    },
    {
      "id": "Gem_3",
      "zone": "Z9",
      "x": 623,
      "y": 8,
      "unlockOnArenaClear": true,
      "hint": "Unlocks upon clearing Sealed Bramble Courtyard"
    }
  ]
}
```

---

# Stage 7: Galewatch Spire (690 Tiles — Pure Hardcore)

## 10-Zone Endurance Flow

| Zone | Name | X Range | Length | Key Structural Feature |
| :--- | :--- | :--- | :--- | :--- |
| **Z1** | Stormgate Approach | `0–74` | 74t | 24t entry deck + overhead shortcut + safe practice crumble pit + double bounce warm-up |
| **Z2** | Shattered Causeway | `74–156` | 82t | Twin-span spike canyon + 18t mid-island with upper tier + high **Gem #1** detour |
| **Z3** | Twin-Tier Watchruins | `156–244` | 88t | First 3-tier split (High / Mid / Low 28t+20t+18t) reconverging on 18t Breather Terrace #1 |
| **Z4** | Twin Tempest Bell-Shafts | `244–316` | 72t | Staggered **4-tile wall-jump chimneys #1 & #2** linked by an 18t upper bridge |
| **Z5** | Gale-Swept Viaduct | `316–406` | 90t | Mid-stage endurance canyon with multi-step descent, mid-island, and pillar bounce |
| **Z6** | Upper Rampart & Barracks Split | `406–502` | 96t | Second 3-tier split with overhead **Gem #2** bounce perch reconverging on Breather Terrace #2 |
| **Z7** | High Belfry Chimney | `502–560` | 58t | Third **4-tile wall-jump chimney #3** rising to `Y = 15–18` upper catwalk |
| **Z8** | Wind-Scoured Trench & Sanctuary | `560–602` | 42t | Cascade descent into deep `Y = 2` trench, twin-bounce climb to 16t Pre-Climax Sanctuary (0 checkpoints) |
| **Z9** | Sealed Lightning Courtyard | `602–656` | 54t | 54-tile **3-tier Sealed Climax Courtyard** (`Y = 7 / 10 / 14`) + twin escape pads + **Gem #3** unlock |
| **Z10** | Galewatch Awakening Summit | `656–690` | 34t | 3-step ruin summit climb + celebratory bounce vault to **Lantern Post** (`Y = 16`) |

## Unity-Ready JSON Beat Sheet (Stage 7)

```json
{
  "stageId": "stage_07_galewatch_spire_hardcore",
  "stageName": "Galewatch Spire",
  "act": 2,
  "difficultyMode": "HARDCORE_ENDURANCE_NO_CHECKPOINT",
  "encounterType": "MOBS_ONLY",
  "checkpointsEnabled": false,
  "guaranteedTorchOnFinalMob": true,
  "bounds": {
    "minX": 0,
    "maxX": 690,
    "minY": 0,
    "maxY": 21
  },
  "spawnPoint": {
    "x": 3,
    "y": 5
  },
  "lanternPost": {
    "x": 683,
    "y": 17,
    "triggerDawnBloom": true
  },
  "zones": [
    {
      "id": "Z1",
      "name": "Stormgate Approach",
      "startX": 0,
      "endX": 74
    },
    {
      "id": "Z2",
      "name": "Shattered Causeway",
      "startX": 74,
      "endX": 156
    },
    {
      "id": "Z3",
      "name": "Twin-Tier Watchruins",
      "startX": 156,
      "endX": 244
    },
    {
      "id": "Z4",
      "name": "Twin Tempest Bell-Shafts",
      "startX": 244,
      "endX": 316
    },
    {
      "id": "Z5",
      "name": "Gale-Swept Viaduct",
      "startX": 316,
      "endX": 406
    },
    {
      "id": "Z6",
      "name": "Upper Rampart & Barracks Split",
      "startX": 406,
      "endX": 502
    },
    {
      "id": "Z7",
      "name": "High Belfry Chimney",
      "startX": 502,
      "endX": 560
    },
    {
      "id": "Z8",
      "name": "Wind-Scoured Trench & Sanctuary",
      "startX": 560,
      "endX": 602
    },
    {
      "id": "Z9",
      "name": "Sealed Lightning Courtyard",
      "startX": 602,
      "endX": 656,
      "isSealedArena": true,
      "triggerX": 606,
      "westGateX": 603,
      "eastGateX": 655
    },
    {
      "id": "Z10",
      "name": "Galewatch Awakening Summit",
      "startX": 656,
      "endX": 690
    }
  ],
  "platforms": [
    {
      "id": "P1_1",
      "zone": "Z1",
      "x": 0,
      "y": 4,
      "width": 24,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P1_1_hi",
      "zone": "Z1",
      "x": 10,
      "y": 7,
      "width": 11,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P1_2_safe",
      "zone": "Z1",
      "x": 24,
      "y": 1,
      "width": 14,
      "height": 1,
      "type": "solid"
    },
    {
      "id": "P1_2_step",
      "zone": "Z1",
      "x": 36,
      "y": 3,
      "width": 2,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P1_3",
      "zone": "Z1",
      "x": 38,
      "y": 5,
      "width": 18,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P1_3_hi",
      "zone": "Z1",
      "x": 44,
      "y": 9,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P1_4",
      "zone": "Z1",
      "x": 58,
      "y": 6,
      "width": 16,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P2_pil1",
      "zone": "Z2",
      "x": 85,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P2_gem",
      "zone": "Z2",
      "x": 78,
      "y": 12,
      "width": 11,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_mid",
      "zone": "Z2",
      "x": 92,
      "y": 6,
      "width": 18,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P2_mid_hi",
      "zone": "Z2",
      "x": 97,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_pil2",
      "zone": "Z2",
      "x": 121,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P2_arch",
      "zone": "Z2",
      "x": 127,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_far",
      "zone": "Z2",
      "x": 138,
      "y": 7,
      "width": 18,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P3_H1",
      "zone": "Z3",
      "x": 158,
      "y": 13,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_H2",
      "zone": "Z3",
      "x": 184,
      "y": 14,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_H3",
      "zone": "Z3",
      "x": 204,
      "y": 12,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_M1",
      "zone": "Z3",
      "x": 166,
      "y": 8,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_M2",
      "zone": "Z3",
      "x": 192,
      "y": 8,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_L1",
      "zone": "Z3",
      "x": 156,
      "y": 2,
      "width": 28,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P3_L2",
      "zone": "Z3",
      "x": 184,
      "y": 3,
      "width": 20,
      "height": 3,
      "type": "solid"
    },
    {
      "id": "P3_L3",
      "zone": "Z3",
      "x": 204,
      "y": 4,
      "width": 18,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P3_B1",
      "zone": "Z3",
      "x": 226,
      "y": 6,
      "width": 18,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P4_base1",
      "zone": "Z4",
      "x": 244,
      "y": 4,
      "width": 12,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P4_w1L",
      "zone": "Z4",
      "x": 251,
      "y": 6,
      "width": 1,
      "height": 9,
      "type": "wallJump"
    },
    {
      "id": "P4_w1R",
      "zone": "Z4",
      "x": 256,
      "y": 4,
      "width": 1,
      "height": 11,
      "type": "wallJump"
    },
    {
      "id": "P4_alc1",
      "zone": "Z4",
      "x": 241,
      "y": 15,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P4_bridge",
      "zone": "Z4",
      "x": 257,
      "y": 13,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P4_base2",
      "zone": "Z4",
      "x": 275,
      "y": 8,
      "width": 10,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P4_w2L",
      "zone": "Z4",
      "x": 279,
      "y": 10,
      "width": 1,
      "height": 7,
      "type": "wallJump"
    },
    {
      "id": "P4_w2R",
      "zone": "Z4",
      "x": 284,
      "y": 8,
      "width": 1,
      "height": 9,
      "type": "wallJump"
    },
    {
      "id": "P4_top",
      "zone": "Z4",
      "x": 285,
      "y": 16,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P4_pil",
      "zone": "Z4",
      "x": 309,
      "y": 13,
      "width": 4,
      "height": 13,
      "type": "solid"
    },
    {
      "id": "P5_entry",
      "zone": "Z5",
      "x": 316,
      "y": 13,
      "width": 16,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P5_drop1",
      "zone": "Z5",
      "x": 336,
      "y": 9,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P5_island1",
      "zone": "Z5",
      "x": 352,
      "y": 6,
      "width": 21,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P5_island1_hi",
      "zone": "Z5",
      "x": 356,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P5_pil",
      "zone": "Z5",
      "x": 379,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P5_exit",
      "zone": "Z5",
      "x": 385,
      "y": 8,
      "width": 21,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P6_H1",
      "zone": "Z6",
      "x": 408,
      "y": 14,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_H2",
      "zone": "Z6",
      "x": 434,
      "y": 15,
      "width": 23,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_gem",
      "zone": "Z6",
      "x": 440,
      "y": 18,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_H3",
      "zone": "Z6",
      "x": 463,
      "y": 13,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_M1",
      "zone": "Z6",
      "x": 418,
      "y": 9,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_M2",
      "zone": "Z6",
      "x": 448,
      "y": 9,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_L1",
      "zone": "Z6",
      "x": 406,
      "y": 2,
      "width": 28,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P6_L2",
      "zone": "Z6",
      "x": 434,
      "y": 3,
      "width": 32,
      "height": 3,
      "type": "solid"
    },
    {
      "id": "P6_L3",
      "zone": "Z6",
      "x": 466,
      "y": 4,
      "width": 18,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P6_B2",
      "zone": "Z6",
      "x": 486,
      "y": 6,
      "width": 16,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P7_base",
      "zone": "Z7",
      "x": 502,
      "y": 4,
      "width": 13,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P7_w3L",
      "zone": "Z7",
      "x": 510,
      "y": 6,
      "width": 1,
      "height": 10,
      "type": "wallJump"
    },
    {
      "id": "P7_w3R",
      "zone": "Z7",
      "x": 515,
      "y": 4,
      "width": 1,
      "height": 12,
      "type": "wallJump"
    },
    {
      "id": "P7_top1",
      "zone": "Z7",
      "x": 516,
      "y": 15,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P7_top_hi",
      "zone": "Z7",
      "x": 520,
      "y": 18,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P7_pil",
      "zone": "Z7",
      "x": 542,
      "y": 12,
      "width": 4,
      "height": 12,
      "type": "solid"
    },
    {
      "id": "P7_exit",
      "zone": "Z7",
      "x": 548,
      "y": 14,
      "width": 12,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P8_mid",
      "zone": "Z8",
      "x": 562,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P8_trench",
      "zone": "Z8",
      "x": 566,
      "y": 2,
      "width": 26,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P8_step",
      "zone": "Z8",
      "x": 580,
      "y": 5,
      "width": 6,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P8_sanct",
      "zone": "Z8",
      "x": 586,
      "y": 7,
      "width": 16,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P9_main",
      "zone": "Z9",
      "x": 602,
      "y": 7,
      "width": 54,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P9_L",
      "zone": "Z9",
      "x": 607,
      "y": 10,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P9_R",
      "zone": "Z9",
      "x": 639,
      "y": 10,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P9_top",
      "zone": "Z9",
      "x": 622,
      "y": 14,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P10_1",
      "zone": "Z10",
      "x": 656,
      "y": 8,
      "width": 6,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P10_2",
      "zone": "Z10",
      "x": 662,
      "y": 10,
      "width": 6,
      "height": 10,
      "type": "solid"
    },
    {
      "id": "P10_3",
      "zone": "Z10",
      "x": 668,
      "y": 13,
      "width": 6,
      "height": 13,
      "type": "solid"
    },
    {
      "id": "P10_shrine",
      "zone": "Z10",
      "x": 676,
      "y": 16,
      "width": 14,
      "height": 16,
      "type": "solid"
    }
  ],
  "obstacles": [
    {
      "id": "O1_1",
      "zone": "Z1",
      "type": "crumblingLedge",
      "x": 27,
      "y": 4,
      "width": 4,
      "collapseDelay": 0.65,
      "respawnTime": 3.0
    },
    {
      "id": "O1_2",
      "zone": "Z1",
      "type": "crumblingLedge",
      "x": 33,
      "y": 4,
      "width": 3,
      "collapseDelay": 0.65,
      "respawnTime": 3.0
    },
    {
      "id": "O1_3",
      "zone": "Z1",
      "type": "updraftPad",
      "x": 42,
      "y": 5,
      "launchHeight": 5.5
    },
    {
      "id": "O1_4",
      "zone": "Z1",
      "type": "updraftPad",
      "x": 54,
      "y": 5,
      "launchHeight": 4.5
    },
    {
      "id": "O2_1",
      "zone": "Z2",
      "type": "crumblingLedge",
      "x": 77,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.6,
      "respawnTime": 3.0
    },
    {
      "id": "O2_2",
      "zone": "Z2",
      "type": "updraftPad",
      "x": 86,
      "y": 5,
      "launchHeight": 7.5
    },
    {
      "id": "O2_sp1",
      "zone": "Z2",
      "type": "spikes",
      "x": 74,
      "y": 1,
      "width": 18
    },
    {
      "id": "O2_3",
      "zone": "Z2",
      "type": "crumblingLedge",
      "x": 113,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O2_4",
      "zone": "Z2",
      "type": "updraftPad",
      "x": 122,
      "y": 5,
      "launchHeight": 6.0
    },
    {
      "id": "O2_5",
      "zone": "Z2",
      "type": "crumblingLedge",
      "x": 131,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O2_sp2",
      "zone": "Z2",
      "type": "spikes",
      "x": 110,
      "y": 1,
      "width": 28
    },
    {
      "id": "O3_up",
      "zone": "Z3",
      "type": "updraftPad",
      "x": 154,
      "y": 7,
      "launchHeight": 7.5
    },
    {
      "id": "O3_H_c1",
      "zone": "Z3",
      "type": "crumblingLedge",
      "x": 178,
      "y": 13,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O3_L_up",
      "zone": "Z3",
      "type": "updraftPad",
      "x": 220,
      "y": 4,
      "launchHeight": 5.0
    },
    {
      "id": "O4_sp1",
      "zone": "Z4",
      "type": "spikes",
      "x": 250,
      "y": 15,
      "width": 1
    },
    {
      "id": "O4_c1",
      "zone": "Z4",
      "type": "crumblingLedge",
      "x": 304,
      "y": 15,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O4_up",
      "zone": "Z4",
      "type": "updraftPad",
      "x": 311,
      "y": 13,
      "launchHeight": 5.0
    },
    {
      "id": "O5_c1",
      "zone": "Z5",
      "type": "crumblingLedge",
      "x": 333,
      "y": 11,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_c2",
      "zone": "Z5",
      "type": "crumblingLedge",
      "x": 348,
      "y": 7,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_sp1",
      "zone": "Z5",
      "type": "spikes",
      "x": 332,
      "y": 1,
      "width": 20
    },
    {
      "id": "O5_c3",
      "zone": "Z5",
      "type": "crumblingLedge",
      "x": 374,
      "y": 6,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_up",
      "zone": "Z5",
      "type": "updraftPad",
      "x": 380,
      "y": 5,
      "launchHeight": 5.5
    },
    {
      "id": "O5_sp2",
      "zone": "Z5",
      "type": "spikes",
      "x": 373,
      "y": 1,
      "width": 12
    },
    {
      "id": "O6_up",
      "zone": "Z6",
      "type": "updraftPad",
      "x": 404,
      "y": 8,
      "launchHeight": 7.0
    },
    {
      "id": "O6_H_c1",
      "zone": "Z6",
      "type": "crumblingLedge",
      "x": 428,
      "y": 14,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O6_gem_up",
      "zone": "Z6",
      "type": "updraftPad",
      "x": 438,
      "y": 15,
      "launchHeight": 4.5
    },
    {
      "id": "O6_H_c2",
      "zone": "Z6",
      "type": "crumblingLedge",
      "x": 458,
      "y": 14,
      "width": 3,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O6_L_up",
      "zone": "Z6",
      "type": "updraftPad",
      "x": 482,
      "y": 4,
      "launchHeight": 5.0
    },
    {
      "id": "O7_c1",
      "zone": "Z7",
      "type": "crumblingLedge",
      "x": 536,
      "y": 14,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O7_up",
      "zone": "Z7",
      "type": "updraftPad",
      "x": 544,
      "y": 12,
      "launchHeight": 5.0
    },
    {
      "id": "O7_sp1",
      "zone": "Z7",
      "type": "spikes",
      "x": 534,
      "y": 2,
      "width": 14
    },
    {
      "id": "O8_c1",
      "zone": "Z8",
      "type": "crumblingLedge",
      "x": 561,
      "y": 7,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O8_sp1",
      "zone": "Z8",
      "type": "spikes",
      "x": 560,
      "y": 2,
      "width": 6
    },
    {
      "id": "O8_up1",
      "zone": "Z8",
      "type": "updraftPad",
      "x": 577,
      "y": 2,
      "launchHeight": 5.5
    },
    {
      "id": "O8_up2",
      "zone": "Z8",
      "type": "updraftPad",
      "x": 584,
      "y": 5,
      "launchHeight": 4.5
    },
    {
      "id": "O9_escL",
      "zone": "Z9",
      "type": "updraftPad",
      "x": 617,
      "y": 7,
      "launchHeight": 6.0
    },
    {
      "id": "O9_escR",
      "zone": "Z9",
      "type": "updraftPad",
      "x": 641,
      "y": 7,
      "launchHeight": 6.0
    },
    {
      "id": "O10_up",
      "zone": "Z10",
      "type": "updraftPad",
      "x": 672,
      "y": 13,
      "launchHeight": 5.5
    }
  ],
  "gems": [
    {
      "id": "Gem_1",
      "zone": "Z2",
      "x": 80,
      "y": 13,
      "unlockOnArenaClear": false,
      "hint": "High arch above first storm canyon updraft"
    },
    {
      "id": "Gem_2",
      "zone": "Z6",
      "x": 445,
      "y": 19,
      "unlockOnArenaClear": false,
      "hint": "Moonlit perch above Zone 6 High Rampart"
    },
    {
      "id": "Gem_3",
      "zone": "Z9",
      "x": 653,
      "y": 8,
      "unlockOnArenaClear": true,
      "hint": "Unlocks upon clearing Sealed Lightning Courtyard"
    }
  ]
}
```

---

# Stage 8: Gilded Catacombs (720 Tiles — Pure Hardcore)

## 10-Zone Endurance Flow

| Zone | Name | X Range | Length | Key Structural Feature |
| :--- | :--- | :--- | :--- | :--- |
| **Z1** | Reliquary Vestibule | `0–74` | 74t | 24t entry deck + overhead shortcut + safe practice crumble pit + double bounce warm-up |
| **Z2** | Sunken Sarcophagus Chasm | `74–156` | 82t | Twin-span spike canyon + 18t mid-island with upper tier + high **Gem #1** detour |
| **Z3** | Chandelier & Bone Vault Split | `156–244` | 88t | First 3-tier split (High / Mid / Low 28t+20t+18t) reconverging on 18t Breather Terrace #1 |
| **Z4** | Dual Gilded Reliquary Shafts | `244–316` | 72t | Staggered **4-tile wall-jump chimneys #1 & #2** linked by an 18t upper bridge |
| **Z5** | Collapsed Treasury Span | `316–416` | 100t | Mid-stage endurance canyon with multi-step descent, mid-island, and pillar bounce |
| **Z6** | Grand Gallery & Ossuary Split | `416–522` | 106t | Second 3-tier split with overhead **Gem #2** bounce perch reconverging on Breather Terrace #2 |
| **Z7** | Crown Vault Chimney | `522–580` | 58t | Third **4-tile wall-jump chimney #3** rising to `Y = 15–18` upper catwalk |
| **Z8** | Deep Gold Trench & Sanctuary | `580–632` | 52t | Cascade descent into deep `Y = 2` trench, twin-bounce climb to 16t Pre-Climax Sanctuary (0 checkpoints) |
| **Z9** | Sealed Treasury Courtyard | `632–686` | 54t | 54-tile **3-tier Sealed Climax Courtyard** (`Y = 7 / 10 / 14`) + twin escape pads + **Gem #3** unlock |
| **Z10** | Gilded Awakening Summit | `686–720` | 34t | 3-step ruin summit climb + celebratory bounce vault to **Lantern Post** (`Y = 16`) |

## Unity-Ready JSON Beat Sheet (Stage 8)

```json
{
  "stageId": "stage_08_gilded_catacombs_hardcore",
  "stageName": "Gilded Catacombs",
  "act": 2,
  "difficultyMode": "HARDCORE_ENDURANCE_NO_CHECKPOINT",
  "encounterType": "MOBS_ONLY",
  "checkpointsEnabled": false,
  "guaranteedTorchOnFinalMob": true,
  "bounds": {
    "minX": 0,
    "maxX": 720,
    "minY": 0,
    "maxY": 21
  },
  "spawnPoint": {
    "x": 3,
    "y": 7
  },
  "lanternPost": {
    "x": 713,
    "y": 17,
    "triggerDawnBloom": true
  },
  "zones": [
    {
      "id": "Z1",
      "name": "Reliquary Vestibule",
      "startX": 0,
      "endX": 74
    },
    {
      "id": "Z2",
      "name": "Sunken Sarcophagus Chasm",
      "startX": 74,
      "endX": 156
    },
    {
      "id": "Z3",
      "name": "Chandelier & Bone Vault Split",
      "startX": 156,
      "endX": 244
    },
    {
      "id": "Z4",
      "name": "Dual Gilded Reliquary Shafts",
      "startX": 244,
      "endX": 316
    },
    {
      "id": "Z5",
      "name": "Collapsed Treasury Span",
      "startX": 316,
      "endX": 416
    },
    {
      "id": "Z6",
      "name": "Grand Gallery & Ossuary Split",
      "startX": 416,
      "endX": 522
    },
    {
      "id": "Z7",
      "name": "Crown Vault Chimney",
      "startX": 522,
      "endX": 580
    },
    {
      "id": "Z8",
      "name": "Deep Gold Trench & Sanctuary",
      "startX": 580,
      "endX": 632
    },
    {
      "id": "Z9",
      "name": "Sealed Treasury Courtyard",
      "startX": 632,
      "endX": 686,
      "isSealedArena": true,
      "triggerX": 636,
      "westGateX": 633,
      "eastGateX": 685
    },
    {
      "id": "Z10",
      "name": "Gilded Awakening Summit",
      "startX": 686,
      "endX": 720
    }
  ],
  "platforms": [
    {
      "id": "P1_1",
      "zone": "Z1",
      "x": 0,
      "y": 6,
      "width": 24,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P1_1_hi",
      "zone": "Z1",
      "x": 10,
      "y": 9,
      "width": 11,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P1_2_safe",
      "zone": "Z1",
      "x": 24,
      "y": 1,
      "width": 14,
      "height": 1,
      "type": "solid"
    },
    {
      "id": "P1_2_step",
      "zone": "Z1",
      "x": 36,
      "y": 3,
      "width": 2,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P1_3",
      "zone": "Z1",
      "x": 38,
      "y": 7,
      "width": 18,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P1_3_hi",
      "zone": "Z1",
      "x": 44,
      "y": 11,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P1_4",
      "zone": "Z1",
      "x": 58,
      "y": 8,
      "width": 16,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P2_pil1",
      "zone": "Z2",
      "x": 85,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P2_gem",
      "zone": "Z2",
      "x": 78,
      "y": 12,
      "width": 11,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_mid",
      "zone": "Z2",
      "x": 92,
      "y": 6,
      "width": 18,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P2_mid_hi",
      "zone": "Z2",
      "x": 97,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_pil2",
      "zone": "Z2",
      "x": 121,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P2_arch",
      "zone": "Z2",
      "x": 127,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P2_far",
      "zone": "Z2",
      "x": 138,
      "y": 7,
      "width": 18,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P3_H1",
      "zone": "Z3",
      "x": 158,
      "y": 13,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_H2",
      "zone": "Z3",
      "x": 184,
      "y": 14,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_H3",
      "zone": "Z3",
      "x": 204,
      "y": 12,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_M1",
      "zone": "Z3",
      "x": 166,
      "y": 8,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_M2",
      "zone": "Z3",
      "x": 192,
      "y": 8,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P3_L1",
      "zone": "Z3",
      "x": 156,
      "y": 2,
      "width": 28,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P3_L2",
      "zone": "Z3",
      "x": 184,
      "y": 3,
      "width": 20,
      "height": 3,
      "type": "solid"
    },
    {
      "id": "P3_L3",
      "zone": "Z3",
      "x": 204,
      "y": 4,
      "width": 18,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P3_B1",
      "zone": "Z3",
      "x": 226,
      "y": 6,
      "width": 18,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P4_base1",
      "zone": "Z4",
      "x": 244,
      "y": 4,
      "width": 12,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P4_w1L",
      "zone": "Z4",
      "x": 251,
      "y": 6,
      "width": 1,
      "height": 9,
      "type": "wallJump"
    },
    {
      "id": "P4_w1R",
      "zone": "Z4",
      "x": 256,
      "y": 4,
      "width": 1,
      "height": 11,
      "type": "wallJump"
    },
    {
      "id": "P4_alc1",
      "zone": "Z4",
      "x": 241,
      "y": 15,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P4_bridge",
      "zone": "Z4",
      "x": 257,
      "y": 13,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P4_base2",
      "zone": "Z4",
      "x": 275,
      "y": 8,
      "width": 10,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P4_w2L",
      "zone": "Z4",
      "x": 279,
      "y": 10,
      "width": 1,
      "height": 7,
      "type": "wallJump"
    },
    {
      "id": "P4_w2R",
      "zone": "Z4",
      "x": 284,
      "y": 8,
      "width": 1,
      "height": 9,
      "type": "wallJump"
    },
    {
      "id": "P4_top",
      "zone": "Z4",
      "x": 285,
      "y": 16,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P4_pil",
      "zone": "Z4",
      "x": 309,
      "y": 13,
      "width": 4,
      "height": 13,
      "type": "solid"
    },
    {
      "id": "P5_entry",
      "zone": "Z5",
      "x": 316,
      "y": 13,
      "width": 16,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P5_drop1",
      "zone": "Z5",
      "x": 336,
      "y": 9,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P5_island1",
      "zone": "Z5",
      "x": 352,
      "y": 6,
      "width": 26,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P5_island1_hi",
      "zone": "Z5",
      "x": 356,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P5_pil",
      "zone": "Z5",
      "x": 384,
      "y": 5,
      "width": 3,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P5_exit",
      "zone": "Z5",
      "x": 390,
      "y": 8,
      "width": 26,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P6_H1",
      "zone": "Z6",
      "x": 418,
      "y": 14,
      "width": 18,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_H2",
      "zone": "Z6",
      "x": 444,
      "y": 15,
      "width": 28,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_gem",
      "zone": "Z6",
      "x": 450,
      "y": 18,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_H3",
      "zone": "Z6",
      "x": 478,
      "y": 13,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_M1",
      "zone": "Z6",
      "x": 428,
      "y": 9,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_M2",
      "zone": "Z6",
      "x": 458,
      "y": 9,
      "width": 16,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P6_L1",
      "zone": "Z6",
      "x": 416,
      "y": 2,
      "width": 28,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P6_L2",
      "zone": "Z6",
      "x": 444,
      "y": 3,
      "width": 42,
      "height": 3,
      "type": "solid"
    },
    {
      "id": "P6_L3",
      "zone": "Z6",
      "x": 486,
      "y": 4,
      "width": 18,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P6_B2",
      "zone": "Z6",
      "x": 506,
      "y": 6,
      "width": 16,
      "height": 6,
      "type": "solid"
    },
    {
      "id": "P7_base",
      "zone": "Z7",
      "x": 522,
      "y": 4,
      "width": 13,
      "height": 4,
      "type": "solid"
    },
    {
      "id": "P7_w3L",
      "zone": "Z7",
      "x": 530,
      "y": 6,
      "width": 1,
      "height": 10,
      "type": "wallJump"
    },
    {
      "id": "P7_w3R",
      "zone": "Z7",
      "x": 535,
      "y": 4,
      "width": 1,
      "height": 12,
      "type": "wallJump"
    },
    {
      "id": "P7_top1",
      "zone": "Z7",
      "x": 536,
      "y": 15,
      "width": 18,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P7_top_hi",
      "zone": "Z7",
      "x": 540,
      "y": 18,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P7_pil",
      "zone": "Z7",
      "x": 562,
      "y": 12,
      "width": 4,
      "height": 12,
      "type": "solid"
    },
    {
      "id": "P7_exit",
      "zone": "Z7",
      "x": 568,
      "y": 14,
      "width": 12,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P8_mid",
      "zone": "Z8",
      "x": 582,
      "y": 10,
      "width": 10,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P8_trench",
      "zone": "Z8",
      "x": 586,
      "y": 2,
      "width": 36,
      "height": 2,
      "type": "solid"
    },
    {
      "id": "P8_step",
      "zone": "Z8",
      "x": 610,
      "y": 5,
      "width": 6,
      "height": 5,
      "type": "solid"
    },
    {
      "id": "P8_sanct",
      "zone": "Z8",
      "x": 616,
      "y": 7,
      "width": 16,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P9_main",
      "zone": "Z9",
      "x": 632,
      "y": 7,
      "width": 54,
      "height": 7,
      "type": "solid"
    },
    {
      "id": "P9_L",
      "zone": "Z9",
      "x": 637,
      "y": 10,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P9_R",
      "zone": "Z9",
      "x": 669,
      "y": 10,
      "width": 12,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P9_top",
      "zone": "Z9",
      "x": 652,
      "y": 14,
      "width": 14,
      "height": 1,
      "type": "oneWay"
    },
    {
      "id": "P10_1",
      "zone": "Z10",
      "x": 686,
      "y": 8,
      "width": 6,
      "height": 8,
      "type": "solid"
    },
    {
      "id": "P10_2",
      "zone": "Z10",
      "x": 692,
      "y": 10,
      "width": 6,
      "height": 10,
      "type": "solid"
    },
    {
      "id": "P10_3",
      "zone": "Z10",
      "x": 698,
      "y": 13,
      "width": 6,
      "height": 13,
      "type": "solid"
    },
    {
      "id": "P10_shrine",
      "zone": "Z10",
      "x": 706,
      "y": 16,
      "width": 14,
      "height": 16,
      "type": "solid"
    }
  ],
  "obstacles": [
    {
      "id": "O1_1",
      "zone": "Z1",
      "type": "crumblingGoldSlab",
      "x": 27,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.65,
      "respawnTime": 3.0
    },
    {
      "id": "O1_2",
      "zone": "Z1",
      "type": "crumblingGoldSlab",
      "x": 33,
      "y": 6,
      "width": 3,
      "collapseDelay": 0.65,
      "respawnTime": 3.0
    },
    {
      "id": "O1_3",
      "zone": "Z1",
      "type": "bouncePad",
      "x": 42,
      "y": 7,
      "launchHeight": 5.5
    },
    {
      "id": "O1_4",
      "zone": "Z1",
      "type": "bouncePad",
      "x": 54,
      "y": 7,
      "launchHeight": 4.5
    },
    {
      "id": "O2_1",
      "zone": "Z2",
      "type": "crumblingGoldSlab",
      "x": 77,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.6,
      "respawnTime": 3.0
    },
    {
      "id": "O2_2",
      "zone": "Z2",
      "type": "bouncePad",
      "x": 86,
      "y": 5,
      "launchHeight": 7.5
    },
    {
      "id": "O2_sp1",
      "zone": "Z2",
      "type": "cryptSpikes",
      "x": 74,
      "y": 1,
      "width": 18
    },
    {
      "id": "O2_3",
      "zone": "Z2",
      "type": "crumblingGoldSlab",
      "x": 113,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O2_4",
      "zone": "Z2",
      "type": "bouncePad",
      "x": 122,
      "y": 5,
      "launchHeight": 6.0
    },
    {
      "id": "O2_5",
      "zone": "Z2",
      "type": "crumblingGoldSlab",
      "x": 131,
      "y": 6,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O2_sp2",
      "zone": "Z2",
      "type": "cryptSpikes",
      "x": 110,
      "y": 1,
      "width": 28
    },
    {
      "id": "O3_up",
      "zone": "Z3",
      "type": "bouncePad",
      "x": 154,
      "y": 7,
      "launchHeight": 7.5
    },
    {
      "id": "O3_H_c1",
      "zone": "Z3",
      "type": "crumblingGoldSlab",
      "x": 178,
      "y": 13,
      "width": 4,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O3_L_up",
      "zone": "Z3",
      "type": "bouncePad",
      "x": 220,
      "y": 4,
      "launchHeight": 5.0
    },
    {
      "id": "O4_sp1",
      "zone": "Z4",
      "type": "cryptSpikes",
      "x": 250,
      "y": 15,
      "width": 1
    },
    {
      "id": "O4_c1",
      "zone": "Z4",
      "type": "crumblingGoldSlab",
      "x": 304,
      "y": 15,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O4_up",
      "zone": "Z4",
      "type": "bouncePad",
      "x": 311,
      "y": 13,
      "launchHeight": 5.0
    },
    {
      "id": "O5_c1",
      "zone": "Z5",
      "type": "crumblingGoldSlab",
      "x": 333,
      "y": 11,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_c2",
      "zone": "Z5",
      "type": "crumblingGoldSlab",
      "x": 348,
      "y": 7,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_sp1",
      "zone": "Z5",
      "type": "cryptSpikes",
      "x": 332,
      "y": 1,
      "width": 20
    },
    {
      "id": "O5_c3",
      "zone": "Z5",
      "type": "crumblingGoldSlab",
      "x": 379,
      "y": 6,
      "width": 3,
      "collapseDelay": 0.55,
      "respawnTime": 3.0
    },
    {
      "id": "O5_up",
      "zone": "Z5",
      "type": "bouncePad",
      "x": 385,
      "y": 5,
      "launchHeight": 5.5
    },
    {
      "id": "O5_sp2",
      "zone": "Z5",
      "type": "cryptSpikes",
      "x": 378,
      "y": 1,
      "width": 12
    },
    {
      "id": "O6_up",
      "zone": "Z6",
      "type": "bouncePad",
      "x": 414,
      "y": 8,
      "launchHeight": 7.0
    },
    {
      "id": "O6_H_c1",
      "zone": "Z6",
      "type": "crumblingGoldSlab",
      "x": 438,
      "y": 14,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O6_gem_up",
      "zone": "Z6",
      "type": "bouncePad",
      "x": 448,
      "y": 15,
      "launchHeight": 4.5
    },
    {
      "id": "O6_H_c2",
      "zone": "Z6",
      "type": "crumblingGoldSlab",
      "x": 473,
      "y": 14,
      "width": 3,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O6_L_up",
      "zone": "Z6",
      "type": "bouncePad",
      "x": 502,
      "y": 4,
      "launchHeight": 5.0
    },
    {
      "id": "O7_c1",
      "zone": "Z7",
      "type": "crumblingGoldSlab",
      "x": 556,
      "y": 14,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O7_up",
      "zone": "Z7",
      "type": "bouncePad",
      "x": 564,
      "y": 12,
      "launchHeight": 5.0
    },
    {
      "id": "O7_sp1",
      "zone": "Z7",
      "type": "cryptSpikes",
      "x": 554,
      "y": 2,
      "width": 14
    },
    {
      "id": "O8_c1",
      "zone": "Z8",
      "type": "crumblingGoldSlab",
      "x": 581,
      "y": 7,
      "width": 4,
      "collapseDelay": 0.5,
      "respawnTime": 3.0
    },
    {
      "id": "O8_sp1",
      "zone": "Z8",
      "type": "cryptSpikes",
      "x": 580,
      "y": 2,
      "width": 6
    },
    {
      "id": "O8_up1",
      "zone": "Z8",
      "type": "bouncePad",
      "x": 607,
      "y": 2,
      "launchHeight": 5.5
    },
    {
      "id": "O8_up2",
      "zone": "Z8",
      "type": "bouncePad",
      "x": 614,
      "y": 5,
      "launchHeight": 4.5
    },
    {
      "id": "O9_escL",
      "zone": "Z9",
      "type": "bouncePad",
      "x": 647,
      "y": 7,
      "launchHeight": 6.0
    },
    {
      "id": "O9_escR",
      "zone": "Z9",
      "type": "bouncePad",
      "x": 671,
      "y": 7,
      "launchHeight": 6.0
    },
    {
      "id": "O10_up",
      "zone": "Z10",
      "type": "bouncePad",
      "x": 702,
      "y": 13,
      "launchHeight": 5.5
    }
  ],
  "gems": [
    {
      "id": "Gem_1",
      "zone": "Z2",
      "x": 80,
      "y": 13,
      "unlockOnArenaClear": false,
      "hint": "High chandelier gallery above first chasm pedestal"
    },
    {
      "id": "Gem_2",
      "zone": "Z6",
      "x": 455,
      "y": 19,
      "unlockOnArenaClear": false,
      "hint": "Secret crown ledge above Zone 6 Grand Gallery"
    },
    {
      "id": "Gem_3",
      "zone": "Z9",
      "x": 683,
      "y": 8,
      "unlockOnArenaClear": true,
      "hint": "Unlocks upon clearing Sealed Treasury Courtyard"
    }
  ]
}
```