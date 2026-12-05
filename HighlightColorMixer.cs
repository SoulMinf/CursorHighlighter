using System;
using Microsoft.Xna.Framework;

namespace CursorHighlighter
{
    internal readonly struct HighlightColorInput
    {
        public readonly float Left;
        public readonly float Right;
        public readonly bool Ctrl;
        public readonly bool Shift;

        public HighlightColorInput(float left, float right, bool ctrl, bool shift)
        {
            Left = left;
            Right = right;
            Ctrl = ctrl;
            Shift = shift;
        }
    }

    internal readonly struct HighlightColorResult
    {
        public readonly Color Color;
        public readonly float Intensity;

        public HighlightColorResult(Color color, float intensity)
        {
            Color = color;
            Intensity = intensity;
        }
    }

    internal static class HighlightColorMixer
    {
        public static HighlightColorResult Mix(CursorHighlighterConfig cfg, in HighlightColorInput input)
        {
            float clickI = MathF.Max(input.Left, input.Right);
            bool idleEnabled = cfg.IdleToggle;

            if (clickI <= 0f)
                return idleEnabled ? new HighlightColorResult(cfg.IdleColor, 1f) : new HighlightColorResult(default, 0f);

            Color click = TryMixModifiers(cfg, input, out Color modifierColor) ? modifierColor : MixMouseButtons(cfg, input);

            if (!idleEnabled)
                return new HighlightColorResult(click, clickI);

            return new HighlightColorResult(Color.Lerp(cfg.IdleColor, click, clickI), 1f);
        }

        private static bool TryMixModifiers(CursorHighlighterConfig cfg, in HighlightColorInput input, out Color result)
        {
            ColorAccumulator acc = default;

            if (cfg.CtrlToggle && input.Ctrl)
                acc.Add(cfg.CtrlColor, 1f);
            if (cfg.ShiftToggle && input.Shift)
                acc.Add(cfg.ShiftColor, 1f);

            result = acc.IsEmpty ? default : acc.Result;
            return !acc.IsEmpty;
        }

        private static Color MixMouseButtons(CursorHighlighterConfig cfg, in HighlightColorInput input)
        {
            ColorAccumulator acc = default;
            acc.Add(cfg.LeftClickColor, input.Left);
            acc.Add(cfg.RightClickColor, input.Right);

            return acc.IsEmpty ? cfg.LeftClickColor : acc.Result;
        }

        private struct ColorAccumulator
        {
            private float _r, _g, _b, _weight;

            public bool IsEmpty => _weight <= 0f;

            public void Add(Color c, float weight)
            {
                if (weight <= 0f)
                    return;

                _r += c.R * weight;
                _g += c.G * weight;
                _b += c.B * weight;
                _weight += weight;
            }

            public Color Result => new Color(
                (int)(_r / _weight + 0.5f),
                (int)(_g / _weight + 0.5f),
                (int)(_b / _weight + 0.5f));
        }
    }
}