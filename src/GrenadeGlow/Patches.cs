using System;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using EFT.CameraControl;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace GrenadeGlow
{
    internal static class Patches
    {
        internal static void Apply(Harmony harmony)
        {
            // Every thrown grenade passes through here: smoke and stun grenades call it as their base.
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(Grenade), nameof(Grenade.Init), new[]
                {
                    typeof(GrenadeSettings), typeof(string), typeof(ThrowWeap), typeof(float),
                    typeof(IBallisticsCalculator), typeof(bool)
                }),
                postfix: new HarmonyMethod(typeof(Patches), nameof(Thrown)));

            // Other grenades are destroyed when they go off and take the glow with them. A smoke
            // grenade stays in the world.
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(SmokeGrenade), nameof(SmokeGrenade.OnExplosion)),
                postfix: new HarmonyMethod(typeof(Patches), nameof(SmokeStarted)));
        }

        // An exception here would break the throw itself, so none may leave.
        private static void Thrown(Grenade __instance, string profileId, bool isBeingPlanted)
        {
            try
            {
                if (!GrenadeGlowPlugin.Enabled.Value || isBeingPlanted || !Wanted(profileId))
                {
                    return;
                }

                if (GlowEffect.Attach(__instance.gameObject, GrenadeGlowPlugin.Look, PlayerCamera) == null)
                {
                    GrenadeGlowPlugin.Log.LogWarning("Shader Hidden/Internal-Colored not found, so grenades cannot glow.");
                }
            }
            catch (Exception e)
            {
                GrenadeGlowPlugin.Log.LogError("Could not add the glow to a grenade: " + e);
            }
        }

        private static void SmokeStarted(SmokeGrenade __instance)
        {
            GlowEffect glow = __instance.GetComponentInChildren<GlowEffect>();
            if (glow != null)
            {
                UnityEngine.Object.Destroy(glow.gameObject);
            }
        }

        private static bool Wanted(string profileId)
        {
            // Smoke already on the ground when a player joins has no thrower.
            if (string.IsNullOrEmpty(profileId))
            {
                return false;
            }

            if (GrenadeGlowPlugin.Whose.Value == GlowOwner.Everyone)
            {
                return true;
            }

            Player me = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance.MainPlayer : null;
            return me != null && me.ProfileId == profileId;
        }

        private static Camera PlayerCamera() => CameraManager.Instance.Camera;
    }
}
