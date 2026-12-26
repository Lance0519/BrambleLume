using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Configuration asset for a stage according to Concept 5.
    /// Stores stage metadata, par times, biome, and stage tips.
    /// </summary>
    [CreateAssetMenu(fileName = "StageData_01", menuName = "Bramblelume/Stage Data", order = 1)]
    public class StageData : ScriptableObject
    {
        [Header("Stage Identification")]
        [Tooltip("Stage number (1 to 5).")]
        [SerializeField] private int stageNumber = 1;

        [Tooltip("Display name shown on UI and banners (e.g. 'Mossy Trailhead').")]
        [SerializeField] private string displayName = "Mossy Trailhead";

        [Tooltip("Unity scene name (e.g. 'Stage_01').")]
        [SerializeField] private string sceneName = "Stage_01";

        [Tooltip("Biome style (e.g. 'Grasslands').")]
        [SerializeField] private string biome = "Grasslands";

        [Header("Metrics & Goals")]
        [Tooltip("Estimated stage length in tiles (Concept: 150).")]
        [SerializeField] private int lengthTiles = 150;

        [Tooltip("Number of checkpoints in the stage (Concept: 2).")]
        [SerializeField] private int checkpointCount = 2;

        [Tooltip("Total hidden gems to collect for Star 2 (Concept: exactly 3).")]
        [SerializeField] private int gemCount = 3;

        [Tooltip("Target par completion time in seconds (Concept: 120s = 2 min).")]
        [SerializeField] private float parTimeSeconds = 120f;

        [Header("Audio & Presentation")]
        [Tooltip("Preview thumbnail displayed inside the stage select card.")]
        [SerializeField] private Sprite previewSprite;

        [Tooltip("Background music ID (Concept 9: 'music_forest').")]
        [SerializeField] private string musicId = "music_forest";

        [Tooltip("Text displayed on the 2s stage intro banner.")]
        [SerializeField] private string introBannerText = "STAGE 1: MOSSY TRAILHEAD";

        [Tooltip("Rotating tips pool specific to this stage.")]
        [SerializeField] private string[] tips = new string[]
        {
            "Tap Attack three times for a strong finishing blow.",
            "Press Block just before an enemy hit to trigger a Perfect Block.",
            "Defeat enemies to find a Torch, then light the Lantern atop the peak.",
            "Find all 3 hidden gems to earn the second stage star."
        };

        [Header("Lantern Quest & Escalating Torch Drop (TUNE)")]
        [Tooltip("If true, the player must carry a Torch to ignite the Lantern Post.")]
        [SerializeField] private bool requireTorchToLightLantern = true;

        [Tooltip("Slim Torch drop chance on the very first enemy defeat in the stage.")]
        [Range(0f, 1f)]
        [SerializeField] private float firstKillTorchDropChance = 0.05f;

        [Tooltip("Maximum Torch drop chance prior to the final remaining enemy.")]
        [Range(0f, 1f)]
        [SerializeField] private float maxNonFinalTorchDropChance = 0.75f;

        [Tooltip("Curve exponent (>1 keeps early drop odds low and ramps rapidly near the end; last enemy is always 100%).")]
        [Min(0.1f)]
        [SerializeField] private float dropCurveExponent = 2.0f;

        [Header("Fall Safety Failsafe (TUNE)")]
        [Tooltip("Hard minimum world Y coordinate. Falling below this triggers pit recovery even if the player exits all KillZone colliders.")]
        [SerializeField] private float killFloorY = -10.5f;

        [Header("Dim Light & Lantern Atmosphere (Future Act II-III: Stages 6-10)")]
        [Tooltip("Disabled in Act I (Stages 1-5). Enable on future Stages 6-10 to activate the Dim Light & Last Ember mechanic.")]
        [SerializeField] private bool useDimAtmosphere = false;

        [Tooltip("Global Light 2D ambient tint before the stage Lantern Post is lit (Stages 6-10 dim mechanic).")]
        [SerializeField] private Color dimAmbientColor = Color.white;

        [Tooltip("Global Light 2D intensity before the Lantern Post is lit (1.0 = bright Act I default; 0.42-0.62 for Stages 6-10).")]
        [Range(0.30f, 1.0f)]
        [SerializeField] private float dimAmbientIntensity = 1.0f;

        [Tooltip("Warm golden Global Light 2D tint that blooms across the stage once the Lantern Post is ignited.")]
        [SerializeField] private Color litAmbientColor = new Color(1f, 0.95f, 0.84f, 1f);

        [Tooltip("Global Light 2D intensity after the Lantern Post is ignited ('the forest wakes again').")]
        [Range(0.50f, 1.2f)]
        [SerializeField] private float litAmbientIntensity = 0.98f;

        [Tooltip("Seconds for the dim stage ambient light to bloom warmly when the Lantern Post lights up.")]
        [Min(0.1f)]
        [SerializeField] private float lanternBloomDuration = 0.85f;

        // Accessors
        public int StageNumber => stageNumber;
        public string DisplayName => displayName;
        public string SceneName => sceneName;
        public string Biome => biome;
        public int LengthTiles => lengthTiles;
        public int CheckpointCount => checkpointCount;
        public int GemCount => gemCount;
        public float ParTimeSeconds => parTimeSeconds;
        public string MusicId => musicId;
        public Sprite PreviewSprite => previewSprite;
        public string IntroBannerText => introBannerText;
        public string[] Tips => tips;
        public bool RequireTorchToLightLantern => requireTorchToLightLantern;
        public float FirstKillTorchDropChance => firstKillTorchDropChance;
        public float MaxNonFinalTorchDropChance => maxNonFinalTorchDropChance;
        public float DropCurveExponent => dropCurveExponent;
        public float KillFloorY => killFloorY;
        public bool UseDimAtmosphere => useDimAtmosphere;
        public Color DimAmbientColor => dimAmbientColor;
        public float DimAmbientIntensity => dimAmbientIntensity;
        public Color LitAmbientColor => litAmbientColor;
        public float LitAmbientIntensity => litAmbientIntensity;
        public float LanternBloomDuration => lanternBloomDuration;
    }
}
