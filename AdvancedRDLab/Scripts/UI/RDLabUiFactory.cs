#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using AdvancedRDLab.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace AdvancedRDLab.UI
{
    /// <summary>
    /// Modern dark-navy UnityEngine.UI component factory with procedural 9-sliced rounded rectangles,
    /// subtle 1px borders, pill badges, segmented nav tabs, labeled dropdown boxes, and KPI metric tiles.
    /// Every fixed/content-sized element explicitly sets flexibleHeight = 0f to prevent Unity LayoutGroup stretching.
    /// </summary>
    public static class RDLabUiFactory
    {
        // Modern Dark-Navy Theme Palette
        public static readonly Color BgBackdrop = new(0.01f, 0.02f, 0.04f, 0.72f);
        public static readonly Color BgWindow = new(0.043f, 0.067f, 0.106f, 0.99f);        // #0B111B
        public static readonly Color BgTopBar = new(0.039f, 0.059f, 0.094f, 1f);           // #0A0F18
        public static readonly Color BgSidebar = new(0.039f, 0.059f, 0.094f, 1f);          // #0A0F18
        public static readonly Color BgCard = new(0.067f, 0.094f, 0.153f, 1f);             // #111827
        public static readonly Color BgCardSelected = new(0.075f, 0.149f, 0.251f, 1f);     // #132640
        public static readonly Color BgCardDark = new(0.051f, 0.075f, 0.122f, 1f);         // #0D131F
        public static readonly Color BgPillDark = new(0.075f, 0.106f, 0.161f, 1f);         // #131B29
        public static readonly Color BgPillGreen = new(0.051f, 0.173f, 0.125f, 1f);        // #0D2C20
        public static readonly Color BgPillAmber = new(0.200f, 0.145f, 0.055f, 1f);        // #33250E
        public static readonly Color BgPillRed = new(0.220f, 0.075f, 0.085f, 1f);          // #381316
        public static readonly Color BgNav = new(0.059f, 0.086f, 0.137f, 1f);              // #0F1623

        public static readonly Color BorderSubtle = new(0.122f, 0.165f, 0.235f, 1f);       // #1F2A3C
        public static readonly Color BorderLight = new(0.149f, 0.200f, 0.282f, 1f);        // #263348
        public static readonly Color BorderBlue = new(0.169f, 0.424f, 0.690f, 1f);         // #2B6CB0
        public static readonly Color BorderGreen = new(0.106f, 0.369f, 0.259f, 1f);        // #1B5E42
        public static readonly Color BorderAmber = new(0.450f, 0.320f, 0.100f, 1f);
        public static readonly Color BorderRed = new(0.480f, 0.160f, 0.180f, 1f);
        public static readonly Color DividerColor = new(0.110f, 0.149f, 0.212f, 1f);       // #1C2636

        public static readonly Color AccentBlue = new(0.169f, 0.424f, 0.690f, 1f);         // #2B6CB0
        public static readonly Color AccentCyan = new(0.220f, 0.741f, 0.973f, 1f);         // #38BDF8
        public static readonly Color AccentGreen = new(0.133f, 0.773f, 0.369f, 1f);        // #22C55E
        public static readonly Color AccentGreenDark = new(0.086f, 0.502f, 0.290f, 1f);    // #16804A
        public static readonly Color AccentAmber = new(0.851f, 0.569f, 0.118f, 1f);
        public static readonly Color AccentRed = new(0.820f, 0.224f, 0.196f, 1f);          // #D13932
        public static readonly Color AccentMuted = new(0.133f, 0.169f, 0.231f, 1f);

        public static readonly Color TextPrimary = new(0.945f, 0.961f, 0.980f, 1f);        // #F1F5F9
        public static readonly Color TextSecondary = new(0.796f, 0.835f, 0.882f, 1f);      // #CBD5E1
        public static readonly Color TextMuted = new(0.580f, 0.639f, 0.722f, 1f);          // #94A3B8
        public static readonly Color TextDim = new(0.392f, 0.455f, 0.545f, 1f);            // #64748B
        public static readonly Color TextGold = new(0.984f, 0.749f, 0.141f, 1f);           // #FBBF24
        public static readonly Color TextSuccess = new(0.204f, 0.827f, 0.600f, 1f);        // #34D399
        public static readonly Color TextDarkOnGreen = new(0.020f, 0.180f, 0.086f, 1f);    // #052E16
        public static readonly Color TextWarn = new(0.984f, 0.749f, 0.235f, 1f);
        public static readonly Color TextDanger = new(0.973f, 0.443f, 0.443f, 1f);         // #F87171

        private static readonly Dictionary<int, Sprite> FillSpriteCache = new();
        private static readonly Dictionary<int, Sprite> BorderSpriteCache = new();
        private static TMP_FontAsset? _cachedTmpFont;
        private static bool _tmpFontInitialized;

        public static Font? GetDefaultFont()
        {
            var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return f != null ? f : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        /// <summary>
        /// Builds and caches a crisp Dynamic SDF TextMeshPro font asset with full Thai + Latin + UI Symbol support
        /// and a true Bold typeface so text stays razor-sharp at any resolution or CanvasScaler scale factor.
        /// </summary>
        public static TMP_FontAsset? GetDefaultTmpFont()
        {
            if (_tmpFontInitialized && _cachedTmpFont != null)
                return _cachedTmpFont;

            _tmpFontInitialized = true;

            try
            {
                string fontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                TMP_FontAsset? primary = null;
                TMP_FontAsset? boldFace = null;
                string? primaryFileName = null;

                // 1. Prefer crisp Windows Thai + Latin UI TrueType fonts (Regular + True Bold)
                if (!string.IsNullOrEmpty(fontsDir) && Directory.Exists(fontsDir))
                {
                    (string regular, string bold)[] candidates =
                    {
                        ("LeelawUI.ttf", "LeelaUIb.ttf"),
                        ("tahoma.ttf", "tahomabd.ttf"),
                        ("segoeui.ttf", "segoeuib.ttf")
                    };

                    foreach (var (regFile, boldFile) in candidates)
                    {
                        string regPath = Path.Combine(fontsDir, regFile);
                        if (!File.Exists(regPath))
                            continue;

                        primary = CreateDynamicSdfFontFromFile(regPath, $"ARDL_SDF_{Path.GetFileNameWithoutExtension(regFile)}");
                        if (primary != null)
                        {
                            primaryFileName = regFile;
                            string boldPath = Path.Combine(fontsDir, boldFile);
                            if (File.Exists(boldPath))
                                boldFace = CreateDynamicSdfFontFromFile(boldPath, $"ARDL_SDF_{Path.GetFileNameWithoutExtension(boldFile)}");
                            break;
                        }
                    }
                }

                // 2. Fallback: create dynamic SDF from OS font family name
                if (primary == null)
                {
                    var osFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Leelawadee UI", "Tahoma", "Segoe UI", "Noto Sans Thai", "Arial" },
                        64);
                    if (osFont != null)
                    {
                        primary = TMP_FontAsset.CreateFontAsset(
                            osFont,
                            90,
                            9,
                            GlyphRenderMode.SDFAA,
                            2048,
                            2048,
                            AtlasPopulationMode.Dynamic,
                            true);
                        if (primary != null)
                        {
                            primary.name = "ARDL_SDF_OSFallback";
                            ProtectFontAsset(primary);
                        }
                    }
                }

                // 3. Final fallback: game's default TMP font
                if (primary == null)
                    primary = TMP_Settings.defaultFontAsset;

                if (primary != null)
                {
                    // Wire true Bold weight (index 7 = FontWeight.Bold / 700) to avoid blurry faux-bold dilation
                    if (boldFace != null && primary.fontWeightTable != null && primary.fontWeightTable.Length > 7)
                    {
                        var pair = primary.fontWeightTable[7];
                        pair.regularTypeface = boldFace;
                        primary.fontWeightTable[7] = pair;
                    }
                    else
                    {
                        primary.boldStyle = 0.5f;
                    }

                    // Attach fallback fonts for UI symbols (✕, ↻, ⌄, ⚠, →, •, ✓) and extra scripts
                    var fallbacks = new List<TMP_FontAsset>();
                    if (!string.IsNullOrEmpty(fontsDir) && Directory.Exists(fontsDir))
                    {
                        string symPath = Path.Combine(fontsDir, "seguisym.ttf");
                        if (File.Exists(symPath))
                        {
                            var symFont = CreateDynamicSdfFontFromFile(symPath, "ARDL_SDF_SegoeUISymbol");
                            if (symFont != null)
                                fallbacks.Add(symFont);
                        }

                        if (!string.Equals(primaryFileName, "tahoma.ttf", StringComparison.OrdinalIgnoreCase))
                        {
                            string tahomaPath = Path.Combine(fontsDir, "tahoma.ttf");
                            if (File.Exists(tahomaPath))
                            {
                                var tahomaFont = CreateDynamicSdfFontFromFile(tahomaPath, "ARDL_SDF_TahomaFallback");
                                if (tahomaFont != null)
                                    fallbacks.Add(tahomaFont);
                            }
                        }
                    }

                    if (TMP_Settings.defaultFontAsset != null && TMP_Settings.defaultFontAsset != primary)
                        fallbacks.Add(TMP_Settings.defaultFontAsset);

                    if (fallbacks.Count > 0)
                    {
                        primary.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                        foreach (var fb in fallbacks)
                        {
                            if (!primary.fallbackFontAssetTable.Contains(fb))
                                primary.fallbackFontAssetTable.Add(fb);
                        }

                        if (boldFace != null)
                        {
                            boldFace.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                            foreach (var fb in fallbacks)
                            {
                                if (!boldFace.fallbackFontAssetTable.Contains(fb))
                                    boldFace.fallbackFontAssetTable.Add(fb);
                            }
                        }
                    }

                    ModLogger.Info($"Initialized crisp SDF TMP font: {primary.name} (TrueBold={boldFace != null}, Fallbacks={fallbacks.Count})");
                }

                _cachedTmpFont = primary;
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Failed to create custom SDF TMP font, falling back to TMP_Settings.defaultFontAsset: {ex.Message}");
                _cachedTmpFont = TMP_Settings.defaultFontAsset;
            }

            return _cachedTmpFont;
        }

        private static TMP_FontAsset? CreateDynamicSdfFontFromFile(string fontPath, string assetName)
        {
            try
            {
                var fontAsset = TMP_FontAsset.CreateFontAsset(
                    fontPath,
                    0,
                    90,
                    9,
                    GlyphRenderMode.SDFAA,
                    2048,
                    2048);

                if (fontAsset == null)
                    return null;

                fontAsset.name = assetName;
                fontAsset.isMultiAtlasTexturesEnabled = true;
                ProtectFontAsset(fontAsset);
                return fontAsset;
            }
            catch (Exception ex)
            {
                ModLogger.Warn($"Could not create SDF TMP_FontAsset from '{fontPath}': {ex.Message}");
                return null;
            }
        }

        private static void ProtectFontAsset(TMP_FontAsset fontAsset)
        {
            fontAsset.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (fontAsset.material != null)
                fontAsset.material.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (fontAsset.atlasTexture != null)
                fontAsset.atlasTexture.hideFlags = HideFlags.DontUnloadUnusedAsset;
        }

        private static TextAlignmentOptions MapAlignment(TextAnchor align) => align switch
        {
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
            TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            TextAnchor.LowerRight => TextAlignmentOptions.BottomRight,
            _ => TextAlignmentOptions.Left
        };

        private static FontStyles MapFontStyle(FontStyle style) => style switch
        {
            FontStyle.Bold => FontStyles.Bold,
            FontStyle.Italic => FontStyles.Italic,
            FontStyle.BoldAndItalic => FontStyles.Bold | FontStyles.Italic,
            _ => FontStyles.Normal
        };

        // ---------------- PROCEDURAL 9-SLICED ROUNDED RECT SPRITES ----------------
        public static Sprite GetRoundedFillSprite(int radius)
        {
            radius = Mathf.Clamp(radius, 2, 20);
            if (FillSpriteCache.TryGetValue(radius, out var cached) && cached != null)
                return cached;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = $"ARDL_RoundedFill_{radius}"
            };

            float half = (size - 1) * 0.5f;
            float r = radius;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) - (half - r - 0.5f);
                    float dy = Mathf.Abs(y - half) - (half - r - 0.5f);
                    float ox = Mathf.Max(dx, 0f);
                    float oy = Mathf.Max(dy, 0f);
                    float dist = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                    float alpha = Mathf.Clamp01(0.5f - dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            float b = radius + 2f;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            FillSpriteCache[radius] = sprite;
            return sprite;
        }

        public static Sprite GetRoundedBorderSprite(int radius)
        {
            radius = Mathf.Clamp(radius, 2, 20);
            if (BorderSpriteCache.TryGetValue(radius, out var cached) && cached != null)
                return cached;

            const int size = 64;
            const float thickness = 1.35f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = $"ARDL_RoundedBorder_{radius}"
            };

            float half = (size - 1) * 0.5f;
            float r = radius;
            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - half) - (half - r - 0.5f);
                    float dy = Mathf.Abs(y - half) - (half - r - 0.5f);
                    float ox = Mathf.Max(dx, 0f);
                    float oy = Mathf.Max(dy, 0f);
                    float dist = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                    float outer = Mathf.Clamp01(0.5f - dist);
                    float inner = Mathf.Clamp01(0.5f - (dist + thickness));
                    float alpha = Mathf.Clamp01(outer - inner);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            float b = radius + 3f;
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
            BorderSpriteCache[radius] = sprite;
            return sprite;
        }

        // ---------------- CORE PANELS & ROUNDED CONTAINERS ----------------
        public static GameObject CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return go;
        }

        public static GameObject CreateRoundedPanel(
            string name,
            Transform parent,
            Color fillColor,
            Color? borderColor = null,
            int radius = 10)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = GetRoundedFillSprite(radius);
            img.type = Image.Type.Sliced;
            img.color = fillColor;

            if (borderColor.HasValue)
                AddRoundedBorderOverlay(go.transform, borderColor.Value, radius);

            return go;
        }

        public static Image AddRoundedBorderOverlay(Transform parent, Color borderColor, int radius = 10)
        {
            var borderGo = new GameObject("Border");
            borderGo.transform.SetParent(parent, false);
            var img = borderGo.AddComponent<Image>();
            img.sprite = GetRoundedBorderSprite(radius);
            img.type = Image.Type.Sliced;
            img.color = borderColor;
            img.raycastTarget = false;

            var le = borderGo.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            StretchFull(borderGo.GetComponent<RectTransform>());
            return img;
        }

        public static Image CreateIcon(Transform parent, Sprite? sprite, Color color, float size)
        {
            var go = new GameObject("Icon");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            var le = go.AddComponent<LayoutElement>();
            le.preferredWidth = size;
            le.preferredHeight = size;
            le.minWidth = size;
            le.minHeight = size;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;
            return img;
        }

        public static GameObject CreateDivider(Transform parent, float height = 1f)
        {
            var div = CreatePanel("Divider", parent, DividerColor);
            var le = div.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;
            return div;
        }

        public static GameObject CreateCard(
            Transform parent,
            string name,
            Color? bg = null,
            int padding = 16,
            float spacing = 10f,
            Color? border = null,
            int radius = 12)
        {
            var card = CreateRoundedPanel(name, parent, bg ?? BgCard, border ?? BorderSubtle, radius);
            var vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(padding, padding, padding, padding);
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Do NOT add ContentSizeFitter here: cards live inside VerticalLayoutGroup which already controls height cleanly.
            var le = card.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;
            return card;
        }

        public static GameObject CreatePill(
            Transform parent,
            Font? font,
            string text,
            Color fillColor,
            Color borderColor,
            Color textColor,
            int fontSize = 12,
            float height = 28f,
            int paddingH = 12,
            int radius = 14,
            FontStyle style = FontStyle.Normal)
        {
            var pill = CreateRoundedPanel("Pill_" + text, parent, fillColor, borderColor, radius);
            var hlg = pill.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(paddingH, paddingH, 0, 0);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            var le = pill.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 0f;
            le.flexibleHeight = 0f;

            var t = CreateText(pill.transform, font, text, fontSize, style, textColor, TextAnchor.MiddleCenter, preferredHeight: height);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return pill;
        }

        public static GameObject CreateKeyValueRow(
            Transform parent,
            Font? font,
            string label,
            string value,
            Color valueColor,
            int fontSize = 12,
            FontStyle valueStyle = FontStyle.Bold)
        {
            var row = CreateHorizontalRow(parent, "KV_" + label, 6f, 20f);
            CreateText(row.transform, font, label, fontSize, FontStyle.Normal, TextMuted, TextAnchor.MiddleLeft, flexibleWidth: 1f, preferredHeight: 20f);
            var valTxt = CreateText(row.transform, font, value, fontSize, valueStyle, valueColor, TextAnchor.MiddleRight, preferredHeight: 20f);
            valTxt.textWrappingMode = TextWrappingModes.NoWrap;
            valTxt.overflowMode = TextOverflowModes.Overflow;
            return row;
        }

        public static GameObject CreateDropdownBox(
            Transform parent,
            Font? font,
            string label,
            string valueText,
            Action onClick)
        {
            var col = new GameObject("DropdownCol_" + label);
            col.transform.SetParent(parent, false);
            var colLe = col.AddComponent<LayoutElement>();
            colLe.flexibleWidth = 1f;
            colLe.flexibleHeight = 0f;
            colLe.preferredHeight = 68f;
            colLe.minHeight = 68f;

            var vlg = col.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateText(col.transform, font, label, 12, FontStyle.Normal, TextMuted, TextAnchor.MiddleLeft, preferredHeight: 18f);

            var box = CreateRoundedPanel("DropdownBtn_" + label, col.transform, BgCardDark, BorderLight, radius: 9);
            var boxLe = box.AddComponent<LayoutElement>();
            boxLe.preferredHeight = 44f;
            boxLe.minHeight = 44f;
            boxLe.flexibleWidth = 1f;
            boxLe.flexibleHeight = 0f;

            var btn = box.AddComponent<Button>();
            btn.targetGraphic = box.GetComponent<Image>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.22f, 1.25f, 1.32f, 1f);
            colors.pressedColor = new Color(0.88f, 0.92f, 0.98f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(() => onClick());

            var hlg = box.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 0, 0);
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            CreateText(box.transform, font, valueText, 14, FontStyle.Bold, TextPrimary, TextAnchor.MiddleLeft, flexibleWidth: 1f, preferredHeight: 40f);
            var chev = CreateText(box.transform, font, "⌄", 16, FontStyle.Bold, TextMuted, TextAnchor.MiddleRight, preferredHeight: 40f);
            var chevLe = chev.GetComponent<LayoutElement>() ?? chev.gameObject.AddComponent<LayoutElement>();
            chevLe.preferredWidth = 18f;
            chevLe.flexibleWidth = 0f;

            return col;
        }

        public static GameObject CreateKpiTile(Transform parent, Font? font, string label, string value, Color valueColor)
        {
            var tile = CreateRoundedPanel("Kpi_" + label, parent, BgCardDark, BorderSubtle, radius: 10);
            var le = tile.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;
            le.preferredHeight = 76f;
            le.minHeight = 76f;

            var vlg = tile.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 11, 11);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            CreateText(tile.transform, font, label, 11, FontStyle.Normal, TextMuted, TextAnchor.MiddleLeft, preferredHeight: 16f);
            CreateText(tile.transform, font, value, 21, FontStyle.Bold, valueColor, TextAnchor.MiddleLeft, preferredHeight: 28f);
            return tile;
        }

        public static GameObject CreateHorizontalRow(Transform parent, string name, float spacing = 8f, float preferredHeight = -1f)
        {
            var row = new GameObject(name);
            row.transform.SetParent(parent, false);
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            var le = row.AddComponent<LayoutElement>();
            le.flexibleHeight = 0f;
            if (preferredHeight > 0f)
            {
                le.preferredHeight = preferredHeight;
                le.minHeight = preferredHeight;
            }
            return row;
        }

        public static TextMeshProUGUI CreateText(
            Transform parent,
            Font? font,
            string content,
            int fontSize = 14,
            FontStyle style = FontStyle.Normal,
            Color? color = null,
            TextAnchor align = TextAnchor.MiddleLeft,
            float flexibleWidth = -1f,
            float preferredHeight = -1f)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            var tmpFont = GetDefaultTmpFont();
            if (tmpFont != null)
                text.font = tmpFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = MapFontStyle(style);
            text.color = color ?? TextPrimary;
            text.alignment = MapAlignment(align);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = true;
            text.raycastTarget = false;

            var le = go.AddComponent<LayoutElement>();
            le.flexibleHeight = 0f;
            if (flexibleWidth >= 0f) le.flexibleWidth = flexibleWidth;
            if (preferredHeight > 0f)
            {
                le.preferredHeight = preferredHeight;
                le.minHeight = preferredHeight;
            }

            return text;
        }

        public static Button CreateButton(
            Transform parent,
            Font? font,
            string label,
            Color bgColor,
            Action onClick,
            float preferredWidth = -1f,
            float preferredHeight = 36f,
            int fontSize = 13,
            bool interactable = true,
            Color? textColor = null,
            Color? borderColor = null,
            int radius = 8,
            Sprite? icon = null,
            float iconSize = 16f)
        {
            var go = CreateRoundedPanel("Btn_" + label, parent, interactable ? bgColor : AccentMuted, borderColor, radius);
            var le = go.AddComponent<LayoutElement>();
            if (preferredWidth > 0f)
            {
                le.preferredWidth = preferredWidth;
                le.minWidth = preferredWidth;
                le.flexibleWidth = 0f;
            }
            else
            {
                le.flexibleWidth = 1f;
            }
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            le.flexibleHeight = 0f;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            btn.interactable = interactable;
            if (interactable)
                btn.onClick.AddListener(() => onClick());

            var resolvedTextColor = textColor ?? (interactable ? Color.white : TextMuted);
            if (icon != null)
            {
                var hlg = go.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(10, 10, 0, 0);
                hlg.spacing = 6f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
                hlg.childAlignment = TextAnchor.MiddleCenter;

                CreateIcon(go.transform, icon, resolvedTextColor, iconSize);
                var txt = CreateText(go.transform, font, label, fontSize, FontStyle.Bold, resolvedTextColor, TextAnchor.MiddleCenter);
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                txt.overflowMode = TextOverflowModes.Overflow;
            }
            else
            {
                var txt = CreateText(go.transform, font, label, fontSize, FontStyle.Bold, resolvedTextColor, TextAnchor.MiddleCenter);
                StretchFull(txt.rectTransform);
            }
            return btn;
        }

        public static TMP_InputField CreateInputField(
            Transform parent,
            Font? font,
            string initialValue,
            string placeholder,
            Action<string> onValueChanged,
            float preferredHeight = 36f,
            float preferredWidth = -1f)
        {
            var go = CreateRoundedPanel("InputField", parent, BgCardDark, BorderLight, radius: 8);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;
            le.flexibleHeight = 0f;
            if (preferredWidth > 0f)
            {
                le.preferredWidth = preferredWidth;
                le.minWidth = preferredWidth;
                le.flexibleWidth = 0f;
            }
            else
            {
                le.flexibleWidth = 1f;
            }

            var textAreaGo = new GameObject("TextArea");
            textAreaGo.transform.SetParent(go.transform, false);
            var textAreaRect = textAreaGo.AddComponent<RectTransform>();
            textAreaRect.anchorMin = Vector2.zero;
            textAreaRect.anchorMax = Vector2.one;
            textAreaRect.offsetMin = new Vector2(12f, 4f);
            textAreaRect.offsetMax = new Vector2(-12f, -4f);
            textAreaGo.AddComponent<RectMask2D>();

            var ph = CreateText(textAreaGo.transform, font, placeholder, 13, FontStyle.Italic, TextDim, TextAnchor.MiddleLeft);
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            StretchFull(ph.rectTransform);

            var txt = CreateText(textAreaGo.transform, font, initialValue, 13, FontStyle.Normal, TextPrimary, TextAnchor.MiddleLeft);
            txt.richText = false;
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            StretchFull(txt.rectTransform);

            var input = go.AddComponent<TMP_InputField>();
            input.textViewport = textAreaRect;
            input.textComponent = txt;
            input.placeholder = ph;
            var tmpFont = GetDefaultTmpFont();
            if (tmpFont != null)
                input.fontAsset = tmpFont;
            input.text = initialValue;
            input.onValueChanged.AddListener(v => onValueChanged(v));
            return input;
        }

        public static (ScrollRect Scroll, RectTransform Content) CreateScrollView(Transform parent, int padding = 14)
        {
            var scrollGo = CreatePanel("ScrollView", parent, new Color(0f, 0f, 0f, 0f));
            var scrollLe = scrollGo.AddComponent<LayoutElement>();
            scrollLe.flexibleWidth = 1f;
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = 60f;

            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;

            var viewportGo = CreatePanel("Viewport", scrollGo.transform, Color.white);
            StretchFull(viewportGo.GetComponent<RectTransform>());
            var mask = viewportGo.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRect = contentGo.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(0f, 0f);

            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(padding, padding, padding, padding);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = contentGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewportGo.GetComponent<RectTransform>();
            scroll.content = contentRect;
            return (scroll, contentRect);
        }

        public static void CreateProgressBar(Transform parent, float ratio, Color fillColor, float height = 8f)
        {
            int r = Mathf.Clamp((int)(height * 0.5f), 2, 8);
            var bg = CreateRoundedPanel("ProgressBg", parent, new Color(0.118f, 0.161f, 0.231f, 1f), radius: r);
            var le = bg.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            le.flexibleHeight = 0f;

            float clamped = Mathf.Clamp01(ratio);
            if (clamped > 0.005f)
            {
                var fill = CreateRoundedPanel("ProgressFill", bg.transform, fillColor, radius: r);
                var rect = fill.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(clamped, 1f);
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }
        }

        public static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
