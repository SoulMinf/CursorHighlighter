using Microsoft.Xna.Framework;
using System;
using System.ComponentModel;
using Newtonsoft.Json;
using Terraria.ModLoader.Config;

namespace CursorHighlighter
{
    public class CursorHighlighterConfig : ModConfig
    {
        public override ConfigScope Mode => ConfigScope.ClientSide;

        public static CursorHighlighterConfig Instance { get; private set; }

        public override void OnLoaded() => Instance = this;

        public override void OnChanged() => Instance = this;

        public enum HighlightStyle
        {
            [LabelKey("$Mods.CursorHighlighter.Switch.Style.Circle")]
            Circle,

            [LabelKey("$Mods.CursorHighlighter.Switch.Style.Ring")]
            Ring
        }

        public enum HighlightRenderMode
        {
            [LabelKey("$Mods.CursorHighlighter.Switch.Negative.Normal")]
            Normal,

            [LabelKey("$Mods.CursorHighlighter.Switch.Negative.Invert")]
            Invert,

            [LabelKey("$Mods.CursorHighlighter.Switch.Negative.ColoredInvert")]
            ColoredInvert
        }



        [Header("$Mods.CursorHighlighter.Headers.General")]

        // Toggle
        [LabelKey("$Mods.CursorHighlighter.General.Toggle")]
        [DefaultValue(true)]
        public bool Toggle;

        // Circle radius
        [LabelKey("$Mods.CursorHighlighter.General.Radius")]
        [DefaultValue(30)]
        [Range(10, 60)]
        [Increment(2)]
        [Slider]
        public int Radius;

        // Transparency
        [LabelKey("$Mods.CursorHighlighter.General.Transparency")]
        [DefaultValue(6)]
        [Range(1, 10)]
        [Slider]
        public int Transparency;
        [JsonIgnore]
        public float FTransparency => Transparency / 10f;


        // Negative
        [LabelKey("$Mods.CursorHighlighter.General.RenderMode")]
        [DefaultValue(HighlightRenderMode.Normal)]
        public HighlightRenderMode RenderMode;


        // Style
        [LabelKey("$Mods.CursorHighlighter.General.Style")]
        [DefaultValue(HighlightStyle.Circle)]
        public HighlightStyle Style;

        [Header("$Mods.CursorHighlighter.Headers.Additional")]

        // Smoothing
        [LabelKey("$Mods.CursorHighlighter.General.Smoothing.Label")]
        [TooltipKey("$Mods.CursorHighlighter.General.Smoothing.Tooltip")]
        [DefaultValue(true)]
        public bool Smoothing;

        // Pixelation
        [LabelKey("$Mods.CursorHighlighter.General.Pixelation.Label")]
        [TooltipKey("$Mods.CursorHighlighter.General.Pixelation.Tooltip")]
        [DefaultValue(true)]
        public bool Pixelation;

        //Pixelation level
        [LabelKey("$Mods.CursorHighlighter.General.Pixelation.Level")]
        [DefaultValue(3)]
        [Range(2, 6)]
        [Slider]
        public int PixelationLevel;

        // Fade out
        [LabelKey("$Mods.CursorHighlighter.General.FadeOut.Label")]
        [TooltipKey("$Mods.CursorHighlighter.General.FadeOut.Tooltip")]
        [DefaultValue(false)]
        public bool FadeOut;

        // Fade out duration
        [LabelKey("$Mods.CursorHighlighter.General.FadeOut.FadeDuration")]
        [Range(1, 10)]
        [DefaultValue(2)]
        [Slider]
        public int FadeDuration;
        [JsonIgnore]
        public float FFadeDuration => FadeDuration / 10f;




        [Header("$Mods.CursorHighlighter.Headers.Color")]

        [LabelKey("$Mods.CursorHighlighter.Color.LMBColor")]
        [DefaultValue(typeof(Color), "255, 220, 0, 255")]
        [ColorNoAlpha]
        public Color LeftClickColor;

        [LabelKey("$Mods.CursorHighlighter.Color.RMBColor")]
        [DefaultValue(typeof(Color), "0, 140, 255, 255")]
        [ColorNoAlpha]
        public Color RightClickColor;

        // CTRL
        [LabelKey("$Mods.CursorHighlighter.Color.Ctrl.Label")]
        [DefaultValue(true)]
        public bool CtrlToggle;

        [LabelKey("$Mods.CursorHighlighter.Color.Ctrl.CtrlColor")]
        [DefaultValue(typeof(Color), "255, 40, 40, 255")]
        [ColorNoAlpha]
        public Color CtrlColor;

        // SHIFT
        [LabelKey("$Mods.CursorHighlighter.Color.Shift.Label")]
        [DefaultValue(true)]
        public bool ShiftToggle;

        [LabelKey("$Mods.CursorHighlighter.Color.Shift.ShiftColor")]
        [DefaultValue(typeof(Color), "170, 70, 255, 255")]
        [ColorNoAlpha]
        public Color ShiftColor;

        // Idle
        [LabelKey("$Mods.CursorHighlighter.Color.Idle.Label")]
        [TooltipKey("$Mods.CursorHighlighter.Color.Idle.Tooltip")]
        [DefaultValue(false)]
        public bool IdleToggle;

        [LabelKey("$Mods.CursorHighlighter.Color.Idle.Color")]
        [DefaultValue(typeof(Color), "255, 255, 255, 255")]
        [ColorNoAlpha]
        public Color IdleColor;
    }
}