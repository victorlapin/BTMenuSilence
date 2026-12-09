using System;
using BattleTech;
using HarmonyLib;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// CustomUnits compatibility: its intel widget on the command center
    /// contract list loads map metadata for EVERY listed contract — including
    /// mapless travel contracts (the rumor lead, WarTechIIC hire contracts,
    /// vanilla milestones), which are created with a null map and crash
    /// MapMetaData.LoadMapMetaData with a logged NullReferenceException on
    /// every list population. Guard: contracts without a map skip the
    /// minimap sprite entirely (the sprite could not be produced anyway).
    ///
    /// Patched manually — CustomUnits is not a compile-time reference; the
    /// patch simply doesn't apply when CustomUnits is absent.
    /// </summary>
    public static class MaplessIntelGuard
    {
        /// <summary>Load order is guaranteed by OptionallyDependsOn
        /// ["CustomUnits"] in mod.json (field-verified 06.12: the guard applies
        /// immediately at Init) — no deferred retry needed.</summary>
        public static void Apply(Harmony harmony)
        {
            try
            {
                var widgetType = AccessTools.TypeByName("CustomUnits.LanceContractIntelWidget");
                if (widgetType == null)
                {
                    Core.Log("[MaplessIntelGuard] CustomUnits not loaded — guard not applied");
                    return;
                }
                var method = AccessTools.Method(widgetType, "GetIntelMinimapSprite");
                if (method == null)
                {
                    Core.LogWarning("[MaplessIntelGuard] GetIntelMinimapSprite not found — CustomUnits version drift?");
                    return;
                }
                var prefix = new HarmonyMethod(typeof(MaplessIntelGuard), nameof(Prefix));
                harmony.Patch(method, prefix);
                Core.Log("[MaplessIntelGuard] applied (mapless contracts skip the intel minimap)");
            }
            catch (Exception e)
            {
                Core.LogWarning($"[MaplessIntelGuard] failed to apply: {e.Message}");
            }
        }

        /// <summary>Bound by name: the Contract parameter of the target method.
        /// A null __result is what the crashing path never got to produce.</summary>
        public static bool Prefix(Contract contract, ref object __result)
        {
            if (contract != null && !string.IsNullOrEmpty(contract.mapName))
                return true; // normal contract — let CustomUnits draw its sprite
            __result = null;
            return false; // mapless travel contract — would only log an NRE
        }
    }
}
