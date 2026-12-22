using System;
using BattleTech;
using HarmonyLib;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Star system tags are serialized into the campaign save — the whole
    /// system object rides along the shops/pilots reference graph (field
    /// session 22.12: a save carried a complete pre-edit tag snapshot,
    /// 611x planet_pop_large and 0x a newly added tag for all 2888 systems),
    /// so edits to starsystemdef Tags never reach an existing career: the
    /// save restores its own snapshot at every load, and the only way to see
    /// def changes was starting over.
    ///
    /// Postfix on Rehydrate syncs the current defs back in: every def tag
    /// missing from the loaded system is added. Additive only — runtime-owned
    /// tags (WarTechIIC control/contract tags live in system.Tags between
    /// saves) are never touched, which also makes patch order vs WarTechIIC's
    /// own Rehydrate postfix irrelevant: adding def tags cannot disturb its
    /// extract-and-remove pass. Tag REMOVALS in defs deliberately do not
    /// apply: a removed-in-def tag is indistinguishable from a runtime-added
    /// one after the fact.
    /// </summary>
    [HarmonyPatch(typeof(SimGameState), "Rehydrate")]
    public static class SimGameState_Rehydrate_TagSync
    {
        public static bool Prepare() => Core.Settings?.SyncPlanetTagsFromDefs == true;

        public static void Postfix(SimGameState __instance)
        {
            try
            {
                var systems = 0;
                var added = 0;
                foreach (var system in __instance.StarSystems)
                {
                    var def = system.Def;
                    if (def == null || def.Tags == null) continue;
                    var before = added;
                    foreach (var tag in def.Tags)
                    {
                        if (!system.Tags.Contains(tag))
                        {
                            system.Tags.Add(tag);
                            added++;
                        }
                    }
                    if (added > before) systems++;
                }
                if (added > 0)
                    Core.Log($"[TagSync] restored {added} def tag(s) on {systems} system(s) — starsystemdef tag edits apply to this career now");
            }
            catch (Exception e)
            {
                Core.LogWarning($"[TagSync] failed: {e.Message}");
            }
        }
    }
}
