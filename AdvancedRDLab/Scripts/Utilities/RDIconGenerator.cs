#nullable enable
using System;
using UnityEngine;

namespace AdvancedRDLab.Utilities
{
    /// <summary>
    /// Generates a crisp 128x128 white flat-style Erlenmeyer Lab Flask + Bubbles Sprite
    /// matching Big Ambitions' clean monochrome icon style (used for BusinessType, Smartphone App, and R&D Skills).
    /// </summary>
    public static class RDIconGenerator
    {
        private static Sprite? _labFlaskSprite;
        private static Sprite? _diceSprite;
        private static Sprite? _gradCapSprite;
        private static Sprite? _uniAppTileSprite;
        private static Sprite? _rdAppTileSprite;

        /// <summary>
        /// 256x256 RLO/iOS-style rounded-square gradient app tile (warm amber-gold) with centered pure-white Graduation Cap.
        /// </summary>
        public static Sprite GetOrCreateUniversityAppIconSprite()
        {
            if (_uniAppTileSprite != null)
                return _uniAppTileSprite;

            _uniAppTileSprite = CreateAppTileSprite(
                "ARDL_AppTile_University",
                topColor: new Color(0.86f, 0.62f, 0.24f, 1f),
                bottomColor: new Color(0.67f, 0.43f, 0.14f, 1f),
                glyphScale: 0.56f,
                glyphEvaluator: EvaluateGradCapAlphaSmooth);
            return _uniAppTileSprite;
        }

        /// <summary>
        /// 256x256 RLO/iOS-style rounded-square gradient app tile (vibrant ocean blue) with centered pure-white Lab Flask.
        /// </summary>
        public static Sprite GetOrCreateRDManagerAppIconSprite()
        {
            if (_rdAppTileSprite != null)
                return _rdAppTileSprite;

            _rdAppTileSprite = CreateAppTileSprite(
                "ARDL_AppTile_RDManager",
                topColor: new Color(0.20f, 0.68f, 0.86f, 1f),
                bottomColor: new Color(0.11f, 0.42f, 0.66f, 1f),
                glyphScale: 0.58f,
                glyphEvaluator: EvaluateFlaskAlpha);
            return _rdAppTileSprite;
        }

        private static Sprite CreateAppTileSprite(
            string spriteName,
            Color topColor,
            Color bottomColor,
            float glyphScale,
            Func<float, float, float> glyphEvaluator)
        {
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = spriteName + "_Tex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            const float half = 0.90f;
            const float cornerR = 0.36f;

            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                float gradT = Mathf.Clamp01((ny + half) / (2f * half));
                Color tileCol = Color.Lerp(bottomColor, topColor, gradT);

                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;

                    // Rounded-square SDF (squircle look)
                    float dx = Mathf.Abs(nx) - (half - cornerR);
                    float dy = Mathf.Abs(ny) - (half - cornerR);
                    float ox = Mathf.Max(dx, 0f);
                    float oy = Mathf.Max(dy, 0f);
                    float sdf = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - cornerR;

                    float tileAlpha = Mathf.Clamp01((-sdf) / 0.025f);
                    if (tileAlpha <= 0.001f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Subtle top-edge sheen
                    float sheen = Mathf.Clamp01((ny - 0.35f) * 0.16f);
                    Color baseCol = new Color(
                        Mathf.Clamp01(tileCol.r + sheen),
                        Mathf.Clamp01(tileCol.g + sheen),
                        Mathf.Clamp01(tileCol.b + sheen),
                        tileAlpha);

                    // Centered crisp white glyph (2x2 supersampled for smooth edges)
                    float gx = nx / glyphScale;
                    float gy = ny / glyphScale;
                    float glyphAlpha = 0f;
                    if (Mathf.Abs(gx) <= 1.05f && Mathf.Abs(gy) <= 1.05f)
                    {
                        const float d = 0.012f;
                        glyphAlpha = 0.25f * (
                            glyphEvaluator(gx - d, gy - d) +
                            glyphEvaluator(gx + d, gy - d) +
                            glyphEvaluator(gx - d, gy + d) +
                            glyphEvaluator(gx + d, gy + d));
                    }

                    Color finalCol = Color.Lerp(baseCol, Color.white, glyphAlpha);
                    finalCol.a = tileAlpha;
                    pixels[y * size + x] = finalCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = spriteName;
            return sprite;
        }

        private static float EvaluateGradCapAlphaSmooth(float x, float y)
        {
            // Clean RLO-style flat graduation cap (wider mortarboard + curved skull cap + right tassel)
            float dx = Mathf.Abs(x) / 0.88f;
            float dy = Mathf.Abs(y - 0.18f) / 0.38f;
            bool inDiamond = (dx + dy) <= 1.0f;

            // Lower cap base (centered under mortarboard, cleanly separated by diagonal shadow gap)
            float topCut = 0.05f - Mathf.Abs(x) * 0.42f;
            float bottomCurve = -0.44f + 0.16f * (x * x) / (0.50f * 0.50f);
            bool inBase = Mathf.Abs(x) <= 0.48f && y <= topCut && y >= bottomCurve;

            // Right-side tassel hanging straight down from right corner
            bool inTasselStem = Mathf.Abs(x - 0.72f) <= 0.055f && y <= 0.14f && y >= -0.34f;
            bool inTasselTip = Dist(x, y, 0.72f, -0.36f) <= 0.085f;

            return (inDiamond || inBase || inTasselStem || inTasselTip) ? 1f : 0f;
        }

        public static Sprite GetOrCreateGradCapSprite()
        {
            if (_gradCapSprite != null)
                return _gradCapSprite;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ARDL_Icon_GradCap",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float alpha = EvaluateGradCapAlpha(nx, ny);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _gradCapSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _gradCapSprite.name = "ARDL_Sprite_GradCap";
            return _gradCapSprite;
        }

        private static float EvaluateGradCapAlpha(float x, float y)
        {
            // Top diamond mortarboard centered at (0, 0.22), width 0.86, height 0.38
            float dx = Mathf.Abs(x) / 0.86f;
            float dy = Mathf.Abs(y - 0.22f) / 0.36f;
            bool inDiamond = (dx + dy) <= 1.0f;

            // Lower cap skull / base band below diamond (y in [-0.36, 0.06], |x| <= 0.44, curved bottom)
            float curveBottom = -0.34f + 0.14f * (x * x) / (0.44f * 0.44f);
            bool inBase = y <= 0.06f && y >= curveBottom && Mathf.Abs(x) <= 0.44f;
            // Small gap between diamond and base for crisp silhouette
            bool inGap = y > 0.02f && y < 0.08f && (dx + dy) > 0.92f;

            // Tassel string on right side (x ~ 0.68, y from 0.16 down to -0.34) + tassel bulb
            bool inTasselLine = Mathf.Abs(x - 0.68f) <= 0.045f && y <= 0.16f && y >= -0.26f;
            bool inTasselBulb = Dist(x, y, 0.68f, -0.30f) <= 0.085f;

            return (inDiamond || (inBase && !inGap) || inTasselLine || inTasselBulb) ? 1f : 0f;
        }

        public static Sprite GetOrCreateDiceSprite()
        {
            if (_diceSprite != null)
                return _diceSprite;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ARDL_Icon_Dice",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float alpha = EvaluateDiceAlpha(nx, ny);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _diceSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _diceSprite.name = "ARDL_Sprite_Dice";
            return _diceSprite;
        }

        private static float EvaluateDiceAlpha(float x, float y)
        {
            // Rounded square outline + 5 crisp pips
            float half = 0.78f;
            float r = 0.24f;
            float dx = Mathf.Abs(x) - (half - r);
            float dy = Mathf.Abs(y) - (half - r);
            float ox = Mathf.Max(dx, 0f);
            float oy = Mathf.Max(dy, 0f);
            float sdf = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;

            float outer = Mathf.Clamp01((0.03f - sdf) / 0.06f);
            float inner = Mathf.Clamp01((-0.11f - sdf) / 0.06f);
            float border = Mathf.Clamp01(outer - inner);

            float pipR = 0.135f;
            float p1 = Mathf.Clamp01((pipR - Dist(x, y, 0f, 0f)) / 0.045f);
            float p2 = Mathf.Clamp01((pipR - Dist(x, y, -0.36f, 0.36f)) / 0.045f);
            float p3 = Mathf.Clamp01((pipR - Dist(x, y, 0.36f, 0.36f)) / 0.045f);
            float p4 = Mathf.Clamp01((pipR - Dist(x, y, -0.36f, -0.36f)) / 0.045f);
            float p5 = Mathf.Clamp01((pipR - Dist(x, y, 0.36f, -0.36f)) / 0.045f);

            float pips = Mathf.Max(p1, Mathf.Max(Mathf.Max(p2, p3), Mathf.Max(p4, p5)));
            return Mathf.Clamp01(Mathf.Max(border, pips));
        }

        public static Sprite GetOrCreateLabFlaskSprite()
        {
            if (_labFlaskSprite != null)
                return _labFlaskSprite;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ARDL_Icon_LabFlask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                // Normalized coordinates in [-1, 1]
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float alpha = EvaluateFlaskAlpha(nx, ny);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            _labFlaskSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            _labFlaskSprite.name = "ARDL_Sprite_LabFlask";
            return _labFlaskSprite;
        }

        private static float EvaluateFlaskAlpha(float x, float y)
        {
            float ax = Math.Abs(x);

            // 1. Top rim lip (rounded pill at y in [0.68, 0.80], |x| <= 0.28)
            bool inRim = y >= 0.68f && y <= 0.80f && ax <= 0.28f;

            // 2. Flask neck (y in [0.24, 0.70], |x| <= 0.16)
            bool inNeckOuter = y >= 0.24f && y <= 0.70f && ax <= 0.18f;
            bool inNeckInner = y >= 0.20f && y <= 0.68f && ax <= 0.08f;

            // 3. Conical flask body (y in [-0.74, 0.26])
            // Width tapers linearly from 0.18 at y=0.26 to 0.74 at y=-0.62, then rounded base to -0.74
            bool inBodyOuter = false;
            bool inBodyInner = false;
            if (y >= -0.74f && y <= 0.26f)
            {
                float t = (0.26f - y) / (0.26f - (-0.62f));
                t = Mathf.Clamp01(t);
                float halfWidth = Mathf.Lerp(0.18f, 0.72f, t);

                // Slight rounding at the very bottom corners
                if (y < -0.62f)
                {
                    float bt = (-0.62f - y) / 0.12f;
                    halfWidth -= bt * bt * 0.16f;
                }

                inBodyOuter = ax <= halfWidth;
                float innerHalfWidth = halfWidth - 0.10f;
                inBodyInner = y >= -0.64f && ax <= innerHalfWidth;
            }

            // 4. Liquid fill inside bottom half of flask (y in [-0.64, -0.18]) with two crisp bubble cutouts
            bool inLiquid = inBodyInner && y <= -0.18f;
            float b1 = Dist(x, y, -0.18f, -0.44f);
            float b2 = Dist(x, y, 0.20f, -0.34f);
            float b3 = Dist(x, y, 0.02f, -0.52f);
            bool inLiquidBubble = b1 < 0.08f || b2 < 0.065f || b3 < 0.055f;

            // 5. Rising bubbles floating above the liquid / neck
            bool floatingBubble = Dist(x, y, -0.04f, 0.02f) < 0.06f
                                  || Dist(x, y, 0.14f, -0.04f) < 0.045f
                                  || Dist(x, y, 0.06f, 0.44f) < 0.045f;

            bool solid = inRim
                         || (inNeckOuter && !inNeckInner)
                         || (inBodyOuter && !inBodyInner)
                         || (inLiquid && !inLiquidBubble)
                         || floatingBubble;

            return solid ? 1f : 0f;
        }

        private static float Dist(float x1, float y1, float x2, float y2)
        {
            float dx = x1 - x2;
            float dy = y1 - y2;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
