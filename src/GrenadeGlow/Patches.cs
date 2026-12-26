using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using EFT;
using EFT.CameraControl;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace GrenadeGlow
{
    /// <summary>Every patch, under the mod's own Harmony id. SPT 5.0 requires patches to be ModulePatch.</summary>
    public abstract class GrenadeGlowPatch : ModulePatch
    {
        protected GrenadeGlowPatch() : base(GrenadeGlowPlugin.PluginGuid)
        {
        }

        /// <summary>All or nothing: without the patches that end the glow, smoke would glow for good.</summary>
        internal static bool EnableAll()
        {
            List<GrenadeGlowPatch> enabled = new List<GrenadeGlowPatch>();
            try
            {
                SmokeStartedPatch smoke = new SmokeStartedPatch();
                smoke.Enable();
                enabled.Add(smoke);

                VolumetricStartedPatch volumetric = new VolumetricStartedPatch();
                volumetric.Enable();
                enabled.Add(volumetric);

                new ThrownPatch().Enable();
                return true;
            }
            catch (Exception e)
            {
                foreach (GrenadeGlowPatch patch in enabled)
                {
                    patch.Disable();
                }

                GrenadeGlowPlugin.Logger.LogError(GrenadeGlowPlugin.PluginName + " " + GrenadeGlowPlugin.PluginVersion
                    + " could not apply its patches, so the game is unmodified: " + e);
                return false;
            }
        }

        /// <summary>Smoke and gas grenades stay in the world after they go off, so their glow is taken off by hand.</summary>
        protected static void RemoveGlow(Grenade grenade)
        {
            try
            {
                GlowEffect glow = grenade.GetComponentInChildren<GlowEffect>();
                if (glow != null)
                {
                    UnityEngine.Object.Destroy(glow.gameObject);
                }
            }
            catch (Exception e)
            {
                GrenadeGlowPlugin.Logger.LogError("Could not remove the glow from a grenade: " + e);
            }
        }
    }

    /// <summary>Every thrown grenade passes through here: the other kinds call it as their base.</summary>
    public class ThrownPatch : GrenadeGlowPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(Grenade), nameof(Grenade.Init));

        [PatchPostfix]
        private static void Postfix(Grenade __instance, int playerRaidId, bool isBeingPlanted)
        {
            try
            {
                if (!GrenadeGlowPlugin.Enabled.Value || isBeingPlanted)
                {
                    return;
                }

                bool mine = IsMine(playerRaidId);
                if (!mine && !GrenadeGlowPlugin.Everyone.Value)
                {
                    return;
                }

                if (GlowEffect.Attach(__instance.gameObject, GrenadeGlowPlugin.Look, PlayerCamera, mine) == null)
                {
                    GrenadeGlowPlugin.Logger.LogWarning("Shader Hidden/Internal-Colored not found, so grenades cannot glow.");
                }
            }
            catch (Exception e)
            {
                GrenadeGlowPlugin.Logger.LogError("Could not add the glow to a grenade: " + e);
            }
        }

        private static bool IsMine(int playerRaidId)
        {
            Player me = Singleton<GameWorld>.Instantiated ? Singleton<GameWorld>.Instance.MainPlayer : null;
            return me != null && me.RaidId == playerRaidId;
        }

        private static Camera PlayerCamera() => CameraManager.Instance?.Camera;
    }

    public class SmokeStartedPatch : GrenadeGlowPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(SmokeGrenade), nameof(SmokeGrenade.OnExplosion));

        [PatchPostfix]
        private static void Postfix(SmokeGrenade __instance) => RemoveGlow(__instance);
    }

    public class VolumetricStartedPatch : GrenadeGlowPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(VolumetricGrenade), nameof(VolumetricGrenade.OnExplosion));

        [PatchPostfix]
        private static void Postfix(VolumetricGrenade __instance) => RemoveGlow(__instance);
    }
}
