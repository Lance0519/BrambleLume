#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bramblelume.Audio;
using UnityEditor;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Configures mobile-optimized AudioImporter settings across all 4 imported audio packs
    /// (OGG Vorbis compression, Streaming BGM, Mono Decompressed SFX per Concept Section 9)
    /// and populates Assets/Resources/Audio/BramblelumeAudioCatalog.asset.
    /// </summary>
    public static class BramblelumeAudioSetup
    {
        public const string CatalogAssetPath = "Assets/Resources/Audio/BramblelumeAudioCatalog.asset";

        private const string ActionRpgMusicRoot = "Assets/Action RPG Music 1.6";
        private const string FootstepGrassDir = "Assets/Footstep(Snow and Grass)/Stepssingle sound/grass";
        private const string FootstepSnowDir = "Assets/Footstep(Snow and Grass)/Stepssingle sound/snow";
        private const string SwordPackRoot = "Assets/SwordSoundPack";
        private const string HealthPackRoot = "Assets/HealthAndDamageSystemSFX";
        private const string CollectablesPackRoot = "Assets/Collectables Sound Pack/Collectables Sound Effects Pack";

        private static readonly (string id, string displayName, string category, float scale)[] CuratedMainTracks =
        {
            ("BGM00hero", "Last Lantern (Hero Theme)", "Heroic", 0.85f),
            ("BGM01hero", "Heroic Determination", "Heroic", 0.85f),
            ("BGM02evil", "Shadow of Bramblelume", "Dark", 0.85f),
            ("BGM03prairie", "Mossy Trailhead (Prairie)", "Nature", 0.85f),
            ("BGM04town0", "Sanctuary Hearth (Town 0)", "Town", 0.82f),
            ("BGM04Town1", "Sunrise Hamlet (Town 1)", "Town", 0.82f),
            ("BGM04town2", "Lantern Village (Town 2)", "Town", 0.82f),
            ("BGM04town3", "Wandering Minstrel (Town 3)", "Town", 0.82f),
            ("BGM04town4", "Amber Market (Town 4)", "Town", 0.82f),
            ("BGM04towngypsy5", "Caravan Waltz (Town 5)", "Town", 0.82f),
            ("BGM05castle1", "Stone Bastion (Castle)", "Citadel", 0.85f),
            ("BGM06adventure1", "Goblin Meadow (Adventure)", "Adventure", 0.85f),
            ("BGM07battle1", "Hollow Clash (Battle 1)", "Combat", 0.88f),
            ("BGM07battle2", "Skirmish at Dusk (Battle 2)", "Combat", 0.88f),
            ("BGM07battle3", "Steel & Briars (Battle 3)", "Combat", 0.88f),
            ("BGM07battle4", "Vanguard March (Battle 4)", "Combat", 0.88f),
            ("BGM08boss1", "Sovereign Arena (Boss 1)", "Boss", 0.90f),
            ("BGM08boss2", "Abyssal Titan (Boss 2)", "Boss", 0.90f),
            ("BGM09credits", "Lantern Bearer (Credits)", "Credits", 0.85f),
            ("BGM10desert1", "Sunbaked Dunes (Desert)", "World", 0.85f),
            ("BGM11bazaar", "Spice Bazaar", "Town", 0.82f),
            ("BGM12dungeon1", "Crypt Echoes (Dungeon 1)", "Cavern", 0.85f),
            ("BGM13dungeon2", "Rootbone Cavern (Dungeon 2)", "Cavern", 0.85f),
            ("BGM14chase", "Urgent Pursuit (Chase)", "Combat", 0.88f),
            ("BGM15shrine", "Hollow Canopy (Shrine)", "Mystic", 0.85f),
            ("BGM16jungle", "Emerald Thicket (Jungle)", "Nature", 0.85f),
            ("BGM18bar1", "Fireside Tavern (Inn)", "Town", 0.82f),
            ("BGM18potionstore", "Alchemist Atelier (Shop)", "Town", 0.82f)
        };

        [MenuItem("Tools/Bramblelume/Setup Audio Catalog & Import Settings", false, 54)]
        public static void BuildAudioCatalogAndConfigureImports()
        {
            ConfigureAllAudioImports();

            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Audio");

            BramblelumeAudioCatalog catalog = AssetDatabase.LoadAssetAtPath<BramblelumeAudioCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BramblelumeAudioCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            PopulateMusicTracks(catalog);
            PopulateSfxClips(catalog);

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#7FFFD4>[BramblelumeAudioSetup] Audio Catalog ready at '{CatalogAssetPath}' with {catalog.musicTracks.Count} music tracks!</color>");
        }

        private static void ConfigureAllAudioImports()
        {
            try
            {
                AssetDatabase.StartAssetEditing();

                // 1. Action RPG Music: Streaming Vorbis Stereo for looping BGM (Android 32% + OptimizeSampleRate + no preload);
                // CompressedInMemory Vorbis Stereo for MS*NL stingers (v1.0.3 slim build optimization)
                ConfigureFolderAudio(ActionRpgMusicRoot, "*.wav", path =>
                {
                    string fileName = Path.GetFileNameWithoutExtension(path);
                    bool isNonLooping = fileName.EndsWith("NL", StringComparison.OrdinalIgnoreCase);
                    return (
                        forceMono: false,
                        loadType: isNonLooping ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming,
                        desktopQuality: isNonLooping ? 0.70f : 0.65f,
                        androidQuality: isNonLooping ? 0.45f : 0.32f,
                        preloadAudioData: false
                    );
                });

                // 2. Footsteps (single clips): Mono + DecompressOnLoad per Concept 9
                ConfigureFolderAudio(FootstepGrassDir, "*.wav", _ => (true, AudioClipLoadType.DecompressOnLoad, 0.75f, 0.45f, true));
                ConfigureFolderAudio(FootstepSnowDir, "*.wav", _ => (true, AudioClipLoadType.DecompressOnLoad, 0.75f, 0.45f, true));

                // 3. SwordSoundPack: Mono + DecompressOnLoad
                ConfigureFolderAudio(SwordPackRoot, "*.wav", _ => (true, AudioClipLoadType.DecompressOnLoad, 0.75f, 0.45f, true));

                // 4. Health & Damage System SFX: Mono; long Death stingers CompressedInMemory, short cues DecompressOnLoad
                ConfigureFolderAudio(HealthPackRoot, "*.wav", path =>
                {
                    bool isLongCue = path.IndexOf("/Death/", StringComparison.OrdinalIgnoreCase) >= 0;
                    return (true, isLongCue ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, 0.75f, 0.45f, !isLongCue);
                });

                // 5. Collectables Sound Pack: Mono + DecompressOnLoad per Concept 9
                ConfigureFolderAudio(CollectablesPackRoot, "*.wav", _ => (true, AudioClipLoadType.DecompressOnLoad, 0.75f, 0.45f, true));
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }

        private static void ConfigureFolderAudio(
            string folder,
            string pattern,
            Func<string, (bool forceMono, AudioClipLoadType loadType, float desktopQuality, float androidQuality, bool preloadAudioData)> selector)
        {
            if (!Directory.Exists(folder)) return;

            string[] files = Directory.GetFiles(folder, pattern, SearchOption.AllDirectories);
            foreach (string rawPath in files)
            {
                string assetPath = rawPath.Replace('\\', '/');
                AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
                if (importer == null) continue;

                var (forceMono, loadType, desktopQuality, androidQuality, preloadAudioData) = selector(assetPath);
                AudioImporterSampleSettings defaultSettings = importer.defaultSampleSettings;
                bool changed = false;

                if (importer.forceToMono != forceMono)
                {
                    importer.forceToMono = forceMono;
                    changed = true;
                }

                if (defaultSettings.loadType != loadType ||
                    defaultSettings.compressionFormat != AudioCompressionFormat.Vorbis ||
                    Mathf.Abs(defaultSettings.quality - desktopQuality) > 0.01f ||
                    defaultSettings.preloadAudioData != preloadAudioData)
                {
                    defaultSettings.loadType = loadType;
                    defaultSettings.compressionFormat = AudioCompressionFormat.Vorbis;
                    defaultSettings.quality = desktopQuality;
                    defaultSettings.preloadAudioData = preloadAudioData;
                    importer.defaultSampleSettings = defaultSettings;
                    changed = true;
                }

                // Android-specific slim Vorbis + OptimizeSampleRate override (keeps original .wav untouched!)
                AudioImporterSampleSettings androidSettings = importer.ContainsSampleSettingsOverride("Android")
                    ? importer.GetOverrideSampleSettings("Android")
                    : defaultSettings;

                bool androidChanged =
                    !importer.ContainsSampleSettingsOverride("Android") ||
                    androidSettings.loadType != loadType ||
                    androidSettings.compressionFormat != AudioCompressionFormat.Vorbis ||
                    Mathf.Abs(androidSettings.quality - androidQuality) > 0.01f ||
                    androidSettings.sampleRateSetting != AudioSampleRateSetting.OptimizeSampleRate ||
                    androidSettings.preloadAudioData != preloadAudioData;

                if (androidChanged)
                {
                    androidSettings.loadType = loadType;
                    androidSettings.compressionFormat = AudioCompressionFormat.Vorbis;
                    androidSettings.quality = androidQuality;
                    androidSettings.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
                    androidSettings.preloadAudioData = preloadAudioData;
                    importer.SetOverrideSampleSettings("Android", androidSettings);
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private static void PopulateMusicTracks(BramblelumeAudioCatalog catalog)
        {
            catalog.musicTracks = new List<BramblelumeAudioCatalog.MusicTrackEntry>();
            var addedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Curated main looping tracks (fix capitalization for Boss 2 too)
            for (int i = 0; i < CuratedMainTracks.Length; i++)
            {
                var (id, display, category, scale) = CuratedMainTracks[i];
                if (id == "BGM08boss2") display = "Abyssal Titan (Boss 2)";

                AudioClip clip = FindClipByStem(ActionRpgMusicRoot, id);
                if (clip != null && addedIds.Add(id))
                {
                    catalog.musicTracks.Add(new BramblelumeAudioCatalog.MusicTrackEntry
                    {
                        trackId = id,
                        displayName = display,
                        category = category,
                        clip = clip,
                        volumeScale = scale
                    });
                }
            }

            // 2. v1.0.3 Slim Build (Option B): Exclude legacy Outdated tracks/OLDBGM* duplicates (~35-40 MB saved).
            // All 28 curated primary Action RPG Music 1.6 tracks remain selectable in Settings Jukebox,
            // and AudioManager automatically falls back to Auto (Stage Theme) if an old save references a removed OLDBGM ID.

            // Keep Concept/Stage auto defaults verified
            catalog.menuTrackId = "BGM00hero";
            catalog.creditsTrackId = "BGM09credits";
            catalog.howToPlayTrackId = "BGM04town0";
            catalog.stage1TrackId = "BGM03prairie";
            catalog.stage2TrackId = "BGM06adventure1";
            catalog.stage3TrackId = "BGM15shrine";
            catalog.stage4TrackId = "BGM13dungeon2";
            catalog.stage5TrackId = "BGM07battle1";
            catalog.stage5BossTrackId = "BGM08boss1";
        }

        private static void PopulateSfxClips(BramblelumeAudioCatalog catalog)
        {
            AudioClip[] grassClips = LoadSortedClips(FootstepGrassDir);
            AudioClip[] snowClips = LoadSortedClips(FootstepSnowDir);
            AudioClip[] swordClips = LoadSortedClips(SwordPackRoot);

            AudioClip[] dmgLight = LoadSortedClips($"{HealthPackRoot}/Damage/Light");
            AudioClip[] dmgMedHits = LoadSortedClips($"{HealthPackRoot}/Damage/Medium/Hits");
            AudioClip[] dmgMedKick = LoadSortedClips($"{HealthPackRoot}/Damage/Medium/Kick");
            AudioClip[] deathCues = LoadSortedClips($"{HealthPackRoot}/Death");
            AudioClip[] healRisers = LoadSortedClips($"{HealthPackRoot}/Healing/Riser");
            AudioClip[] healSynth = LoadSortedClips($"{HealthPackRoot}/Healing/Synthetic");
            AudioClip[] lowerFalling = LoadSortedClips($"{HealthPackRoot}/HealthLowering/Falling");
            AudioClip[] lowerSynth = LoadSortedClips($"{HealthPackRoot}/HealthLowering/Synthetic");
            AudioClip[] lowerTone = LoadSortedClips($"{HealthPackRoot}/HealthLowering/Tone");
            AudioClip[] heartbeats = LoadSortedClips($"{HealthPackRoot}/Heartbeat");

            // Footsteps & landings
            catalog.grassFootsteps = Slice(grassClips, 0, 16);
            catalog.stoneCavernFootsteps = Slice(snowClips, 0, 16);
            catalog.landThuds = Slice(snowClips, 16, 6);

            // Sword & Guard Combat (SWORD_01..28)
            catalog.swordSwingCombo1 = CombineSlices(Slice(swordClips, 0, 5), Slice(swordClips, 8, 1));
            catalog.swordSwingCombo2 = CombineSlices(Slice(swordClips, 5, 3), Slice(swordClips, 9, 3));
            catalog.swordSwingCombo3 = Slice(swordClips, 12, 5);
            catalog.blockStartClanks = Slice(swordClips, 17, 3);
            catalog.blockSuccessClangs = Slice(swordClips, 20, 3);
            catalog.perfectBlockParries = Slice(swordClips, 23, 2);
            catalog.guardBreaks = Slice(swordClips, 25, 1);
            catalog.enemyShieldBlocks = Slice(swordClips, 20, 3);
            catalog.enemyAttackSwings = CombineSlices(Slice(swordClips, 26, 2), Slice(swordClips, 3, 1), Slice(swordClips, 9, 1));

            // Health, Damage & Vitals
            catalog.meleeImpactHits = Slice(dmgMedHits, 0, 8);
            catalog.playerHurtHits = Slice(dmgLight, 0, 8);
            catalog.playerHeavyDamage = dmgMedKick;
            catalog.enemyHurtHits = Slice(dmgMedHits, 8, Math.Max(1, dmgMedHits.Length - 8));
            catalog.enemyDefeatStingers = Slice(lowerSynth, 0, 8);
            catalog.playerDeathCues = Slice(deathCues, 0, 6);
            catalog.healRisers = Slice(healRisers, 0, 8);
            catalog.staminaOrbs = Slice(healSynth, 0, 6);
            catalog.staminaDepletedAlerts = Slice(lowerFalling, 0, 6);
            catalog.lowHealthHeartbeats = heartbeats;

            // Collectables & Crisp UI (Collectables Sound Pack)
            AudioClip[] collectablesMain = LoadSortedClips($"{CollectablesPackRoot}/Collectables");
            catalog.coinPickups = CombineSlices(
                Slice(collectablesMain, 0, 5),
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_1/Intervals/High", "FifthH", "MajThirdH", "OctH"));
            catalog.gemCollectSparkles = CombineSlices(
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_3/Runs/High", "FifthOctArpH", "Major Scale H", "FifthArpH"),
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_1/Runs/High", "FifthOctArpH", "Major Scale H"));
            catalog.keyCollectChimes = CombineSlices(
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_2/Runs/High", "FifthArpH", "FifthOctArpH"),
                Slice(collectablesMain, 7, 1));
            catalog.uiClickClips = CombineSlices(
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_1/Notes/High", "CH", "EH", "GH"),
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_2/Notes/High", "CH", "GH"));
            catalog.uiToggleClips = CombineSlices(
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_2/Intervals/High", "FourthH", "FifthH"),
                LoadNamedClips($"{CollectablesPackRoot}/Samples/Sound_1/Intervals/High", "FourthH"));

            // Musical Stingers from Action RPG Music 1.6 (MS*NL.wav)
            catalog.victoryStageClear = FindClipByStem(ActionRpgMusicRoot, "MS01triumph1NL");
            catalog.victoryGameComplete = FindClipByStem(ActionRpgMusicRoot, "MS04completionNL");
            catalog.defeatGameOver = FindClipByStem(ActionRpgMusicRoot, "MS02gameover1NL");
            catalog.introDiscovery = FindClipByStem(ActionRpgMusicRoot, "MS03discoveryNL");
            catalog.lanternLitFanfare = FindClipByStem(ActionRpgMusicRoot, "MS01triumph2NL");
            catalog.gemSecretFanfare = FindClipByStem(ActionRpgMusicRoot, "MS05secret1NL");
            catalog.chestKeyUnlock = FindClipByStem(ActionRpgMusicRoot, "MS06door1NL");
            catalog.torchCollectFanfare = FindClipByStem(ActionRpgMusicRoot, "MS08levelup1NL");
            catalog.bossEntranceFanfare = FindClipByStem(ActionRpgMusicRoot, "MS07entranceNL");
            catalog.bossVictoryFanfare = FindClipByStem(ActionRpgMusicRoot, "MS01triumph3NL");
            catalog.uiConfirmChime = FindClipByStem(ActionRpgMusicRoot, "MS09short3NL");
            catalog.uiCancelBuzz = lowerTone.Length > 0 ? lowerTone[0] : FindClipByStem(ActionRpgMusicRoot, "MS02gameover4NL");
            catalog.itemCollectChime = FindClipByStem(ActionRpgMusicRoot, "MS09short1NL");
        }

        private static AudioClip FindClipByStem(string rootFolder, string stem)
        {
            if (!Directory.Exists(rootFolder)) return null;
            string[] files = Directory.GetFiles(rootFolder, stem + ".wav", SearchOption.AllDirectories);
            if (files.Length == 0) return null;
            string assetPath = files[0].Replace('\\', '/');
            return AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
        }

        private static AudioClip[] LoadNamedClips(string folder, params string[] stems)
        {
            if (!Directory.Exists(folder) || stems == null || stems.Length == 0) return Array.Empty<AudioClip>();
            var list = new List<AudioClip>(stems.Length);
            for (int i = 0; i < stems.Length; i++)
            {
                string path = $"{folder}/{stems[i]}.wav".Replace('\\', '/');
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null) list.Add(clip);
            }
            return list.ToArray();
        }

        private static AudioClip[] LoadSortedClips(string folder)
        {
            if (!Directory.Exists(folder)) return Array.Empty<AudioClip>();
            string[] files = Directory.GetFiles(folder, "*.wav", SearchOption.TopDirectoryOnly);
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            var list = new List<AudioClip>(files.Length);
            foreach (string f in files)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace('\\', '/'));
                if (clip != null) list.Add(clip);
            }
            return list.ToArray();
        }

        private static AudioClip[] Slice(AudioClip[] source, int startIndex, int count)
        {
            if (source == null || source.Length == 0 || startIndex >= source.Length || count <= 0)
            {
                return Array.Empty<AudioClip>();
            }
            int actualCount = Mathf.Min(count, source.Length - startIndex);
            var slice = new AudioClip[actualCount];
            Array.Copy(source, startIndex, slice, 0, actualCount);
            return slice;
        }

        private static AudioClip[] CombineSlices(params AudioClip[][] parts)
        {
            var merged = new List<AudioClip>();
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] != null) merged.AddRange(parts[i]);
            }
            return merged.ToArray();
        }

        private static void EnsureFolder(string parent, string child)
        {
            string combined = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
