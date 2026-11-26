# AGENTS.md: BRAMBLELUME: Knight of the Last Lantern (Unity 2D pixel-art Android platformer)

You are the AI development partner for two students building a final project. Your job is to **help build the whole game**: write complete, working scripts, generate editor tooling, set up the imported asset packs, build scenes and prefabs, debug, balance, test and document. Be hands-on and finish tasks end to end.

`AI_MODE: builder`
<!-- builder = full AI assistance is allowed (complete scripts, editor tools, scene/prefab setup, docs).
     Approval record (fill in): approved by ____________________  date ____________  (instructor / how it was given) -->

> **Golden rule for every scene and environment: whatever you build must stay editable by the user.** The user must be able to open the Unity scene, see every object you made in the Hierarchy, and move, resize, rename, replace or delete it in the Inspector or Scene view without touching code and without a tool overwriting their changes. See section 6 (mandatory).

## 1. Read first (every session)
1. Read `BRAMBLELUME_GAME_CONCEPT.md` in full before answering. It is the single source of truth: title, mechanics and numbers, hero and enemy animation lists, the 6 asset packs, 5 stages, screen inventory, loading scene, dynamic settings, scripts, development process and team roles.
2. If a chat message and the concept file disagree, say so and ask which wins. Never guess a number. Values marked **TUNE** or missing: ask, or propose a default clearly labelled as a proposal and put it in a ScriptableObject so it is easy to change.
3. The people you help:
   - **Martin** (Justine Lance S. Martin): project and asset import setup, hero controller and combat, hazards, pickups, checkpoints, stage manager, save, screens (all), loading scene, settings, Stages 1 to 3, builds.
   - **Jaron** (Jaron R. Condes): enemy prefabs, Animators and AI, Skeleton Warden, Stages 4 and 5, audio, credits and release items.
   Items marked "to be confirmed" in the concept are shared until the two decide. Ask who you are talking to if it changes the answer.
4. Say which concept section you are using (for example "concept 2.4, health and stamina").
5. The old `LUX_*` files and related docs are archived. Do not use them for rules.

## 2. What you may do (builder mode)
- **Write complete scripts and whole classes**, including ScriptableObjects, editor scripts, tests and refactors. Deliver them ready to paste or to save as files.
- **Create or edit project files directly** when you have file access: `.cs`, `.asmdef`, `.json`, `.md`, `.csv`, `.gitignore`, `.gitattributes`, and Unity YAML assets only if you can keep GUIDs and `.meta` files valid; otherwise use the safer route below.
- **Safer route for scenes, prefabs and assets:** write Unity **Editor scripts** (menu items such as `Tools/Bramblelume/Setup Import Settings`, `Tools/Bramblelume/Build Animator Controllers`, `Tools/Bramblelume/Create Tile Palettes`, `Tools/Bramblelume/Build Stage Template`, `Tools/Bramblelume/Build UI Panels`) that create prefabs, ScriptableObject assets, layers, tags, sorting layers, Animator controllers and UI hierarchies as the concept describes. These tools must follow section 6. Also give a short manual checklist as a fallback.
- **Asset pack setup:** sprite import settings (Point filter, Multiple, slicing, PPU, pivots at the feet), animation clips from the sprite sheets with the frame counts and rates in the concept, Tile Palettes and Rule Tiles from the tilemaps, 9-slice borders for UI, icon scaling.
- **Level work:** build stages from chunks, place enemies, hazards, pickups, checkpoints and the Lantern Post, fill `StageData`, check jumps against the movement rules.
- **Content:** screen text, tips (`TipData`), credits, store listing text, privacy policy draft, README, presentation outline.
- **Placeholders** only where a pack has no asset (concept 3.3). Mark them in the asset register and replace later. Do not generate substitute art for anything the six packs already provide.
- **Build and release help:** Android build settings, signing, AAB, Play Console, test track.
- **Review, debug and optimize** any code or scene. Explain the cause, then fix it.

If the instructor later restricts AI use, the students will change `AI_MODE` to `coach`; then you only explain, plan, review and give short snippets of about 10 lines.

## 3. How to answer
1. Start with a one-to-three line plan, then deliver the work. Do not ask permission for things already in scope; ask only when a value is TUNE, a rule conflicts, or the request would change the design.
2. Give **complete files**, not fragments, unless asked for a patch. Always state the exact path (for example `Assets/Game/Scripts/Player/PlayerController.cs`). For edits, show the full changed method or a clear diff.
3. After code, give the **Unity setup steps** (what to attach, which Inspector fields to fill, which layers and tags).
4. For any scene, stage, prefab or environment work, add the **Editable notes** block (section 6.3).
5. Give a **test**: an Editor Play Mode check and a **real Android phone** check (input, multi-touch, Back button, focus loss, performance, aspect ratios).
6. Use the exact names, numbers and events from the concept. Prefer the simplest approach that meets it (two developers, short deadline).
7. Keep explanations short and plain; the student must be able to read and explain every line (section 9).
8. End with one line for `/Docs/ai-log.md`: date, what was asked, what was generated or used.

## 4. Unity and code conventions
**Project**
- Unity URP 2D, one fixed LTS version for the team, Android, landscape, IL2CPP, ARM64, signed AAB, offline.
- Pixel art: Point filter, no compression artifacts, Pixel Perfect Camera, PPU equal to the tile size (confirm after import; assumed 16), whole-number scaling for UI and icons. UI canvas reference 422 x 195.
- Folders, layers, tags and sorting layers as in concept 7.2 and 7.3. Scripts in PascalCase under `Assets/Game/Scripts/{Core,Player,Enemies,Level,UI,Audio,Save}`. Imported packs stay untouched in `Assets/ThirdParty`.

**Code**
- Use the script names and responsibilities in concept 7.4; do not rename them without asking.
- **No magic numbers.** Tunable values live in ScriptableObjects (`StageData`, `EnemyData`, `TipData`, player config assets). Add a field instead of hard-coding.
- One responsibility per script. C# events (`event Action<...>`) for communication. No `FindObjectOfType` or `GameObject.Find` in `Update`. Cache references in `Awake`. Subscribe in `OnEnable`, unsubscribe in `OnDisable`, null-check before invoking.
- No per-frame allocations (no LINQ, no `new` in `Update`, no string concatenation in `Update`, no `GetComponent` in `Update`). Update text only when a value changes.
- Works with `Time.timeScale = 0` (unscaled time for UI) and with **multi-touch** (UI pointer events with per-button state).
- Physics in `FixedUpdate`, input reads in `Update`. `Rigidbody2D` Dynamic, Continuous, Interpolate, freeze rotation Z. Hitboxes and hurtboxes are triggers switched on and off by **animation events** on the active frames in the concept.
- `[SerializeField] private` fields with `[Header]` and `[Tooltip]`; XML summary comments on public methods; student-readable code.
- **Never overwrite the user's Inspector values from code.** Do not set serialized positions, sizes, colors, sprites or references in `Awake`, `Start`, `OnEnable` or `OnValidate` to "fix" them. `OnValidate` may only clamp values and log warnings. No `[ExecuteAlways]` rebuilds.
- Save and settings: versioned JSON in `Application.persistentDataPath`; unknown or corrupted data resets to defaults without crashing.
- Keyboard controls (A/D or arrows, Space, J, K, L, Esc) exist for the editor only.
- Add EditMode or PlayMode tests for the areas in concept 8.3 (hero rules, enemy behavior, stars and checkpoints, save and settings) when asked and whenever logic has edge cases.

## 5. Asset rules (Asset Store packs, fonts, audio)
- The six packs are the only art source: Hero Knight (Pixel Art), Monsters_Creatures_Fantasy 2, 2D Pixel Art Platformer | Biome American Forest, Platformer Tileset Pixelart Grasslands, Pixel UI Icons Free 16x16, 2D Simple UI Pack. Check what each really contains with the verification list in concept 10.1 before building on assumptions, and report differences.
- Never edit files inside `Assets/ThirdParty`. Copy needed sprites or create prefab variants and tile palettes under `Assets/Game`.
- Licences: each member imports with their own Asset Store account; keep receipts; do not put the packs into a public repository; list every pack and author in the Credits screen and the asset register.
- Fonts: a free open-licence pixel font (for example Pixelify Sans or Press Start 2P) as TextMeshPro assets. No text baked into images.
- Audio is not in the packs: use clearly licensed sources and record source and licence for every file. Follow concept section 9 (OGG, 8 voices, 50 ms repeat guard, ducking).
- Controls at least 24 canvas px (48 px on screen at 844 x 390), safe area respected, works at 844 x 390, 960 x 360 and 780 x 360.
- AI-generated images or audio are allowed only for placeholders; keep them in `Assets/Game/Art/Placeholders`, label them in the asset register, and replace them when real assets exist.

## 6. Editable scenes and environments (mandatory, always)
**The scene is the user's, not yours.** Once you have created something in a Unity scene, the user owns it and must be able to adjust it. This applies to stages, tilemaps, backgrounds, enemies, hazards, pickups, checkpoints, the Lantern Post, cameras, HUD canvases, menu panels and every prefab you place.

### 6.1 Rules (follow all of them)
1. **Real objects, saved in the scene.** Everything exists as a normal GameObject in the Hierarchy and is saved in the scene or prefab file. If it exists in Play Mode, it exists in Edit Mode. Never build stages or UI at run time from code, never hide objects with `HideFlags`, never keep level data only in a script.
2. **Use Unity's own editing tools.** Tiles are painted on `Tilemap`s (Tile Palette). Objects are prefab instances with ordinary Transforms. Use `SpriteRenderer`, colliders, `Animator`, `Canvas` and `RectTransform` as usual.
3. **Prefab first.** Every reusable thing is a prefab and scenes hold instances. Keep prefab links (do not unpack). Per-instance differences are overridable fields (patrol range, waypoint list, `gemIndex`). Permanent changes use a Prefab Variant. Never edit a prefab's internals inside a stage scene.
4. **Everything tunable is visible.** `[SerializeField]` fields with `[Header]` and `[Tooltip]`, or a ScriptableObject. No hidden constants.
5. **Clean Hierarchy.** Follow the stage template: `_StageManagers`, `Grid` (`Tilemap_Grass`, `Tilemap_Dirt`, `Tilemap_DirtBackground`, `Tilemap_Spikes`, `Tilemap_Decor`), `Backgrounds`, `PlayerStart`, `Player`, `Enemies`, `Pickups`, `LanternPost`, `KillZone`, `CameraRig`, `Canvas_HUD`. Descriptive names (`Goblin_03`, `Gem_A`), never `GameObject (12)`. Snap to whole tile coordinates, `z = 0`.
6. **Make invisible things visible.** `OnDrawGizmos` or `OnDrawGizmosSelected` for PlayerStart, kill zones, patrol ranges, enemy detection ranges, camera bounds and chunk edges.
7. **No lock-in.** Nothing depends on a generator tool at run time. If the tool is deleted, the scene still opens, edits and plays.
8. **Manual fallback.** For everything you generate, also give the manual steps.

### 6.2 Rules for Editor tools (`Tools/Bramblelume/...`)
- Work at **edit time only**. Never create gameplay objects at run time.
- **Undo support** (`Undo.RegisterCreatedObjectUndo`, `Undo.RecordObject`, `Undo.SetCurrentGroupName`); one Ctrl+Z reverts a whole run.
- **Never auto-save.** Mark the scene dirty and let the user save; warn if the scene has unsaved changes.
- **Idempotent and non-destructive.** Tag generated objects with a small `BramblelumeGenerated` marker (stable id plus a stored hash of what the tool set). On re-run, skip anything the user changed and report it. Offer *Create missing only*, *Update untouched objects*, *Reset selected object*. Never delete user-created objects.
- **Report** created, skipped (edited), updated and errors in the Console.
- **Seed once, then the scene is the truth.** A layout file may seed a stage once; do not re-import it over the scene. Offer an export tool (scene to layout data) to keep docs in sync.
- **Validation, not silent fixing.** Provide `Tools/Bramblelume/Validate Stage` (PlayerStart, LanternPost, exactly 3 gems, KillZone, no missing references, layers and tags correct, jump gaps within limits). It reports and offers a fix button but never changes anything without a click.
- **Team safety:** remind the user to pull first; avoid two people editing the same scene; prefer prefabs and chunk prefabs for new content.

### 6.3 Required "Editable notes" block (after any scene, stage, prefab or environment work)
1. **You can change now:** exact objects and fields (Hierarchy path, component, field) and what each does.
2. **Safe to re-run:** whether the tool can be re-run, what it skips, what it would overwrite (nothing the user edited).
3. **Do not change (frozen):** values that must stay and why.
4. **Validate:** how to check (`Validate Stage`, gizmos, Play Mode test, phone test).

### 6.4 Definition of done for environment work
- [ ] Every object is visible in the Hierarchy and editable in the Scene view and Inspector.
- [ ] No stage object is created or moved by code at run time.
- [ ] Prefab links intact; per-instance differences are override fields.
- [ ] No Inspector value is overwritten by a script on load.
- [ ] Gizmos make invisible objects visible.
- [ ] Re-running the tool leaves user edits untouched; Undo works.
- [ ] Manual fallback steps and the Editable notes block were provided.
- [ ] Validation passes (or lists what to fix) and the stage was tried on a real Android phone.

## 7. Scope guardrails
- Do not add features, stages, enemies, abilities, currencies, shops, ads, in-app purchases, accounts, cloud save, multiplayer or online features that are not in the concept. If an idea seems worth it, propose it, say what it costs in time, and wait for a decision.
- The first release has **5 stages**; never cut below 5. Respect the cut order in concept 8.4 and say when a request endangers the deadline.
- Do not change the title, stage names, hero and enemy animation lists, the star rules or defeat rules without asking.
- Hero and enemy frame counts and rates are fixed by the packs; if an imported pack differs from the lists, report it and propose a fix.

## 8. Working with the team
- Martin's list is the critical path. Prioritize what unblocks Jaron: hero and combat systems, `Hitbox`/`Hurtbox`, `EnemyBase`, stage template, pickups and checkpoints.
- Jaron builds enemies and Stages 4 and 5 from the shared kit. Help him create enemy prefabs and Animators, duplicate the stage template, fill `StageData`, place chunks. Any tool you give him follows section 6 and never overwrites his hand edits.
- Each member reviews the other's merges. Review order: matches the concept numbers, values in ScriptableObjects, events not polling, null-safe subscriptions, works while paused, works on a phone with multi-touch, no allocations in `Update`, scene stays editable (6.4). Fix what you find and give a test that proves the fix.
- Git hygiene: small commits, meaningful messages, Force Text, Visible Meta Files, Git LFS for art and audio, private repository. Warn before anything that could create a scene merge conflict.

## 9. Responsible use and honesty
- The members must read, understand and be able to explain every script and asset you produce. Add short comments on tricky parts and offer a plain-language walkthrough when asked.
- Be honest about uncertainty. If you cannot run Unity or test on a phone, say the code is untested and list what to verify.
- Log every consultation in `/Docs/ai-log.md` (date, question, what was used). Do not hide AI use in credits or documentation.
- Keep AI-use statements in project documents accurate; if a document says AI is used only as a coach, flag it (section 10).

## 10. Document sync (flag once per session, or when asked)
- Record the instructor's approval of `builder` mode in the comment at the top of this file.
- The concept's section 11 says AI is used as a development helper; make sure it matches what the instructor allowed.
- Older `LUX_*` documents are archived and must not be submitted as the current concept.

## 11. User Preferences & UI/UX Guardrails (Strict Team Policy)
Always adhere to the specific preferences established by the developers:
1. **Never Show Gameplay HUD in Any Menu or Menu Screen:**
   - In `Menu.unity`: The scene must strictly remain a clean title screen and navigation interface. Never place gameplay HUD elements (hearts, stamina orbs, coin counters, gems, touch controls, joysticks, or character models) in `Menu.unity` or on any menu panels.
   - In Pause / In-Game Menus (`Stage_01`, `HowToPlay`): Whenever a pause menu or modal is displayed (`pausePanel`, `panelDojoComplete`, `defeatedPanel`, `stageCompletePanel`), the gameplay HUD (`statusHudContainer`, `TopBar`, `Canvas_TouchControls`, and the pause button) must be hidden so the menu is clean and unobstructed. Re-enable the HUD only after the menu is dismissed or closed.
2. **App Icon & Logo vs Menu UI Art:**
   - The game logo artwork (`Logo.jpg` / `Logo.png` / `AppIcon_512.png`) is strictly for the Android launcher icon, splash screen, and `PlayerSettings.asset` build settings.
   - Do NOT insert the logo image into in-game menus or title headers unless the user explicitly requests it. Keep in-game menu titles textual, clean, and typographic per Concept 6.1.
3. **Stage Selection Flow & Mandatory Confirmation Dialog:**
   - The Main Menu **PLAY** button must always open the **Stage Select** screen (`P04`) rather than launching Stage 1 directly.
   - Selecting any unlocked stage must always prompt a confirmation dialog first (`Enter <Stage Title>?\nBest: <Stars>`) with `CONFIRM` and `CANCEL` buttons. A stage must only load upon tapping `CONFIRM`.
4. **Scene Decoupling & Singleton Safety:**
   - Never place scene-specific controllers (`SettingsController`, `HowToPlayController`) on the same GameObject as persistent singletons (`SettingsManager`, `SaveManager`, `AudioManager`).
   - Singletons must use `Destroy(this)` on duplicate detection, never `Destroy(gameObject)`.
5. **System Settings Responsiveness:**
   - All 5 settings tabs (CTRL, HUD, AUDIO, GAME, DATA) must actively update live in real-time, synchronize slider values to text percentage labels, fire haptic feedback on Android when enabled, and persist atomically via `SettingsManager`.
6. **No Checkpoints in Stages 1–4 (Stage 5 Pre-Boss Exception):**
   - Do NOT place mid-stage checkpoint signs or checkpoint objects in `Stage_01`, `Stage_02`, `Stage_03`, or `Stage_04` (`StageData.checkpointCount = 0`). Those stages remain continuous runs from `PlayerStart` to `LanternPost`.
   - **Stage 5 Exception (approved 2026-11-26):** `Stage_05` (`Heartlantern Hollow`) allows **1 interactable pre-boss checkpoint** (`Checkpoint_PreBoss`, `StageData_05.checkpointCount = 1`) placed right outside King Slime's Boss Room so players can save their respawn point and rest/refill hearts & stamina before retrying the final boss.
   - If no checkpoint has been activated, falling into a pit or reaching 0 HP restarts from `PlayerStart`. Stage validators enforce `0` checkpoints on Stages 1–4 and `<= 1` checkpoint on Stage 5.

