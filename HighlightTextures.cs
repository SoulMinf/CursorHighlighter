using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace CursorHighlighter
{
    internal static class HighlightTextures
    {
        private static Color[] _scratch = Array.Empty<Color>();

        private static Color[] GetScratch(int count)
        {
            if (_scratch.Length < count)
                _scratch = new Color[count];

            return _scratch;
        }

        private static Color Alpha(float a)
        {
            byte b = (byte)(a * 255f + 0.5f);
            return new Color(b, b, b, b);
        }

        public static Texture2D BuildCircle(GraphicsDevice device, int size, bool smooth)
        {
            int count = size * size;
            Color[] data = GetScratch(count);

            float half = size * 0.5f;
            float halfSq = half * half;
            float insideSq = (half - 1f) * (half - 1f);

            for (int y = 0; y < size; y++)
            {
                float dy = y + 0.5f - half;
                float dySq = dy * dy;
                int row = y * size;

                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float distSq = dx * dx + dySq;

                    Color c;
                    if (smooth)
                    {
                        if (distSq <= insideSq)
                            c = Color.White;
                        else if (distSq >= halfSq)
                            c = Color.Transparent;
                        else
                            c = Alpha(half - MathF.Sqrt(distSq));
                    }
                    else
                    {
                        c = distSq <= halfSq ? Color.White : Color.Transparent;
                    }

                    data[row + x] = c;
                }
            }

            var tex = new Texture2D(device, size, size);
            tex.SetData(data, 0, count);
            return tex;
        }

        public static Texture2D BuildRing(GraphicsDevice device, int outer, int thickness, bool smooth)
        {
            int size = outer * 2;
            int count = size * size;
            Color[] data = GetScratch(count);

            float outerR = outer;
            float innerR = Math.Max(0, outer - thickness);

            float outerSq = outerR * outerR;
            float innerSq = innerR * innerR;
            float fullOuterSq = (outerR - 1f) * (outerR - 1f);
            float fullInnerSq = (innerR + 1f) * (innerR + 1f);

            for (int y = 0; y < size; y++)
            {
                float dy = y + 0.5f - outerR;
                float dySq = dy * dy;
                int row = y * size;

                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - outerR;
                    float distSq = dx * dx + dySq;

                    Color c;
                    if (smooth)
                    {
                        if (distSq >= outerSq || distSq <= innerSq)
                            c = Color.Transparent;
                        else if (distSq <= fullOuterSq && distSq >= fullInnerSq)
                            c = Color.White;
                        else
                        {
                            float dist = MathF.Sqrt(distSq);
                            c = Alpha(MathHelper.Clamp(outerR - dist, 0f, 1f) * MathHelper.Clamp(dist - innerR, 0f, 1f));
                        }
                    }
                    else
                    {
                        c = (distSq <= outerSq && distSq >= innerSq) ? Color.White : Color.Transparent;
                    }

                    data[row + x] = c;
                }
            }

            var tex = new Texture2D(device, size, size);
            tex.SetData(data, 0, count);
            return tex;
        }
    }
}