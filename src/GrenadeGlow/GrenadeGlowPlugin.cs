using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GrenadeGlow
{
    internal enum GlowColour
    {
        Orange,
        Red,
        Yellow,
        Green,
        Cyan,
        Blue,
        Purple,
        Pink,
        White,
        Custom
    }

    /// <summary>Thrown grenades glow until they go off. Visual only: bots do not react to it.</summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class GrenadeGlowPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.mybutthasarash.grenadeglow";
        public const string PluginName = "Grenade Glow";

        /// <summary>Must match the csproj's Version. Two places, and they have to agree.</summary>
        public const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> Everyone;
        private static ConfigEntry<float> _othersRange;
        private static ConfigEntry<GlowColour> _color;
        private static ConfigEntry<Color> _customColor;
        private static ConfigEntry<bool> _rgbMode;
        private static ConfigEntry<float> _brightness;
        private static ConfigEntry<float> _haloSize;
        private static ConfigEntry<bool> _light;
        private static ConfigEntry<bool> _throughWalls;
        private static GlowLook _look;

        private readonly HotReloadTeardown _teardown = new HotReloadTeardown();

        private void Awake()
        {
            Log = Logger;

            Enabled = Config.Bind("1. General", "Glowing grenades", true,
                "Thrown grenades glow until they go off. Applies from the next throw.");
            Everyone = Config.Bind("1. General", "Glow for everyone", true,
                "Bots' and other players' grenades glow too, when they are near you. Off: only grenades you throw. Applies from the next throw.");
            _othersRange = Config.Bind("1. General", "Range for other grenades (metres)", 25f, new ConfigDescription(
                "How near someone else's grenade must be to glow. Your own glow at any distance.",
                new AcceptableValueRange<float>(5f, 100f)));

            _throughWalls = Config.Bind("1. General", "See through walls", true,
                "The glow shows through walls and other cover. Off: whatever hides the grenade hides the glow.");

            _color = Config.Bind("2. Look", "Indicator colour", GlowColour.Orange,
                "Colour of the glow. Custom uses the colour picked under Custom colour.");
            _customColor = Config.Bind("2. Look", "Custom colour", new Color(1f, 0.42f, 0.06f, 1f),
                "Used when Indicator colour is set to Custom.");
            _rgbMode = Config.Bind("2. Look", "RGB mode", false,
                "The glow runs quickly through every colour until the grenade goes off. Overrides Indicator colour.");
            _brightness = Config.Bind("2. Look", "Brightness", 1.5f, new ConfigDescription(
                "How strong the glow is.", new AcceptableValueRange<float>(0.1f, 5f)));
            _haloSize = Config.Bind("2. Look", "Halo size (metres)", 0.18f, new ConfigDescription(
                "Radius of the soft glow around the grenade. 0 leaves only the grenade itself glowing.",
                new AcceptableValueRange<float>(0f, 0.6f)));
            _light = Config.Bind("2. Look", "Illumination", true,
                "Thrown grenades light up the ground and walls near them. Off: they still glow, but cast no light.");

            _look = ReadLook();
            Config.SettingChanged += OnSettingChanged;
            _teardown.Add(() => Config.SettingChanged -= OnSettingChanged);

            Harmony harmony = new Harmony(PluginGuid);
            _teardown.Add(GlowEffect.RemoveAll);
            _teardown.Add(harmony.UnpatchSelf);
            try
            {
                Patches.Apply(harmony);
            }
            catch (Exception e)
            {
                harmony.UnpatchSelf();
                Logger.LogError(PluginName + " " + PluginVersion
                                + " could not apply its patches, so the game is unmodified: " + e);
                return;
            }

            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded.");
        }

        private void OnDestroy() => _teardown.Run(Logger);

        internal static GlowLook Look() => _look;

        private static void OnSettingChanged(object sender, SettingChangedEventArgs change) => _look = ReadLook();

        private static GlowLook ReadLook() => new GlowLook
        {
            Color = ColorOf(_color.Value),
            Brightness = _brightness.Value,
            HaloRadius = _haloSize.Value,
            Light = _light.Value,
            ThroughWalls = _throughWalls.Value,
            Rgb = _rgbMode.Value,
            OthersRange = _othersRange.Value
        };

        private static Color ColorOf(GlowColour colour)
        {
            switch (colour)
            {
                case GlowColour.Red: return Rgb(1f, 0.05f, 0.03f);
                case GlowColour.Yellow: return Rgb(1f, 0.85f, 0.08f);
                case GlowColour.Green: return Rgb(0.1f, 1f, 0.15f);
                case GlowColour.Cyan: return Rgb(0.05f, 0.9f, 1f);
                case GlowColour.Blue: return Rgb(0.08f, 0.25f, 1f);
                case GlowColour.Purple: return Rgb(0.55f, 0.1f, 1f);
                case GlowColour.Pink: return Rgb(1f, 0.15f, 0.6f);
                case GlowColour.White: return Rgb(1f, 1f, 1f);
                case GlowColour.Custom: return _customColor.Value;
                default: return Rgb(1f, 0.42f, 0.06f);
            }
        }

        private static Color Rgb(float r, float g, float b) => new Color { r = r, g = g, b = b, a = 1f };
    }
}
