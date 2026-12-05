using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Terraria;
using Terraria.ModLoader;
using static CursorHighlighter.CursorHighlighterConfig;

namespace CursorHighlighter
{
    public class CursorHighlighterSystem : ModSystem
    {
        private const int WhiteThreshold = 200; // Negative white color edge
        private const int MenuKeyRefreshTicks = 60;

        private static float _leftFade;
        private static float _rightFade;
        private static long _lastTicks;

        private static bool _leftClick; // Left button state on the previous frame
        private static bool _rightClick; // Right button state on the previous frame

        public static ModKeybind ToggleHotkey;
        public static ModKeybind CycleModeHotkey;

        private static Texture2D _tex;
        private static int _texRadius = -1;
        private static int _texBlock = -1;
        private static bool _texSmooth;

        private static bool _toggleWasDown;
        private static bool _cycleWasDown;

        private static Keys[] _toggleKeys = Array.Empty<Keys>();
        private static Keys[] _cycleKeys = Array.Empty<Keys>();
        private static int _menuKeyTimer;

        private static readonly BlendState InvertBlend = new BlendState
        {
            ColorSourceBlend = Blend.InverseDestinationColor,
            ColorDestinationBlend = Blend.InverseSourceAlpha,
            ColorBlendFunction = BlendFunction.Add,
            AlphaSourceBlend = Blend.Zero,
            AlphaDestinationBlend = Blend.One,
            AlphaBlendFunction = BlendFunction.Add
        };

        public override void Load()
        {
            if (Main.dedServ)
                return;

            ToggleHotkey = KeybindLoader.RegisterKeybind(Mod, "ToggleHighlight", 0);
            CycleModeHotkey = KeybindLoader.RegisterKeybind(Mod, "CycleRenderMode", 0);

            Main.OnPostDraw += OnPostDraw;
        }

        public override void Unload()
        {
            if (Main.dedServ)
                return;

            Main.OnPostDraw -= OnPostDraw;
            HighlightRings.Unload();

            var tex = _tex;
            _tex = null;

            Main.QueueMainThreadAction(() => tex?.Dispose());
        }

        public override void PostUpdateInput()
        {
            if (Main.dedServ)
                return;

            var cfg = ModContent.GetInstance<CursorHighlighterConfig>();
            if (cfg == null)
                return;

            bool togglePressed = ToggleHotkey.JustPressed;
            bool cyclePressed = CycleModeHotkey.JustPressed;

            if (Main.gameMenu)
            {
                if (--_menuKeyTimer <= 0)
                {
                    _toggleKeys = ParseKeys(ToggleHotkey);
                    _cycleKeys = ParseKeys(CycleModeHotkey);
                    _menuKeyTimer = MenuKeyRefreshTicks;
                }

                bool toggleDown = false;
                bool cycleDown = false;

                if (_toggleKeys.Length > 0 || _cycleKeys.Length > 0)
                {
                    KeyboardState kb = Keyboard.GetState();
                    toggleDown = AnyDown(kb, _toggleKeys);
                    cycleDown = AnyDown(kb, _cycleKeys);
                }

                if (toggleDown && !_toggleWasDown)
                    togglePressed = true;
                if (cycleDown && !_cycleWasDown)
                    cyclePressed = true;

                _toggleWasDown = toggleDown;
                _cycleWasDown = cycleDown;
            }
            else
            {
                _toggleWasDown = false;
                _cycleWasDown = false;
                _menuKeyTimer = 0;
            }

            if (togglePressed)
            {
                cfg.Toggle = !cfg.Toggle;
                cfg.SaveChanges();
            }

            if (cyclePressed)
            {
                int next = ((int)cfg.RenderMode + 1) % 3;
                cfg.RenderMode = (HighlightRenderMode)next;
                cfg.SaveChanges();
            }
        }

        private static Keys[] ParseKeys(ModKeybind bind)
        {
            var result = new List<Keys>();

            foreach (string key in bind.GetAssignedKeys())
            {
                if (Enum.TryParse(key, true, out Keys k))
                    result.Add(k);
            }

            return result.ToArray();
        }

        private static bool AnyDown(KeyboardState kb, Keys[] keys)
        {
            for (int i = 0; i < keys.Length; i++)
            {
                if (kb.IsKeyDown(keys[i]))
                    return true;
            }

            return false;
        }

        private static void ResetFade()
        {
            _leftFade = 0f;
            _rightFade = 0f;
            _lastTicks = 0;
            _leftClick = false;
            _rightClick = false;
            HighlightRings.Clear();
        }

        private static float StepFade(float value, bool pressed, float dt, bool fadeEnabled, float fadeDuration)
        {
            if (pressed)
                return 1f;
            if (!fadeEnabled || value <= 0f)
                return 0f;
            return MathF.Max(0f, value - dt / fadeDuration);
        }

        private static void OnPostDraw(GameTime gameTime)
        {
            Main main = Main.instance;
            if (main == null || !main.IsActive)
            {
                ResetFade();
                return;
            }

            var cfg = ModContent.GetInstance<CursorHighlighterConfig>();
            if (cfg == null || !cfg.Toggle)
            {
                ResetFade();
                return;
            }

            var mouse = Mouse.GetState();
            bool left = mouse.LeftButton == ButtonState.Pressed;
            bool right = mouse.RightButton == ButtonState.Pressed;

            if (!left && !right && !cfg.IdleToggle && _leftFade <= 0f && _rightFade <= 0f && !HighlightRings.HasRings)
            {
                _leftClick = false;
                _rightClick = false;
                _lastTicks = 0;
                return;
            }

            long now = Stopwatch.GetTimestamp();
            float dt = _lastTicks == 0 ? 0f : MathF.Min((now - _lastTicks) / (float)Stopwatch.Frequency, 0.1f);
            _lastTicks = now;

            if (cfg.Style == HighlightStyle.Ring)
            {
                DrawRingStyle(cfg, mouse, left, right, dt);
                return;
            }

            if (HighlightRings.HasRings)
                HighlightRings.Clear();

            _leftClick = left;
            _rightClick = right;

            float fadeDuration = cfg.FFadeDuration;
            _leftFade = StepFade(_leftFade, left, dt, cfg.FadeOut, fadeDuration);
            _rightFade = StepFade(_rightFade, right, dt, cfg.FadeOut, fadeDuration);

            if (_leftFade <= 0f && _rightFade <= 0f && !cfg.IdleToggle)
            {
                _lastTicks = 0;
                return;
            }

            var device = main.GraphicsDevice;
            if (device == null)
                return;

            float leftI = _leftFade * _leftFade;
            float rightI = _rightFade * _rightFade;

            HighlightColorResult result = HighlightColorMixer.Mix(cfg, GetColorInput(cfg, leftI, rightI));
            if (result.Intensity <= 0f)
                return;

            int block = GetBlock(cfg);
            EnsureTexture(device, cfg.Radius, cfg.Smoothing, block);

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, GetBlend(cfg), SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);
            DrawCircleAtCursor(mouse, ToDrawColor(cfg, result.Color, result.Intensity), block);
            Main.spriteBatch.End();
        }

        // Ring style: a ring per press + (optionally) a constant circle on top of the rings
        private static void DrawRingStyle(CursorHighlighterConfig cfg, MouseState mouse, bool left, bool right, float dt)
        {
            _leftFade = 0f;
            _rightFade = 0f;

            bool leftJust = left && !_leftClick;
            bool rightJust = right && !_rightClick;
            _leftClick = left;
            _rightClick = right;

            HighlightRings.Update(dt);

            if (leftJust || rightJust)
            {
                HighlightColorResult spawn = HighlightColorMixer.Mix(cfg, GetColorInput(cfg, leftJust ? 1f : 0f, rightJust ? 1f : 0f));
                HighlightRings.Spawn(new Vector2(mouse.X, mouse.Y), spawn.Color);
            }

            if (!HighlightRings.HasRings && !cfg.IdleToggle)
            {
                _lastTicks = 0;
                return;
            }

            var device = Main.instance.GraphicsDevice;
            if (device == null)
                return;

            int block = GetBlock(cfg);

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, GetBlend(cfg), SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone, null, Matrix.Identity);

            HighlightRings.Draw(Main.spriteBatch, device, cfg, block);

            if (cfg.IdleToggle)
            {
                EnsureTexture(device, cfg.Radius, cfg.Smoothing, block);
                DrawCircleAtCursor(mouse, ToDrawColor(cfg, cfg.IdleColor, 1f), block);
            }

            Main.spriteBatch.End();
        }

        private static int GetBlock(CursorHighlighterConfig cfg)
        {
            return cfg.Pixelation ? Math.Max(2, cfg.PixelationLevel) : 1;
        }

        private static BlendState GetBlend(CursorHighlighterConfig cfg)
        {
            return cfg.RenderMode == HighlightRenderMode.Normal ? BlendState.AlphaBlend : InvertBlend;
        }

        private static void DrawCircleAtCursor(MouseState mouse, Color color, int block)
        {
            float drawnSize = _tex.Width * block;
            Vector2 topLeft = new Vector2(mouse.X - drawnSize * 0.5f, mouse.Y - drawnSize * 0.5f);
            Main.spriteBatch.Draw(_tex, topLeft, null, color, 0f, Vector2.Zero, block, SpriteEffects.None, 0f);
        }

        internal static Color ToDrawColor(CursorHighlighterConfig cfg, Color color, float intensity)
        {
            switch (cfg.RenderMode)
            {
                case HighlightRenderMode.Invert:
                    return Color.White * intensity;

                case HighlightRenderMode.ColoredInvert:
                    return Premultiply(color, GetInvertTransparency(cfg, color) * intensity);

                default: // Normal
                    return Premultiply(color, cfg.FTransparency) * intensity;
            }
        }

        // Overcoming the Math barrier of negative on the average transparency value
        internal static float GetInvertTransparency(CursorHighlighterConfig cfg, Color color)
        {
            int level = cfg.Transparency;

            if (level == 5 && IsNearWhite(color))
                level--;

            return level / 10f;
        }

        private static bool IsNearWhite(Color c)
        {
            return c.R >= WhiteThreshold && c.G >= WhiteThreshold && c.B >= WhiteThreshold;
        }

        private static HighlightColorInput GetColorInput(CursorHighlighterConfig cfg, float leftI, float rightI)
        {
            bool ctrl = false;
            bool shift = false;

            if ((leftI > 0f || rightI > 0f) && (cfg.CtrlToggle || cfg.ShiftToggle))
            {
                KeyboardState kb = Keyboard.GetState();
                ctrl = kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl);
                shift = kb.IsKeyDown(Keys.LeftShift) || kb.IsKeyDown(Keys.RightShift);
            }

            return new HighlightColorInput(leftI, rightI, ctrl, shift);
        }

        internal static Color Premultiply(Color c, float intensity)
        {
            float a = MathHelper.Clamp(c.A / 255f * intensity, 0f, 1f);
            return new Color(c.R / 255f * a, c.G / 255f * a, c.B / 255f * a, a);
        }

        private static void EnsureTexture(GraphicsDevice device, int radius, bool smooth, int block)
        {
            if (_tex != null && !_tex.IsDisposed && _texRadius == radius && _texSmooth == smooth && _texBlock == block)
                return;

            _tex?.Dispose();

            int size = (int)Math.Ceiling(radius * 2f / block);

            if ((size & 1) != 0)
                size++;

            size = Math.Max(2, size);

            _tex = HighlightTextures.BuildCircle(device, size, smooth);

            _texRadius = radius;
            _texSmooth = smooth;
            _texBlock = block;
        }
    }
}