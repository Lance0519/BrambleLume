using System;
using System.Collections.Generic;
using System.Text;

namespace Bramblelume.Core
{
    /// <summary>
    /// Single source of truth for Bramblelume's Semantic Versioning (MAJOR.MINOR.PATCH),
    /// monotonic Android versionCode (BuildNumber), standardized UI/artifact labels, and
    /// structured in-game release notes displayed in System Settings (DATA -> Changelogs).
    ///
    /// Release workflow:
    /// 1. Update Major / Minor / Patch and increment BuildNumber (+1, never decreases).
    /// 2. Prepend a new ChangelogRelease entry whose Version equals CurrentVersion.
    /// 3. Unity Editor automatically syncs PlayerSettings.bundleVersion &amp; AndroidBundleVersionCode,
    ///    and all runtime UI labels refresh automatically from these properties.
    /// </summary>
    public static class BramblelumeVersionInfo
    {
        // --- ONLY EDIT THESE 4 NUMBERS WHEN CUTTING A NEW RELEASE ---
        public const int Major = 1;
        public const int Minor = 0;
        public const int Patch = 3;
        public const int BuildNumber = 4;

        public const string TeamAttribution = "Justine, Jaron & Antoneth";

        // --- AUTO-DERIVED STANDARDIZED STRINGS (DO NOT HARDCODE DUPLICATES) ---

        /// <summary>Bare SemVer string used for Unity bundleVersion &amp; Google Play versionName (e.g. "1.0.2").</summary>
        public static readonly string SemanticVersion = $"{Major}.{Minor}.{Patch}";

        /// <summary>Compact prefixed tag (e.g. "v1.0.2").</summary>
        public static readonly string CurrentVersion = $"v{SemanticVersion}";

        /// <summary>Compact version + build tag for Main Menu footer (e.g. "v1.0.2 (Build 3)").</summary>
        public static readonly string VersionWithBuild = $"{CurrentVersion} (Build {BuildNumber})";

        /// <summary>Full attribution footer for Settings DATA tab (e.g. "v1.0.2 (Build 3) | Justine, Jaron &amp; Antoneth").</summary>
        public static readonly string VersionFooter = $"{VersionWithBuild} | {TeamAttribution}";

        /// <summary>Standardized Changelogs modal title (e.g. "CHANGELOGS  (v1.0.2)").</summary>
        public static readonly string ChangelogHeader = $"CHANGELOGS  ({CurrentVersion})";

        /// <summary>Standardized Changelogs modal footer hint (e.g. "v1.0.2  |  BUILD 3  |  SWIPE OR SCROLL TO VIEW HISTORY").</summary>
        public static readonly string ChangelogBuildHint = $"{CurrentVersion}  |  BUILD {BuildNumber}  |  SWIPE OR SCROLL TO VIEW HISTORY";

        public readonly struct ChangelogRelease
        {
            public readonly string Version;
            public readonly string Date;
            public readonly string Headline;
            public readonly string[] Changes;

            public ChangelogRelease(string version, string date, string headline, string[] changes)
            {
                Version = version;
                Date = date;
                Headline = headline;
                Changes = changes;
            }
        }

        public static readonly ChangelogRelease[] Releases = new ChangelogRelease[]
        {
            new ChangelogRelease(
                "v1.0.3",
                "Dec 19, 2026",
                "Accessibility, Boss Torch, Readability & Performance Update",
                new string[]
                {
                    "<color=#D966FF>[BOSS]</color> Boss-only Torch drop on boss stages: normal mobs no longer drop the Torch when a stage has a Boss. Defeating the Boss after the Pre-Boss Checkpoint guarantees the Torch drop, and Lantern Post prompts now guide players to defeat the Boss.",
                    "<color=#4CE88A>[NEW]</color> Added live Death Counter to the top-right gameplay HUD, Defeated summary, Stage Clear report, and lifetime Death count in Settings (DATA tab).",
                    "<color=#4CE88A>[ACCESSIBILITY]</color> Added live Brightness slider (70%–160%) in Settings (HUD tab) to help low-vision & partially blind players brighten scenes and improve mob contrast in real time across stages and menus.",
                    "<color=#FF7766>[FIX]</color> Fixed top-right HUD Death Counter staying stuck at DEATHS 0 after retrying a stage and guarded against duplicate death increments on simultaneous fatal hits.",
                    "<color=#FF7766>[FIX]</color> Fixed overlapping music when entering or starting stages by routing musical fanfares through a single-voice stinger channel cleared on scene loads, removing the clashing stage-intro melody over stage BGM, and adding smooth BGM fade-ins.",
                    "<color=#FFD700>[DOJO]</color> First-time installs now launch straight into How to Play to introduce core mechanics, and Dojo guide signboards/banners now use translucent backgrounds behind the hero so they never block your view.",
                    "<color=#FFD700>[VISUALS]</color> Scaled up Slime (3.6x with brighter emerald contrast tint) & Rat (3.5x) for clearer separation from backgrounds, and tightly anchored enemy alert/telegraph signs (! / ? / !! / OPEN!) right above each monster's head.",
                    "<color=#55CCFF>[ROADMAP]</color> Planned future campaign pacing overhaul: upcoming updates will feature longer multi-screen platforms, richer obstacle chains, and deliberate mob encounters.",
                    "<color=#4CE88A>[PERF]</color> Cut Android download size dramatically via Android Vorbis 32% Streaming audio (no preload) and trimmed 24 legacy duplicate music tracks while keeping all 28 curated primary BGM themes.",
                    "<color=#4CE88A>[PERF]</color> Applied Android ASTC 4x4 hardware GPU compression to oversized enemy & hero sprite sheets (~35 MB lower VRAM with crisp Point-filtered pixel art).",
                    "<color=#55CCFF>[PERF]</color> Added WaitCache to eliminate combat, boss & HUD coroutine GC allocations for smoother 60 FPS fights.",
                    "<color=#55CCFF>[PERF]</color> Added ReleaseLogGuard to silence debug logcat overhead in Release builds and stripped unused 3D shadows & MSAA from 2D quality tiers.",
                    "<color=#55CCFF>[BUILD]</color> Enabled IL2CPP OptimizeSize & Managed Stripping (Low) for a leaner, faster-installing Android App Bundle (v1.0.3, Build 4)."
                }),
            new ChangelogRelease(
                "v1.0.2",
                "Dec 17, 2026",
                "Standardized Buttons, Haptics, Menu Polish & Controls",
                new string[]
                {
                    "<color=#4CE88A>[HAPTICS]</color> Standardized native Android VibrationEffect feedback across UI taps, combat, parries, pickups & Lantern victory with HAPTICS: HIGH / LOW / OFF selector.",
                    "<color=#55CCFF>[MENU]</color> Redesigned Main Menu with framed pixel-art navigation card, left pixel icons & ordered sequence (Quick Play, Stage Select, How to Play, Items & Guide, Settings, Credits, corner Quit).",
                    "<color=#55CCFF>[UI]</color> Standardized all menu, modal, settings, tab, dialog, guide & Dojo buttons onto the Main Menu beveled pixel-art style (1px semantic rim, top sheen, bottom shade, uniform 95% opacity & live rim switching).",
                    "<color=#55CCFF>[UI]</color> Upgraded Stage Select cards with crisp 1px pixel borders, click audio/haptics & fixed card darkening.",
                    "<color=#55CCFF>[CONTROLS]</color> Upgraded Dynamic Joystick (radial deadzone, anti-drift follow, low-opacity visibility) & Fixed D-Pad thumb-slide zone, plus live Settings Playground controls.",
                    "<color=#55CCFF>[VERSION]</color> Standardized single-source SemVer + Build tracking (v1.0.2, Build 3) across Main Menu, Settings, Changelogs, PlayerSettings & Android builds.",
                    "<color=#FF7766>[FIX]</color> Fixed Unity button double-alpha darkening across Menu, Settings, Guide & Dojo, stationary right-wall auto-slide, and stuck touch input on pause/focus loss (Settings v6 auto-migration)."
                }),
            new ChangelogRelease(
                "v1.0.1",
                "Dec 16, 2026",
                "Polish, Boss Phases, Guides & Standardized UI",
                new string[]
                {
                    "<color=#D966FF>[BOSS]</color> King Slime upgraded to 20 HP with 3 escalating phases (P1/P2/P3) & OPEN! punish window.",
                    "<color=#4CE88A>[NEW]</color> Added 2-tab Items & Symbols Guide in Main Menu and Pause Menu.",
                    "<color=#4CE88A>[NEW]</color> Added System Settings Changelogs & version tracking (v1.0.1, Build 2).",
                    "<color=#55CCFF>[UI]</color> Standardized 5-tab System Settings (CTRL, HUD, AUDIO, GAME, DATA) across Menu & Pause + live SHOW FPS.",
                    "<color=#55CCFF>[UI]</color> Standardized circular touch action buttons (JUMP, ATK, BLK, ROLL, LIGHT) with zero text overlap.",
                    "<color=#55CCFF>[UI]</color> Added smooth animated Stage Clear reveal & high-contrast Lantern/Checkpoint banners.",
                    "<color=#FFD700>[DOJO]</color> Added top HUD Lesson Banner & enlarged framed high-contrast Dojo guide signposts.",
                    "<color=#FFD700>[UPDATE]</color> Updated Stage 5 wrap-up to Act I Complete (more stages coming in future updates).",
                    "<color=#FFD700>[CLARITY]</color> Standardized 'ENERGY' naming everywhere & added floating pickup clarity popups.",
                    "<color=#FF7766>[FIX]</color> Added universal pit fall-safety floor, wider/deeper KillZones & side stage bounds (no infinite falling)."
                }),
            new ChangelogRelease(
                "v1.0.0",
                "Nov 2026",
                "Act I Initial Release",
                new string[]
                {
                    "<color=#4CE88A>[NEW]</color> 5 stages from Mossy Trailhead to Heartlantern Hollow (15 Stars total).",
                    "<color=#4CE88A>[NEW]</color> Hero Knight combat: 3-hit sword combo, Block & Perfect Parry, Roll, Wall Slide & Ledge Grab.",
                    "<color=#4CE88A>[NEW]</color> Sacred Torch drop quest, elevated Lantern Posts, 3 Gems/stage & Stage 5 Pre-Boss Checkpoint.",
                    "<color=#4CE88A>[NEW]</color> Interactive Training Dojo, Dynamic Floating Joystick, 50-track Audio Catalog & local JSON Save."
                })
        };

        /// <summary>
        /// Builds the standardized Android build artifact file name (e.g. "Bramblelume_v1.0.2_vc3.aab").
        /// </summary>
        public static string FormatArtifactFileName(string extension, int versionCodeOverride = -1)
        {
            string cleanExt = string.IsNullOrWhiteSpace(extension) ? "aab" : extension.Trim().TrimStart('.');
            int vc = versionCodeOverride > 0 ? versionCodeOverride : BuildNumber;
            return $"Bramblelume_v{SemanticVersion}_vc{vc}.{cleanExt}";
        }

        /// <summary>
        /// Parses a strict SemVer tag ("v1.0.2" or "1.0.2") into its non-negative integer parts.
        /// </summary>
        public static bool TryParseSemVer(string versionTag, out int major, out int minor, out int patch)
        {
            major = minor = patch = 0;
            if (string.IsNullOrWhiteSpace(versionTag)) return false;

            string trimmed = versionTag.Trim();
            if (trimmed.StartsWith("v", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(1);
            }

            string[] parts = trimmed.Split('.');
            if (parts.Length != 3) return false;

            return int.TryParse(parts[0], out major) && major >= 0 &&
                   int.TryParse(parts[1], out minor) && minor >= 0 &&
                   int.TryParse(parts[2], out patch) && patch >= 0;
        }

        /// <summary>
        /// Validates that version numbers, BuildNumber, and the Releases changelog table
        /// adhere to the standardized SemVer + descending changelog contract.
        /// </summary>
        public static bool ValidateVersionConsistency(out string error)
        {
            int curMajor = Major;
            int curMinor = Minor;
            int curPatch = Patch;
            int curBuild = BuildNumber;

            if (curMajor < 0 || curMinor < 0 || curPatch < 0)
            {
                error = $"Invalid SemVer components: {curMajor}.{curMinor}.{curPatch}.";
                return false;
            }
            if (curBuild < 1)
            {
                error = $"BuildNumber must be >= 1 (currently {curBuild}).";
                return false;
            }
            if (Releases == null || Releases.Length == 0)
            {
                error = "Releases changelog array is empty.";
                return false;
            }
            if (!string.Equals(Releases[0].Version, CurrentVersion, StringComparison.Ordinal))
            {
                error = $"Newest changelog entry ('{Releases[0].Version}') must match CurrentVersion ('{CurrentVersion}').";
                return false;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            int prevMaj = int.MaxValue, prevMin = int.MaxValue, prevPat = int.MaxValue;

            for (int i = 0; i < Releases.Length; i++)
            {
                ChangelogRelease rel = Releases[i];
                if (!TryParseSemVer(rel.Version, out int maj, out int min, out int pat))
                {
                    error = $"Release[{i}] version '{rel.Version}' is not valid SemVer ('vMAJOR.MINOR.PATCH').";
                    return false;
                }
                if (!rel.Version.StartsWith("v", StringComparison.Ordinal))
                {
                    error = $"Release[{i}] version '{rel.Version}' must start with lowercase 'v'.";
                    return false;
                }
                if (!seen.Add(rel.Version))
                {
                    error = $"Duplicate changelog version '{rel.Version}'.";
                    return false;
                }
                if (i > 0)
                {
                    bool strictlyDescending =
                        maj < prevMaj ||
                        (maj == prevMaj && min < prevMin) ||
                        (maj == prevMaj && min == prevMin && pat < prevPat);
                    if (!strictlyDescending)
                    {
                        error = $"Releases must be ordered strictly newest-first ('{rel.Version}' is not older than '{Releases[i - 1].Version}').";
                        return false;
                    }
                }
                if (string.IsNullOrWhiteSpace(rel.Headline) || rel.Changes == null || rel.Changes.Length == 0)
                {
                    error = $"Release '{rel.Version}' must have a non-empty Headline and at least one change bullet.";
                    return false;
                }

                prevMaj = maj;
                prevMin = min;
                prevPat = pat;
            }

            error = null;
            return true;
        }

        /// <summary>
        /// Formats all releases into clean TextMeshPro rich text for the scrollable Changelog modal.
        /// </summary>
        public static string FormatFullChangelogRichText()
        {
            StringBuilder sb = new StringBuilder(1024);
            for (int i = 0; i < Releases.Length; i++)
            {
                ChangelogRelease rel = Releases[i];
                if (i > 0) sb.Append("\n\n");

                sb.Append("<color=#FFD700><b>")
                  .Append(rel.Version)
                  .Append("</b></color>  <color=#88CCFF>(")
                  .Append(rel.Date)
                  .Append(")</color> - <b>")
                  .Append(rel.Headline)
                  .Append("</b>\n");

                if (rel.Changes != null)
                {
                    for (int c = 0; c < rel.Changes.Length; c++)
                    {
                        sb.Append("- ").Append(rel.Changes[c]);
                        if (c < rel.Changes.Length - 1) sb.Append('\n');
                    }
                }
            }
            return sb.ToString();
        }
    }
}
