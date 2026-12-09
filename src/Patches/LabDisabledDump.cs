using System;
using System.Text;
using BattleTech.UI;
using HarmonyLib;
using UnityEngine;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Field diagnostics for the UCU "empty MechLab slots after a vehicle
    /// loadout" bug: when the MechLab loads a unit, walk the location
    /// widgets' hierarchies and log every disabled component — one line per
    /// object, excluding components the game itself toggles (armor overlays).
    /// One vehicle→mech repro pass turns this dump into the exact kill list;
    /// a healer can then be written to the point. LoadMech is the point where
    /// the game pushes a unit into the location widgets (SetData per location).
    /// </summary>
    [HarmonyPatch(typeof(MechLabPanel), nameof(MechLabPanel.LoadMech))]
    [HarmonyPriority(Priority.Low)] // run after the healer's postfix — show the post-heal state
    public static class MechLabPanel_DisabledDump
    {
        public static bool Prepare()
        {
            return Core.Settings?.LabDisabledDump == true;
        }

        public static void Postfix(MechLabPanel __instance)
        {
            try
            {
                var mechDef = __instance.activeMechDef;
                var header = mechDef != null
                    ? $"[LabDump] mech '{mechDef.Description.Id}' disabled components:"
                    : "[LabDump] lab init (no active mech) disabled components:";
                var sb = new StringBuilder(header);

                var locations = __instance.gameObject.GetComponentsInChildren<MechLabLocationWidget>(true);
                var found = 0;
                foreach (var location in locations)
                {
                    if (location == null) continue;
                    var locName = location.loadout?.Location.ToString() ?? "?";
                    found += DumpSubtree(location.gameObject, $"loc {locName}", sb);
                }

                if (found == 0)
                    sb.Append(" none");
                Core.LogDebug(sb.ToString());

                // v2: slot-cell census — what actually sits under each location's
                // inventoryParent. A cell is "filled" when its MechLabItemSlotElement
                // carries a componentRef; empty visible cells are phantom-slot
                // candidates (healed park elements / stale DynamicSlots placeholders).
                var inventoryParentField = AccessTools.Field(typeof(MechLabLocationWidget), "inventoryParent");
                var census = new StringBuilder($"[LabDump] slot census for '{mechDef?.Description.Id}':");
                foreach (var location in locations)
                {
                    if (location == null) continue;
                    var parent = inventoryParentField?.GetValue(location) as Transform;
                    if (parent == null) continue;
                    var locName = location.loadout?.Location.ToString() ?? "?";
                    var cells = 0; var visible = 0; var filled = 0; var phantom = 0;
                    for (var i = 0; i < parent.childCount; i++)
                    {
                        var child = parent.GetChild(i);
                        if (child == null) continue;
                        cells++;
                        var isVisible = child.gameObject.activeInHierarchy;
                        if (isVisible) visible++;
                        var slot = child.GetComponent<MechLabItemSlotElement>();
                        var hasRef = slot != null && slot.ComponentRef != null;
                        if (hasRef) filled++;
                        else if (isVisible) phantom++;
                    }
                    census.Append($"\n  loc {locName}: {cells} cells, {visible} visible, {filled} with componentRef, {phantom} visible-without-ref");
                }
                Core.LogDebug(census.ToString());
            }
            catch (Exception e)
            {
                Core.LogWarning($"[LabDump] failed: {e.Message}");
            }
        }

        /// <summary>Logs disabled Behaviours in the subtree, skipping objects
        /// the game manages itself (damaged/destroyed armor overlays). Marks
        /// hierarchy-inactive objects — pooled elements under a disabled
        /// parent report activeSelf=true and would otherwise pollute the
        /// dump; only components disabled on VISIBLE objects are suspects.
        /// Pool objects are counted but not itemized.</summary>
        private static int DumpSubtree(GameObject root, string path, StringBuilder sb)
        {
            var found = 0;
            var pooled = 0;
            foreach (var behaviour in root.GetComponentsInChildren<Behaviour>(true))
            {
                if (behaviour == null || behaviour.enabled) continue;
                var name = behaviour.gameObject.name;
                if (name.Contains("damagedOverlay") || name.Contains("destroyedOverlay")
                    || name.Contains("repairOverlay") || name.Contains("repairBG")
                    || name.Contains("redused_tonnage"))
                    continue; // legitimately toggled by the game / CustomUnits
                if (!behaviour.gameObject.activeInHierarchy)
                {
                    pooled++; // pool object under a disabled parent — normal
                    continue;
                }
                found++;
                sb.Append($"\n  {path}: {behaviour.GetType().Name} on '{name}'");
            }
            if (pooled > 0)
                sb.Append($"\n  {path}: (+{pooled} disabled on hierarchy-inactive pool objects, normal)");
            return found;
        }
    }
}
