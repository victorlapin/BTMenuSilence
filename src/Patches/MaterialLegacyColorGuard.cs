using HarmonyLib;
using UnityEngine;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// UCU (Unity 6/7 port) compatibility: CustomAmmoCategories tints projectile
    /// tracers by writing a color property into the legacy particle material
    /// (Default-Particle, 'Legacy Shaders/Particles/Alpha Blended
    /// Premultiply'). After the engine migration the material instance
    /// exposes no such property, so every colored shot logged
    /// "Material ... doesn't have a color property '_ColorBB'" — pure spam:
    /// the color was not applied either way. UCU later renamed their probe
    /// to '_Color' (their fix attempt, 12.12) — same material still lacks
    /// the property, so the spam continued under the new name; the guard
    /// now covers both spellings.
    ///
    /// The guard makes the exact broken case a no-op (setColor) / clear
    /// (getColor — same as the native fallback) and leaves every other
    /// property and every working engine untouched. Retail (2018.4) is not
    /// patched at all: Prepare() gates on "anything but retail" — UCU moved
    /// 6000 → 7000.x within weeks, and chasing each version string left the
    /// guard silently dead on the Unity 7 beta (field note 19.12).
    /// </summary>
    [HarmonyPatch(typeof(Material), nameof(Material.SetColor),
        new[] { typeof(string), typeof(Color) })]
    public static class Material_SetColor_MissingPropertyGuard
    {
        public static bool Prepare()
        {
            return Core.Settings?.SuppressLegacyColorSpam == true
                && !Application.unityVersion.StartsWith("2018");
        }

        public static bool Prefix(Material __instance, string name)
        {
            // property known to the material → let the engine do its thing;
            // missing → the native call would only log an error and do nothing
            if ((name == "_ColorBB" || name == "_Color") && !__instance.HasProperty(name))
                return false;
            return true;
        }
    }

    [HarmonyPatch(typeof(Material), nameof(Material.GetColor),
        new[] { typeof(string) })]
    public static class Material_GetColor_MissingPropertyGuard
    {
        public static bool Prepare()
        {
            return Core.Settings?.SuppressLegacyColorSpam == true
                && !Application.unityVersion.StartsWith("2018");
        }

        public static bool Prefix(Material __instance, string name, ref Color __result)
        {
            if ((name == "_ColorBB" || name == "_Color") && !__instance.HasProperty(name))
            {
                __result = Color.clear; // same value the native fallback returns
                return false;
            }
            return true;
        }
    }
}
