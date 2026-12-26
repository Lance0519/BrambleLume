#if UNITY_EDITOR
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Single source of truth for Bramblelume UI/UX styling, text auto-fit readability,
    /// and shared modal builders (including the Items & Symbols Guide) across Menu, Settings,
    /// HowToPlay, Gameplay HUD, and World-Space Prompts (Concept 3.1, 3.4, 6.1, 6.4 & AGENTS.md Section 4/5/11).
    /// </summary>
    public static class BramblelumeUITheme
    {
        public const string HearthFontPrimaryPath = "Assets/Hero Knight - Pixel Art/HearthPixelFont/Hearth/Hearth TMP.asset";
        public const string HearthFontLegacyPath = "Assets/HearthPixelFont/Hearth/Hearth TMP.asset";
        public const string HearthFontGuid = "11e567195b0b2a47920ad009088f9381";

        // Unified Modal & Chrome Palette
        public static readonly Color BackdropColor = new Color(0f, 0f, 0f, 0.78f);
        public static readonly Color ModalFrameColor = new Color(0.12f, 0.14f, 0.18f, 0.96f);
        public static readonly Color SubPanelColor = new Color(0.08f, 0.11f, 0.16f, 0.94f);
        public static readonly Color CardBorderColor = new Color(0.28f, 0.34f, 0.44f, 0.92f);

        // Unified Typography Palette
        public static readonly Color TitleGold = new Color(1f, 0.85f, 0.2f, 1f);
        public static readonly Color SubtitleMuted = new Color(0.80f, 0.85f, 0.92f, 1f);
        public static readonly Color DangerRed = new Color(1f, 0.28f, 0.25f, 1f);
        public static readonly Color SuccessGreen = new Color(0.4f, 0.85f, 0.5f, 1f);

        // Unified Semantic Button Palette (backed by runtime BramblelumeButtonStyle — uniform 0.95f alpha)
        public static readonly Color ButtonPrimary = BramblelumeButtonStyle.PrimaryFill;
        public static readonly Color ButtonNeutral = BramblelumeButtonStyle.NeutralFill;
        public static readonly Color ButtonSecondary = BramblelumeButtonStyle.SecondaryFill;
        public static readonly Color ButtonAccent = BramblelumeButtonStyle.AccentFill;
        public static readonly Color ButtonDestructive = BramblelumeButtonStyle.DestructiveFill;

        // Shared Icon Paths for Guide Cards
        private const string HeartPath = "Assets/PixelUIIconsFree/Icons/stats/heart.png";
        private const string EnergyPath = "Assets/PixelUIIconsFree/Icons/stats/energy.png";
        private const string CoinPath = "Assets/PixelUIIconsFree/Icons/currency/coin.png";
        private const string GemPath = "Assets/PixelUIIconsFree/Icons/currency/gem.png";
        private const string ApplePath = "Assets/PixelUIIconsFree/Icons/food/apple.png";
        private const string PotionPath = "Assets/PixelUIIconsFree/Icons/potions/potion.png";
        private const string KeyPath = "Assets/PixelUIIconsFree/Icons/currency/key.png";
        private const string StarPath = "Assets/PixelUIIconsFree/Icons/stats/star.png";
        private const string ShieldPath = "Assets/PixelUIIconsFree/Icons/equipment/shield.png";
        private const string SwordPath = "Assets/PixelUIIconsFree/Icons/weapons/sword.png";
        private const string TorchTexturePath = "Assets/Cainos/Pixel Art Platformer - Village Props/Texture/TX Village Props.png";
        private const string TorchSpriteName = "TX Village Props - Torch";

        /// <summary>
        /// Loads the authoritative Hearth TMP pixel font reliably by exact path, GUID, or TMP default fallback.
        /// </summary>
        public static TMP_FontAsset LoadHearthFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HearthFontPrimaryPath);
            if (font != null) return font;

            string guidPath = AssetDatabase.GUIDToAssetPath(HearthFontGuid);
            if (!string.IsNullOrEmpty(guidPath))
            {
                font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(guidPath);
                if (font != null) return font;
            }

            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(HearthFontLegacyPath);
            if (font != null) return font;

            return TMP_Settings.defaultFontAsset;
        }

        /// <summary>
        /// Ensures a button label always fits cleanly inside its button bounds with crisp padding and auto-sizing.
        /// </summary>
        public static void ConfigureButtonLabel(
            TextMeshProUGUI tmp,
            float maxFontSize = 6.5f,
            float minFontSize = 3.6f,
            float horizontalPadding = 4f,
            float verticalPadding = 1.5f)
        {
            if (tmp == null) return;
            RectTransform rt = tmp.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(horizontalPadding, verticalPadding);
            rt.offsetMax = new Vector2(-horizontalPadding, -verticalPadding);

            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = maxFontSize;
            tmp.fontSizeMin = Mathf.Min(minFontSize, maxFontSize);
            tmp.fontSize = maxFontSize;
            tmp.raycastTarget = false;
        }

        /// <summary>
        /// Configures a multi-line body or title TMP label with safe auto-sizing so text never clips or overflows its frame.
        /// </summary>
        public static void ConfigureReadableText(
            TextMeshProUGUI tmp,
            float maxFontSize,
            float minFontSize,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center,
            bool wrap = true)
        {
            if (tmp == null) return;
            tmp.alignment = alignment;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = maxFontSize;
            tmp.fontSizeMin = Mathf.Min(minFontSize, maxFontSize);
            tmp.fontSize = maxFontSize;
            tmp.raycastTarget = false;
        }

        /// <summary>
        /// Builds a standardized circular touch action button with guaranteed non-overlapping
        /// upper Icon band and inset lower Label band strictly inside the circle rim.
        /// Used identically across Canvas_GameplayHUD and Settings.unity playground.
        /// </summary>
        public static (GameObject root, TouchButton touchButton, Image bgImage, GameObject iconObj, TextMeshProUGUI label)
            CreateStandardActionButton(
                Transform parent,
                string name,
                Vector2 anchoredPos,
                float diameter,
                Sprite circleBgSprite,
                Color tintColor,
                Sprite iconSprite,
                string labelText,
                TMP_FontAsset font,
                Vector2? anchor = null,
                Vector2? pivot = null)
        {
            Vector2 resolvedAnchor = anchor ?? new Vector2(1f, 0f);
            Vector2 resolvedPivot = pivot ?? resolvedAnchor;

            GameObject btnGO = new GameObject(name, typeof(RectTransform));
            btnGO.transform.SetParent(parent, false);
            RectTransform rt = btnGO.GetComponent<RectTransform>();
            rt.anchorMin = resolvedAnchor;
            rt.anchorMax = resolvedAnchor;
            rt.pivot = resolvedPivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(diameter, diameter);

            Image bgImg = btnGO.AddComponent<Image>();
            if (circleBgSprite != null) bgImg.sprite = circleBgSprite;
            bgImg.color = tintColor;
            bgImg.preserveAspect = true;
            bgImg.raycastTarget = true;

            TouchButton touchBtn = btnGO.AddComponent<TouchButton>();

            GameObject iconGO = null;
            bool hasIcon = iconSprite != null;
            bool hasLabel = !string.IsNullOrEmpty(labelText);

            if (hasIcon)
            {
                iconGO = new GameObject("Icon", typeof(RectTransform));
                iconGO.transform.SetParent(btnGO.transform, false);
                RectTransform ir = iconGO.GetComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.5f, 0.5f);
                ir.anchorMax = new Vector2(0.5f, 0.5f);
                ir.pivot = new Vector2(0.5f, 0.5f);

                float iconSize = hasLabel ? Mathf.Round(diameter * 0.34f) : Mathf.Round(diameter * 0.52f);
                float iconY = hasLabel ? (diameter * 0.14f) : 0f;
                ir.anchoredPosition = new Vector2(0f, iconY);
                ir.sizeDelta = new Vector2(iconSize, iconSize);

                Image iconImg = iconGO.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.color = Color.white;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            TextMeshProUGUI labelTmp = null;
            if (hasLabel)
            {
                GameObject lblGO = new GameObject("Label", typeof(RectTransform));
                lblGO.transform.SetParent(btnGO.transform, false);
                RectTransform lr = lblGO.GetComponent<RectTransform>();
                lr.anchorMin = new Vector2(0.5f, 0.5f);
                lr.anchorMax = new Vector2(0.5f, 0.5f);
                lr.pivot = new Vector2(0.5f, 0.5f);

                if (hasIcon)
                {
                    // Strictly inside the circular chord: clean gap below icon AND >=5px margin inside the curved rim
                    lr.sizeDelta = new Vector2(diameter * 0.64f, diameter * 0.21f);
                    lr.anchoredPosition = new Vector2(0f, -diameter * 0.20f);
                }
                else
                {
                    lr.sizeDelta = new Vector2(diameter * 0.72f, diameter * 0.40f);
                    lr.anchoredPosition = Vector2.zero;
                }

                labelTmp = lblGO.AddComponent<TextMeshProUGUI>();
                if (font != null) labelTmp.font = font;
                labelTmp.text = labelText;
                labelTmp.color = Color.white;
                labelTmp.fontStyle = FontStyles.Normal;
                labelTmp.alignment = TextAlignmentOptions.Center;
                labelTmp.textWrappingMode = TextWrappingModes.NoWrap;
                labelTmp.overflowMode = TextOverflowModes.Overflow;
                labelTmp.enableAutoSizing = true;
                labelTmp.fontSizeMax = diameter >= 35f ? 4.2f : (diameter >= 33f ? 3.8f : 3.4f);
                labelTmp.fontSizeMin = 2.4f;
                labelTmp.fontSize = labelTmp.fontSizeMax;
                labelTmp.raycastTarget = false;
            }

            return (btnGO, touchBtn, bgImg, iconGO, labelTmp);
        }

        /// <summary>
        /// Applies consistent normal/highlighted/pressed/selected transitions, targetGraphic, and matching
        /// pixel rim color (if beveled border strips exist) to a UI Button.
        /// Uses white normalColor so Image.color is never double-multiplied (preserving exact color and uniform opacity).
        /// </summary>
        public static void ApplyButtonColors(Button btn, Color baseColor)
        {
            if (btn == null) return;
            BramblelumeButtonStyle.ApplyStandardColorBlock(btn, baseColor);
            ButtonStyleVariant inferred = BramblelumeButtonStyle.InferVariantFromColor(baseColor);
            BramblelumeButtonStyle.GetColors(inferred, out _, out Color rimColor);
            BramblelumeButtonStyle.ApplyRimColor(btn.transform, rimColor);
        }

        /// <summary>
        /// Applies a semantic ButtonStyleVariant (fill + outer pixel rim + white ColorBlock) to an existing Button.
        /// </summary>
        public static void ApplyButtonVariant(Button btn, ButtonStyleVariant variant)
        {
            if (btn == null) return;
            BramblelumeButtonStyle.ApplyRuntimeVariant(btn, variant, isActiveLabel: true);
        }

        /// <summary>
        /// Single source-of-truth factory for Bramblelume's standardized beveled pixel-art UI button
        /// (exact Main Menu visual style: uniform 0.95f fill, 1px semantic pixel rim, Top_Sheen, Bottom_Shade,
        /// optional 10x10 left icon, auto-fitted Hearth TMP label, and UIButtonAudioRelay).
        /// </summary>
        public static Button CreateStyledButton(
            Transform parent,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            TMP_FontAsset font,
            ButtonStyleVariant variant,
            Sprite iconSprite = null,
            float maxFontSize = 6.2f,
            float minFontSize = 3.6f,
            Vector2? anchorMin = null,
            Vector2? anchorMax = null,
            Vector2? pivot = null)
        {
            BramblelumeButtonStyle.GetColors(variant, out Color fillColor, out Color rimColor);
            return CreateStyledButton(
                parent, name, label, pos, size, font, fillColor, rimColor,
                iconSprite, maxFontSize, minFontSize, anchorMin, anchorMax, pivot);
        }

        /// <summary>
        /// Overload creating a standardized beveled pixel-art button with explicit fill and outer rim colors.
        /// </summary>
        public static Button CreateStyledButton(
            Transform parent,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            TMP_FontAsset font,
            Color fillColor,
            Color rimColor,
            Sprite iconSprite = null,
            float maxFontSize = 6.2f,
            float minFontSize = 3.6f,
            Vector2? anchorMin = null,
            Vector2? anchorMax = null,
            Vector2? pivot = null)
        {
            GameObject btnGO = new GameObject(name, typeof(RectTransform));
            btnGO.transform.SetParent(parent, false);
            RectTransform br = btnGO.GetComponent<RectTransform>();
            br.anchorMin = anchorMin ?? new Vector2(0.5f, 0.5f);
            br.anchorMax = anchorMax ?? new Vector2(0.5f, 0.5f);
            br.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            br.anchoredPosition = pos;
            br.sizeDelta = size;

            // Enforce uniform 0.95f opacity unless explicitly lower (e.g. disabled locked visual)
            if (fillColor.a >= 0.90f)
            {
                fillColor.a = BramblelumeButtonStyle.UniformAlpha;
            }

            Image img = btnGO.AddComponent<Image>();
            img.color = fillColor;
            img.raycastTarget = true;

            Button btn = btnGO.AddComponent<Button>();
            BramblelumeButtonStyle.ApplyStandardColorBlock(btn, fillColor);

            if (btnGO.GetComponent<UIButtonAudioRelay>() == null)
            {
                btnGO.AddComponent<UIButtonAudioRelay>();
            }

            // Crisp beveled pixel-art chrome: 1px outer rim + subtle top sheen + bottom shadow
            CreateFrameBorder(btnGO.transform, rimColor, 1f);
            AddButtonBevelStrips(btnGO.transform);

            if (iconSprite != null)
            {
                GameObject iconGO = new GameObject("Icon", typeof(RectTransform));
                iconGO.transform.SetParent(btnGO.transform, false);
                RectTransform ir = iconGO.GetComponent<RectTransform>();
                ir.anchorMin = new Vector2(0f, 0.5f);
                ir.anchorMax = new Vector2(0f, 0.5f);
                ir.pivot = new Vector2(0f, 0.5f);
                ir.anchoredPosition = new Vector2(7f, 0f);
                ir.sizeDelta = new Vector2(10f, 10f);
                Image iconImg = iconGO.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.color = Color.white;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            GameObject lblGO = new GameObject("Label", typeof(RectTransform));
            lblGO.transform.SetParent(btnGO.transform, false);
            TextMeshProUGUI txt = lblGO.AddComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font;
            txt.text = label;
            txt.color = BramblelumeButtonStyle.ActiveLabelColor;

            float horizPad = iconSprite != null ? 18f : (size.x <= 36f ? 2f : 4f);
            ConfigureButtonLabel(txt, maxFontSize, minFontSize, horizPad, 1.5f);
            return btn;
        }

        /// <summary>
        /// Adds a crisp 4-edge pixel-art frame border (Border_Top/Bottom/Left/Right) around any UI RectTransform.
        /// All border strips have raycastTarget = false so they never block button clicks.
        /// </summary>
        public static void CreateFrameBorder(Transform parent, Color borderColor, float thickness = 1f)
        {
            CreateEdgeStrip(parent, "Border_Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -thickness), Vector2.zero, borderColor);
            CreateEdgeStrip(parent, "Border_Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, thickness), borderColor);
            CreateEdgeStrip(parent, "Border_Left", new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(thickness, 0f), borderColor);
            CreateEdgeStrip(parent, "Border_Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-thickness, 0f), Vector2.zero, borderColor);
        }

        private static void AddButtonBevelStrips(Transform parent)
        {
            GameObject sheen = new GameObject("Top_Sheen", typeof(RectTransform));
            sheen.transform.SetParent(parent, false);
            RectTransform sr = sheen.GetComponent<RectTransform>();
            sr.anchorMin = new Vector2(0f, 1f);
            sr.anchorMax = new Vector2(1f, 1f);
            sr.pivot = new Vector2(0.5f, 1f);
            sr.offsetMin = new Vector2(1f, -2f);
            sr.offsetMax = new Vector2(-1f, -1f);
            Image sheenImg = sheen.AddComponent<Image>();
            sheenImg.color = BramblelumeButtonStyle.TopSheenColor;
            sheenImg.raycastTarget = false;

            GameObject shade = new GameObject("Bottom_Shade", typeof(RectTransform));
            shade.transform.SetParent(parent, false);
            RectTransform shr = shade.GetComponent<RectTransform>();
            shr.anchorMin = new Vector2(0f, 0f);
            shr.anchorMax = new Vector2(1f, 0f);
            shr.pivot = new Vector2(0.5f, 0f);
            shr.offsetMin = new Vector2(1f, 1f);
            shr.offsetMax = new Vector2(-1f, 2f);
            Image shadeImg = shade.AddComponent<Image>();
            shadeImg.color = BramblelumeButtonStyle.BottomShadeColor;
            shadeImg.raycastTarget = false;
        }

        private static void CreateEdgeStrip(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject strip = new GameObject(name, typeof(RectTransform));
            strip.transform.SetParent(parent, false);
            RectTransform rt = strip.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = strip.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        /// <summary>
        /// Builds the shared, hand-editable 2-tab Items & Symbols Guide panel used in Main Menu and Pause Menu.
        /// Uses consistent "ENERGY" terminology throughout and auto-fitted readable typography.
        /// </summary>
        public static GameObject BuildItemsAndSymbolsGuidePanel(
            Transform parent,
            string panelName,
            TMP_FontAsset font,
            bool useBackLabel,
            out ItemsAndSymbolsGuideModal modalComponent)
        {
            GameObject container = new GameObject(panelName, typeof(RectTransform));
            container.transform.SetParent(parent, false);
            RectTransform cRt = container.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.sizeDelta = Vector2.zero;
            Image backdrop = container.AddComponent<Image>();
            backdrop.color = BackdropColor;

            modalComponent = container.AddComponent<ItemsAndSymbolsGuideModal>();

            GameObject frame = new GameObject("Panel_Frame", typeof(RectTransform));
            frame.transform.SetParent(container.transform, false);
            RectTransform fRt = frame.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 0.5f);
            fRt.anchorMax = new Vector2(0.5f, 0.5f);
            fRt.pivot = new Vector2(0.5f, 0.5f);
            fRt.anchoredPosition = Vector2.zero;
            fRt.sizeDelta = new Vector2(374f, 174f);
            Image fImg = frame.AddComponent<Image>();
            fImg.color = ModalFrameColor;

            // Header Title
            GameObject titleGO = new GameObject("Title", typeof(RectTransform));
            titleGO.transform.SetParent(frame.transform, false);
            RectTransform tRt = titleGO.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(6f, -7f);
            tRt.sizeDelta = new Vector2(240f, 18f);
            TextMeshProUGUI titleTmp = titleGO.AddComponent<TextMeshProUGUI>();
            if (font != null) titleTmp.font = font;
            titleTmp.text = "ITEMS & SYMBOLS GUIDE";
            titleTmp.color = TitleGold;
            titleTmp.fontStyle = FontStyles.Bold;
            ConfigureReadableText(titleTmp, 9.5f, 6.0f, TextAlignmentOptions.Center, wrap: false);

            // Back or Close Button
            Button btnClose = CreateGuideButton(
                frame.transform,
                useBackLabel ? "Btn_Back" : "Btn_Close",
                useBackLabel ? "< BACK" : "X",
                useBackLabel ? new Vector2(-153f, 72f) : new Vector2(170f, 72f),
                useBackLabel ? new Vector2(54f, 16f) : new Vector2(20f, 16f),
                font,
                useBackLabel ? new Color(0.32f, 0.36f, 0.44f, 1f) : ButtonDestructive);

            // 2 Tab Buttons
            Button btnTabItems = CreateGuideButton(
                frame.transform,
                "Btn_TabItems",
                "ITEMS & PICKUPS",
                new Vector2(-78f, 52f),
                new Vector2(146f, 16f),
                font,
                ButtonPrimary);

            Button btnTabSymbols = CreateGuideButton(
                frame.transform,
                "Btn_TabSymbols",
                "SYMBOLS & RULES",
                new Vector2(78f, 52f),
                new Vector2(146f, 16f),
                font,
                ButtonNeutral);

            // Pages Container
            GameObject pagesRoot = new GameObject("Pages_Root", typeof(RectTransform));
            pagesRoot.transform.SetParent(frame.transform, false);
            RectTransform prt = pagesRoot.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0.5f);
            prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, -18f);
            prt.sizeDelta = new Vector2(354f, 122f);

            // Load crisp sprites
            Sprite heartSp = AssetDatabase.LoadAssetAtPath<Sprite>(HeartPath);
            Sprite energySp = AssetDatabase.LoadAssetAtPath<Sprite>(EnergyPath);
            Sprite coinSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoinPath);
            Sprite gemSp = AssetDatabase.LoadAssetAtPath<Sprite>(GemPath);
            Sprite appleSp = AssetDatabase.LoadAssetAtPath<Sprite>(ApplePath) ?? heartSp;
            Sprite potionSp = AssetDatabase.LoadAssetAtPath<Sprite>(PotionPath) ?? energySp;
            Sprite keySp = AssetDatabase.LoadAssetAtPath<Sprite>(KeyPath);
            Sprite starSp = AssetDatabase.LoadAssetAtPath<Sprite>(StarPath);
            Sprite shieldSp = AssetDatabase.LoadAssetAtPath<Sprite>(ShieldPath);
            Sprite swordSp = AssetDatabase.LoadAssetAtPath<Sprite>(SwordPath);
            Sprite torchSp = LoadSubSprite(TorchTexturePath, TorchSpriteName) ?? energySp;

            // --- PAGE 1: ITEMS & PICKUPS (2 columns x 3 rows) ---
            GameObject pageItems = new GameObject("Page_Items", typeof(RectTransform));
            pageItems.transform.SetParent(pagesRoot.transform, false);
            StretchFull(pageItems.GetComponent<RectTransform>());

            CreateGuideCard(pageItems.transform, "Card_Heart", 0, 0, font,
                heartSp, new Color(1f, 0.28f, 0.25f, 1f), null,
                "HEART (HEALTH)",
                "You have 3 Hearts. Taking a hit or pit fall costs 1 Heart. At 0, the run resets.");

            CreateGuideCard(pageItems.transform, "Card_Energy", 1, 0, font,
                energySp, new Color(0.15f, 0.88f, 1f, 1f), null,
                "ENERGY (3 CHARGES)",
                "Used to Roll or Block hits. Refills automatically over time when not spent.");

            CreateGuideCard(pageItems.transform, "Card_Torch", 0, 1, font,
                torchSp, new Color(1f, 0.82f, 0.25f, 1f), null,
                "SACRED TORCH",
                "Drops from defeated foes (guaranteed on the last foe). Carry it to light the Lantern Post!");

            CreateGuideCard(pageItems.transform, "Card_GemCoin", 1, 1, font,
                gemSp ?? coinSp, new Color(0.25f, 0.90f, 1f, 1f), null,
                "GEMS (3/STAGE) & COINS",
                "Collect all 3 hidden Gems for Star 2. Coins boost your stage score.");

            CreateGuideCard(pageItems.transform, "Card_Heal", 0, 2, font,
                appleSp, new Color(0.45f, 0.95f, 0.55f, 1f), null,
                "APPLE & POTION",
                "Apple heals +1 Heart. Rare Potion heals +1 Heart and refills all Energy.");

            CreateGuideCard(pageItems.transform, "Card_Key", 1, 2, font,
                keySp, new Color(1f, 0.88f, 0.30f, 1f), null,
                "CHEST KEY",
                "Shown in your top-left Pouch. Unlocks the treasure chest hiding a secret Gem.");

            // --- PAGE 2: SYMBOLS & RULES (2 columns x 3 rows) ---
            GameObject pageSymbols = new GameObject("Page_Symbols", typeof(RectTransform));
            pageSymbols.transform.SetParent(pagesRoot.transform, false);
            StretchFull(pageSymbols.GetComponent<RectTransform>());

            CreateGuideCard(pageSymbols.transform, "Card_Lantern", 0, 0, font,
                torchSp, new Color(1f, 0.85f, 0.22f, 1f), "LIGHT",
                "LANTERN POST (GOAL)",
                "Stage goal on the high shrine. Bring a Torch and tap LIGHT to clear the stage.");

            CreateGuideCard(pageSymbols.transform, "Card_Stars", 1, 0, font,
                starSp, TitleGold, null,
                "3-STAR MASTERY",
                "Star 1: Clear stage. Star 2: All 3 Gems. Star 3: All 3 Gems + defeat 100% of foes.");

            CreateGuideCard(pageSymbols.transform, "Card_Intents", 0, 1, font,
                null, new Color(1f, 0.38f, 0.24f, 1f), "! ? !!",
                "ENEMY SIGNS (!  ?  !!)",
                "'!' = Spotted you.  '?' = Searching.  '!!' = Heavy attack incoming—Block or Roll!");

            CreateGuideCard(pageSymbols.transform, "Card_BlockParry", 1, 1, font,
                shieldSp, new Color(0.35f, 0.92f, 0.55f, 1f), null,
                "BLOCK & PERFECT PARRY",
                "Blocking a hit spends 1 Energy. Tap Block right before impact for a FREE stun parry!");

            CreateGuideCard(pageSymbols.transform, "Card_Combo", 0, 2, font,
                swordSp, new Color(1f, 0.45f, 0.38f, 1f), null,
                "3-HIT COMBO & SHIELDS",
                "Tap Attack 3 times! Hit 3 deals 2 damage and shatters shielded enemies' guards.");

            CreateGuideCard(pageSymbols.transform, "Card_CheckpointBoss", 1, 2, font,
                null, new Color(0.86f, 0.36f, 1f, 1f), "P1-3",
                "STAGE 5 SIGN & KING SLIME",
                "Tap REST at Stage 5's pre-boss sign to save & heal. King Slime has 20 HP & 3 Phases—strike when 'OPEN!'");

            pageSymbols.SetActive(false);

            // Wire ItemsAndSymbolsGuideModal serialized fields
            SerializedObject so = new SerializedObject(modalComponent);
            so.FindProperty("btnClose").objectReferenceValue = btnClose;
            so.FindProperty("btnTabItems").objectReferenceValue = btnTabItems;
            so.FindProperty("btnTabSymbols").objectReferenceValue = btnTabSymbols;
            so.FindProperty("pageItems").objectReferenceValue = pageItems;
            so.FindProperty("pageSymbols").objectReferenceValue = pageSymbols;
            so.ApplyModifiedPropertiesWithoutUndo();

            container.SetActive(false);
            return container;
        }

        /// <summary>
        /// Builds the shared, scrollable Changelogs & Version History modal used in Settings.unity
        /// and In-Game Pause Settings (Canvas_GameplayHUD).
        /// </summary>
        public static GameObject BuildChangelogModalPanel(
            Transform parent,
            string panelName,
            TMP_FontAsset font,
            out ChangelogModal modalComponent)
        {
            GameObject container = new GameObject(panelName, typeof(RectTransform));
            container.transform.SetParent(parent, false);
            RectTransform cRt = container.GetComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.sizeDelta = Vector2.zero;
            Image backdrop = container.AddComponent<Image>();
            backdrop.color = BackdropColor;

            modalComponent = container.AddComponent<ChangelogModal>();

            GameObject frame = new GameObject("Panel_Frame", typeof(RectTransform));
            frame.transform.SetParent(container.transform, false);
            RectTransform fRt = frame.GetComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.5f, 0.5f);
            fRt.anchorMax = new Vector2(0.5f, 0.5f);
            fRt.pivot = new Vector2(0.5f, 0.5f);
            fRt.anchoredPosition = Vector2.zero;
            fRt.sizeDelta = new Vector2(340f, 166f);
            Image fImg = frame.AddComponent<Image>();
            fImg.color = ModalFrameColor;

            // Header Title
            GameObject titleGO = new GameObject("Title", typeof(RectTransform));
            titleGO.transform.SetParent(frame.transform, false);
            RectTransform tRt = titleGO.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.5f, 1f);
            tRt.anchorMax = new Vector2(0.5f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(-8f, -7f);
            tRt.sizeDelta = new Vector2(260f, 18f);
            TextMeshProUGUI titleTmp = titleGO.AddComponent<TextMeshProUGUI>();
            if (font != null) titleTmp.font = font;
            titleTmp.text = BramblelumeVersionInfo.ChangelogHeader;
            titleTmp.color = TitleGold;
            titleTmp.fontStyle = FontStyles.Bold;
            ConfigureReadableText(titleTmp, 9.2f, 5.6f, TextAlignmentOptions.Center, wrap: false);

            // Close Button
            Button btnClose = CreateGuideButton(
                frame.transform,
                "Btn_Close",
                "X",
                new Vector2(154f, 68f),
                new Vector2(20f, 16f),
                font,
                ButtonDestructive);

            // Scrollable Viewport Box
            GameObject scrollGO = new GameObject("Changelog_Scroll", typeof(RectTransform));
            scrollGO.transform.SetParent(frame.transform, false);
            RectTransform sRt = scrollGO.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.anchoredPosition = new Vector2(0f, -10f);
            sRt.sizeDelta = new Vector2(318f, 126f);
            Image scrollBg = scrollGO.AddComponent<Image>();
            scrollBg.color = SubPanelColor;

            ScrollRect scrollRect = scrollGO.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 16f;

            GameObject viewportGO = new GameObject("Viewport", typeof(RectTransform));
            viewportGO.transform.SetParent(scrollGO.transform, false);
            RectTransform vpRt = viewportGO.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(6f, 5f);
            vpRt.offsetMax = new Vector2(-6f, -5f);
            Image vpHit = viewportGO.AddComponent<Image>();
            vpHit.color = new Color(0f, 0f, 0f, 0.001f);
            vpHit.raycastTarget = true;
            viewportGO.AddComponent<RectMask2D>();

            GameObject contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform cntRt = contentGO.GetComponent<RectTransform>();
            cntRt.anchorMin = new Vector2(0f, 1f);
            cntRt.anchorMax = new Vector2(1f, 1f);
            cntRt.pivot = new Vector2(0.5f, 1f);
            cntRt.anchoredPosition = Vector2.zero;
            cntRt.sizeDelta = new Vector2(0f, 220f);

            GameObject bodyGO = new GameObject("Txt_ChangelogBody", typeof(RectTransform));
            bodyGO.transform.SetParent(contentGO.transform, false);
            RectTransform bRt = bodyGO.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(0.5f, 1f);
            bRt.anchoredPosition = Vector2.zero;
            bRt.sizeDelta = new Vector2(0f, 220f);

            TextMeshProUGUI bodyTmp = bodyGO.AddComponent<TextMeshProUGUI>();
            if (font != null) bodyTmp.font = font;
            bodyTmp.text = BramblelumeVersionInfo.FormatFullChangelogRichText();
            bodyTmp.fontSize = 5.0f;
            bodyTmp.color = new Color(0.95f, 0.97f, 1f, 1f);
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            bodyTmp.textWrappingMode = TextWrappingModes.Normal;
            bodyTmp.lineSpacing = 8f;
            bodyTmp.raycastTarget = false;

            scrollRect.viewport = vpRt;
            scrollRect.content = cntRt;

            // Subtle scroll hint footer
            GameObject hintGO = new GameObject("Scroll_Hint", typeof(RectTransform));
            hintGO.transform.SetParent(frame.transform, false);
            RectTransform hRt = hintGO.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0f);
            hRt.anchorMax = new Vector2(0.5f, 0f);
            hRt.pivot = new Vector2(0.5f, 0f);
            hRt.anchoredPosition = new Vector2(0f, 2f);
            hRt.sizeDelta = new Vector2(280f, 10f);
            TextMeshProUGUI hintTmp = hintGO.AddComponent<TextMeshProUGUI>();
            if (font != null) hintTmp.font = font;
            hintTmp.text = BramblelumeVersionInfo.ChangelogBuildHint;
            hintTmp.color = new Color(0.75f, 0.82f, 0.90f, 0.65f);
            ConfigureReadableText(hintTmp, 4.0f, 3.0f, TextAlignmentOptions.Center, wrap: false);

            // Wire ChangelogModal references
            SerializedObject so = new SerializedObject(modalComponent);
            so.FindProperty("btnClose").objectReferenceValue = btnClose;
            so.FindProperty("txtHeaderTitle").objectReferenceValue = titleTmp;
            so.FindProperty("txtChangelogBody").objectReferenceValue = bodyTmp;
            so.FindProperty("txtBuildHint").objectReferenceValue = hintTmp;
            so.FindProperty("scrollRect").objectReferenceValue = scrollRect;
            so.ApplyModifiedPropertiesWithoutUndo();

            container.SetActive(false);
            return container;
        }

        private static void CreateGuideCard(
            Transform parent,
            string name,
            int col,
            int row,
            TMP_FontAsset font,
            Sprite iconSprite,
            Color accentColor,
            string badgeText,
            string heading,
            string description)
        {
            const float cardW = 172f;
            const float cardH = 37f;
            float x = col == 0 ? -89f : 89f;
            float y = 40f - (row * 40f);

            GameObject cardGO = new GameObject(name, typeof(RectTransform));
            cardGO.transform.SetParent(parent, false);
            RectTransform cr = cardGO.GetComponent<RectTransform>();
            cr.anchorMin = new Vector2(0.5f, 0.5f);
            cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = new Vector2(x, y);
            cr.sizeDelta = new Vector2(cardW, cardH);

            Image cardBg = cardGO.AddComponent<Image>();
            cardBg.color = SubPanelColor;
            cardBg.raycastTarget = false;

            // Left Icon Box (26 x 26)
            GameObject iconBox = new GameObject("Icon_Box", typeof(RectTransform));
            iconBox.transform.SetParent(cardGO.transform, false);
            RectTransform ibr = iconBox.GetComponent<RectTransform>();
            ibr.anchorMin = new Vector2(0f, 0.5f);
            ibr.anchorMax = new Vector2(0f, 0.5f);
            ibr.pivot = new Vector2(0f, 0.5f);
            ibr.anchoredPosition = new Vector2(5f, 0f);
            ibr.sizeDelta = new Vector2(26f, 26f);
            Image ibBg = iconBox.AddComponent<Image>();
            ibBg.color = new Color(0.05f, 0.07f, 0.11f, 0.95f);
            ibBg.raycastTarget = false;

            if (!string.IsNullOrEmpty(badgeText))
            {
                GameObject badgeGO = new GameObject("Badge_Text", typeof(RectTransform));
                badgeGO.transform.SetParent(iconBox.transform, false);
                TextMeshProUGUI bTmp = badgeGO.AddComponent<TextMeshProUGUI>();
                if (font != null) bTmp.font = font;
                bTmp.text = badgeText;
                bTmp.color = accentColor;
                bTmp.fontStyle = FontStyles.Bold;
                ConfigureButtonLabel(bTmp, 6.0f, 3.6f, 1.5f, 1f);
            }
            else if (iconSprite != null)
            {
                GameObject iconGO = new GameObject("Icon", typeof(RectTransform));
                iconGO.transform.SetParent(iconBox.transform, false);
                RectTransform ir = iconGO.GetComponent<RectTransform>();
                ir.anchorMin = new Vector2(0.5f, 0.5f);
                ir.anchorMax = new Vector2(0.5f, 0.5f);
                ir.pivot = new Vector2(0.5f, 0.5f);
                ir.anchoredPosition = Vector2.zero;
                ir.sizeDelta = new Vector2(18f, 18f);
                Image iImg = iconGO.AddComponent<Image>();
                iImg.sprite = iconSprite;
                iImg.color = accentColor;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            // Heading (Top right of icon)
            GameObject headGO = new GameObject("Heading", typeof(RectTransform));
            headGO.transform.SetParent(cardGO.transform, false);
            RectTransform hr = headGO.GetComponent<RectTransform>();
            hr.anchorMin = new Vector2(0f, 1f);
            hr.anchorMax = new Vector2(1f, 1f);
            hr.pivot = new Vector2(0f, 1f);
            hr.offsetMin = new Vector2(36f, -13f);
            hr.offsetMax = new Vector2(-4f, -2f);
            TextMeshProUGUI headTmp = headGO.AddComponent<TextMeshProUGUI>();
            if (font != null) headTmp.font = font;
            headTmp.text = heading;
            headTmp.color = TitleGold;
            headTmp.fontStyle = FontStyles.Bold;
            ConfigureReadableText(headTmp, 5.4f, 3.8f, TextAlignmentOptions.MidlineLeft, wrap: false);

            // Description (Bottom right of icon, 2-3 readable lines)
            GameObject descGO = new GameObject("Description", typeof(RectTransform));
            descGO.transform.SetParent(cardGO.transform, false);
            RectTransform dr = descGO.GetComponent<RectTransform>();
            dr.anchorMin = new Vector2(0f, 0f);
            dr.anchorMax = new Vector2(1f, 1f);
            dr.pivot = new Vector2(0f, 0.5f);
            dr.offsetMin = new Vector2(36f, 2f);
            dr.offsetMax = new Vector2(-4f, -13f);
            TextMeshProUGUI descTmp = descGO.AddComponent<TextMeshProUGUI>();
            if (font != null) descTmp.font = font;
            descTmp.text = description;
            descTmp.color = new Color(0.94f, 0.96f, 1f, 1f);
            descTmp.lineSpacing = 4f;
            ConfigureReadableText(descTmp, 4.6f, 3.5f, TextAlignmentOptions.TopLeft, wrap: true);
        }

        private static Button CreateGuideButton(
            Transform parent,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            TMP_FontAsset font,
            Color baseColor)
        {
            ButtonStyleVariant variant = BramblelumeButtonStyle.InferVariantFromColor(baseColor);
            return CreateStyledButton(parent, name, label, pos, size, font, variant, iconSprite: null, maxFontSize: 6.2f, minFontSize: 3.6f);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite LoadSubSprite(string assetPath, string spriteName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Sprite s && s.name == spriteName) return s;
            }
            return null;
        }
    }
}
#endif
