using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bramblelume.Audio
{
    /// <summary>
    /// Centralized ScriptableObject audio library for Bramblelume (Concept Section 9 & AGENTS.md Section 4).
    /// Holds all looping music tracks from Action RPG Music 1.6 and categorized SFX arrays
    /// from Footstep(Snow and Grass), SwordSoundPack, Health & Damage System SFX, and Action RPG Music MS* stingers.
    /// </summary>
    [CreateAssetMenu(fileName = "BramblelumeAudioCatalog", menuName = "Bramblelume/Audio Catalog", order = 5)]
    public class BramblelumeAudioCatalog : ScriptableObject
    {
        [Serializable]
        public class MusicTrackEntry
        {
            public string trackId;
            public string displayName;
            public string category = "Action RPG";
            public AudioClip clip;
            [Range(0.2f, 1.2f)] public float volumeScale = 0.85f;
        }

        [Header("Action RPG Music 1.6 Library (User-Selectable in Settings)")]
        public List<MusicTrackEntry> musicTracks = new List<MusicTrackEntry>();

        [Header("Default Scene / Stage Auto-Music IDs")]
        public string menuTrackId = "BGM00hero";
        public string creditsTrackId = "BGM09credits";
        public string howToPlayTrackId = "BGM04town0";
        public string stage1TrackId = "BGM03prairie";
        public string stage2TrackId = "BGM06adventure1";
        public string stage3TrackId = "BGM15shrine";
        public string stage4TrackId = "BGM13dungeon2";
        public string stage5TrackId = "BGM07battle1";
        public string stage5BossTrackId = "BGM08boss1";

        [Header("Footsteps & Landings - Footstep(Snow and Grass)")]
        public AudioClip[] grassFootsteps = Array.Empty<AudioClip>();
        public AudioClip[] stoneCavernFootsteps = Array.Empty<AudioClip>();
        public AudioClip[] landThuds = Array.Empty<AudioClip>();

        [Header("Sword & Guard Combat - SwordSoundPack")]
        public AudioClip[] swordSwingCombo1 = Array.Empty<AudioClip>();
        public AudioClip[] swordSwingCombo2 = Array.Empty<AudioClip>();
        public AudioClip[] swordSwingCombo3 = Array.Empty<AudioClip>();
        public AudioClip[] blockStartClanks = Array.Empty<AudioClip>();
        public AudioClip[] blockSuccessClangs = Array.Empty<AudioClip>();
        public AudioClip[] perfectBlockParries = Array.Empty<AudioClip>();
        public AudioClip[] guardBreaks = Array.Empty<AudioClip>();
        public AudioClip[] enemyShieldBlocks = Array.Empty<AudioClip>();
        public AudioClip[] enemyAttackSwings = Array.Empty<AudioClip>();

        [Header("Health, Damage & Vitals - Health & Damage System SFX")]
        public AudioClip[] meleeImpactHits = Array.Empty<AudioClip>();
        public AudioClip[] playerHurtHits = Array.Empty<AudioClip>();
        public AudioClip[] playerHeavyDamage = Array.Empty<AudioClip>();
        public AudioClip[] enemyHurtHits = Array.Empty<AudioClip>();
        public AudioClip[] enemyDefeatStingers = Array.Empty<AudioClip>();
        public AudioClip[] playerDeathCues = Array.Empty<AudioClip>();
        public AudioClip[] healRisers = Array.Empty<AudioClip>();
        public AudioClip[] staminaOrbs = Array.Empty<AudioClip>();
        public AudioClip[] staminaDepletedAlerts = Array.Empty<AudioClip>();
        public AudioClip[] lowHealthHeartbeats = Array.Empty<AudioClip>();

        [Header("Collectables & Crisp UI - Collectables Sound Pack")]
        public AudioClip[] coinPickups = Array.Empty<AudioClip>();
        public AudioClip[] gemCollectSparkles = Array.Empty<AudioClip>();
        public AudioClip[] keyCollectChimes = Array.Empty<AudioClip>();
        public AudioClip[] uiClickClips = Array.Empty<AudioClip>();
        public AudioClip[] uiToggleClips = Array.Empty<AudioClip>();

        [Header("Musical Jingles & Stingers - Action RPG Music (MS*NL)")]
        public AudioClip victoryStageClear;
        public AudioClip victoryGameComplete;
        public AudioClip defeatGameOver;
        public AudioClip introDiscovery;
        public AudioClip lanternLitFanfare;
        public AudioClip gemSecretFanfare;
        public AudioClip chestKeyUnlock;
        public AudioClip torchCollectFanfare;
        public AudioClip bossEntranceFanfare;
        public AudioClip bossVictoryFanfare;
        public AudioClip uiConfirmChime;
        public AudioClip uiCancelBuzz;
        public AudioClip itemCollectChime;

        public MusicTrackEntry FindTrack(string trackId)
        {
            if (string.IsNullOrEmpty(trackId) || musicTracks == null) return null;

            for (int i = 0; i < musicTracks.Count; i++)
            {
                MusicTrackEntry entry = musicTracks[i];
                if (entry != null && string.Equals(entry.trackId, trackId, StringComparison.OrdinalIgnoreCase))
                {
                    return entry;
                }
            }
            return null;
        }

        public int FindTrackIndex(string trackId)
        {
            if (string.IsNullOrEmpty(trackId) || string.Equals(trackId, "auto", StringComparison.OrdinalIgnoreCase) || musicTracks == null)
            {
                return -1;
            }

            for (int i = 0; i < musicTracks.Count; i++)
            {
                MusicTrackEntry entry = musicTracks[i];
                if (entry != null && string.Equals(entry.trackId, trackId, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        public string ResolveAutoTrackId(string sceneName, string stageMusicId = null, bool inBossArena = false)
        {
            if (inBossArena && !string.IsNullOrEmpty(stage5BossTrackId))
            {
                return stage5BossTrackId;
            }

            if (!string.IsNullOrEmpty(stageMusicId))
            {
                switch (stageMusicId)
                {
                    case "music_forest": return stage1TrackId;
                    case "music_meadow": return stage2TrackId;
                    case "music_canopy": return stage3TrackId;
                    case "music_cavern": return stage4TrackId;
                    case "music_boss":
                    case "music_final": return stage5TrackId;
                }

                if (FindTrack(stageMusicId) != null) return stageMusicId;
            }

            if (!string.IsNullOrEmpty(sceneName))
            {
                if (sceneName.StartsWith("Stage_01", StringComparison.OrdinalIgnoreCase)) return stage1TrackId;
                if (sceneName.StartsWith("Stage_02", StringComparison.OrdinalIgnoreCase)) return stage2TrackId;
                if (sceneName.StartsWith("Stage_03", StringComparison.OrdinalIgnoreCase)) return stage3TrackId;
                if (sceneName.StartsWith("Stage_04", StringComparison.OrdinalIgnoreCase)) return stage4TrackId;
                if (sceneName.StartsWith("Stage_05", StringComparison.OrdinalIgnoreCase)) return stage5TrackId;
                if (sceneName.StartsWith("HowToPlay", StringComparison.OrdinalIgnoreCase)) return howToPlayTrackId;
                if (sceneName.StartsWith("HeroPlayground", StringComparison.OrdinalIgnoreCase)) return stage1TrackId;
                if (sceneName.StartsWith("Menu", StringComparison.OrdinalIgnoreCase)) return menuTrackId;
            }

            return menuTrackId;
        }
    }
}
