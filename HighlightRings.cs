using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;

namespace CursorHighlighter
{
    internal static class HighlightRings
    {
        // Ring parameters
        private const float Duration = 0.6f;
        private const float StartScale = 0.4f;
        private const float EndScale = 1.8f;
        private const float ThicknessRatio = 0.3f;
        private const int MaxRings = 64;

        private struct Ring
        {
            public Vector2 Position;
            public Color Color;
            public float Age;
        }

        private static readonly List<Ring> Rings = new List<Ring>();

        private static Texture2D[] _cache = new Texture2D[128];
        private static int _cacheBlock = -1;
        private static int _cacheThickness = -1;
        private static bool _cacheSmooth;

        public static bool HasRings => Rings.Count > 0;

        public static void Clear() => Rings.Clear();

        public static void Spawn(Vector2 position, Color color)
        {
            if (Rings.Count >= MaxRings)
                Rings.RemoveAt(0);

            Rings.Add(new Ring { Position = position, Color = color, Age = 0f });
        }

        public static void Update(float dt)
        {
            for (int i = Rings.Count - 1; i >= 0; i--)
            {
                Ring ring = Rings[i];
                ring.Age += dt;

                if (ring.Age >= Duration)
                    Rings.RemoveAt(i);
                else
                    Rings[i] = ring;
            }
        }

        public static void Draw(SpriteBatch sb, GraphicsDevice device, CursorHighlighterConfig cfg, int block)
        {
            if (Rings.Count == 0)
                return;

            bool smooth = cfg.Smoothing;
            int thickness = Math.Max(1, (int)MathF.Round(Math.Max(2f, cfg.Radius * ThicknessRatio) / block));
            EnsureCache(block, thickness, smooth);

            for (int i = 0; i < Rings.Count; i++)
            {
                Ring ring = Rings[i];
                float t = ring.Age / Duration;

                float alpha = 1f - t * t * (3f - 2f * t);
                if (alpha < 0.01f)
                    continue;

                float grow = 1f - (1f - t) * (1f - t);
                float radiusPx = cfg.Radius * MathHelper.Lerp(StartScale, EndScale, grow);

                int outer = Math.Max(thickness + 1, (int)MathF.Round(radiusPx / block));
                Texture2D tex = GetTexture(device, outer, thickness, smooth);

                Color color = CursorHighlighterSystem.ToDrawColor(cfg, ring.Color, alpha);

                float halfPx = outer * block;
                Vector2 topLeft = new Vector2(ring.Position.X - halfPx, ring.Position.Y - halfPx);

                sb.Draw(tex, topLeft, null, color, 0f, Vector2.Zero, block, SpriteEffects.None, 0f);
            }
        }

        public static void Unload()
        {
            var textures = new List<Texture2D>();
            for (int i = 0; i < _cache.Length; i++)
            {
                if (_cache[i] != null)
                    textures.Add(_cache[i]);
            }

            Array.Clear(_cache, 0, _cache.Length);
            Rings.Clear();

            Main.QueueMainThreadAction(() =>
            {
                foreach (Texture2D t in textures)
                    t.Dispose();
            });
        }

        private static void EnsureCache(int block, int thickness, bool smooth)
        {
            if (_cacheBlock == block && _cacheThickness == thickness && _cacheSmooth == smooth)
                return;

            for (int i = 0; i < _cache.Length; i++)
            {
                _cache[i]?.Dispose();
                _cache[i] = null;
            }

            _cacheBlock = block;
            _cacheThickness = thickness;
            _cacheSmooth = smooth;
        }

        private static Texture2D GetTexture(GraphicsDevice device, int outer, int thickness, bool smooth)
        {
            if (outer >= _cache.Length)
                Array.Resize(ref _cache, outer + 32);

            Texture2D tex = _cache[outer];
            if (tex != null && !tex.IsDisposed)
                return tex;

            tex = HighlightTextures.BuildRing(device, outer, thickness, smooth);
            _cache[outer] = tex;
            return tex;
        }
    }
}