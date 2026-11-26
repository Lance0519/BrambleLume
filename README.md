# BRAMBLELUME: Knight of the Last Lantern

A 2D pixel-art action platformer for Android (Unity URP 2D, landscape, offline, free-to-play) built by **Justine Lance S. Martin** and **Jaron R. Condes**.

> **Private Repository Notice:** This repository contains licensed Unity Asset Store packs for team collaboration only. Keep this repository **Private** and never publish third-party pack files publicly.

---

## Requirements
- **Unity Editor:** `6000.6.0f1` (with **Android Build Support**: SDK, NDK, OpenJDK, IL2CPP)
- **Git + Git LFS:** Required to download art, audio, and font binaries cleanly (`git lfs install`).

## First-Time Clone Setup (for Collaborators)
```bash
git lfs install
git clone https://github.com/Lance0519/BrambleLume.git
cd BrambleLume
git lfs pull
```
1. Open **Unity Hub** → **Add** → **Add project from disk** → select the cloned `BrambleLume` folder.
2. Open with Unity **`6000.6.0f1`** (first import rebuilds `Library/` automatically — allow a few minutes).
3. Open `Assets/Game/Scenes/Boot.unity` or `Assets/Game/Scenes/Menu.unity` and press **Play**.

## Team Collaboration Rules (Prevent Scene Merge Conflicts!)
- **Always `git pull` before opening Unity** and before editing any `.unity` scene or `.prefab`.
- **One person per scene at a time:**
  - **Martin:** `Boot`, `Menu`, `LoadingScene`, `HowToPlay`, `Settings`, `Stage_01`, `Stage_02`, `Stage_03`
  - **Jaron:** `Stage_04`, `Stage_05`, Enemy Prefabs & Animators, Audio & Credits
- **Commit small & often** on feature branches (e.g., `feature/stage4-tuning`, `fix/boss-room`) or coordinate in chat before pushing directly to `main`.
- **Never commit:** `Library/`, `Temp/`, `Builds/`, `*.apk`, `*.aab`, or Android signing keystores (`*.keystore`, `*.jks`). All are ignored via `.gitignore`.

## Key Documentation
- [BRAMBLELUME_GAME_CONCEPT.md](BRAMBLELUME_GAME_CONCEPT.md) — Single source of truth for game design
- [Docs/GAME_CONCEPT_PROPOSAL.md](Docs/GAME_CONCEPT_PROPOSAL.md) — Submission-ready concept proposal & mockups
- [Docs/asset-register.md](Docs/asset-register.md) — Licensed packs, audio sources, and attributions
- [Docs/ai-log.md](Docs/ai-log.md) — AI assistance log
- [AGENTS.md](AGENTS.md) — Development rules, editable-scene rules, and team guardrails
