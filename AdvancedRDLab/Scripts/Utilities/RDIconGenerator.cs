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
