using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using BattleTech.UI;
using BattleTech.UI.TMProWrapper;
using HarmonyLib;
using Localize;
using UnityEngine;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Star map difficulty filter: vanilla hardcodes 10 entries (labeled with
    /// skull halves, "Difficulty: 0.5"…"Difficulty: 5") and the selection
    /// handler early-returns for indexes above 10. On a DCE-scaled map
    /// (DropCostsEnhanced, diffMode System, maxDifficulty 20) a quarter of
    /// the systems sit at difficulty 11–20 and the filter cannot reach them.
    ///
    /// Entry labels switch from skull halves to the raw difficulty value —
    /// the same number the DCE rung widgets show on map callouts and the
    /// system view (the vanilla label showed half of what the filter really
    /// compared against: dropdown index == normalized difficulty).
    ///
    /// Rows 11+ require a difficulty mod that also extends the skull widget
    /// rendering (DCE patches SGDifficultyIndicatorWidget.SetDifficulty with
    /// rung icons — difficulty wraps at 10 with a colored chevron); the
    /// vanilla 5-pip widget indexes past its pips on difficulty 11+ and
    /// throws. The check runs at screen-build time, not in Prepare: ModTek
    /// mod init order is undefined, so an early type probe could miss a mod
    /// that simply has not loaded yet. Without the extender the dropdown
    /// falls back to the vanilla entries; the raised handler cap is then
    /// unreachable and harmless.
    ///
    /// Values above 10 only match systems in career mode: campaign
    /// difficulty is clamped to 1–10 by SimGameState.GetNormalizedDifficulty,
    /// so higher entries would highlight nothing there. Default 10 leaves
    /// both patches unapplied (pure vanilla behavior).
    /// </summary>
    public static class StarmapDifficultyFilter
    {
        private const string DceCoreType = "DropCostsEnhanced.DCECore, DropCostsEnhanced";

        internal static bool Active => Core.Settings?.DifficultyFilterMax > 10;
    }

    [HarmonyPatch(typeof(SGDifficultyDropdown), nameof(SGDifficultyDropdown.SetupDifficultyEntries))]
    public static class SGDifficultyDropdown_MaxEntries
    {
        public static bool Prepare() => StarmapDifficultyFilter.Active;

        public static bool Prefix(SGDifficultyDropdown __instance)
        {
            if (Type.GetType("DropCostsEnhanced.DCECore, DropCostsEnhanced") == null)
            {
                Core.LogWarning("[DifficultyFilter] no difficulty-scale mod loaded (DropCostsEnhanced expected) — keeping the vanilla 10-entry filter");
                return true;
            }

            var max = Core.Settings.DifficultyFilterMax;
            var entries = new List<HBS_Dropdown.OptionData>
            {
                new HBS_Dropdown.OptionData("No Filter", (Sprite)null)
            };
            for (var difficulty = 1; difficulty <= max; difficulty++)
            {
                entries.Add(new HBS_Dropdown.OptionData(
                    Strings.T("Difficulty: {0}", new object[] { (float)difficulty }), (Sprite)null));
            }
            __instance.AddOptions(entries);
            return false;
        }
    }

    [HarmonyPatch(typeof(SGNavigationScreen), nameof(SGNavigationScreen.OnDifficultySelectionChanged))]
    public static class SGNavigationScreen_DifficultyFilterCap
    {
        public static bool Prepare() => StarmapDifficultyFilter.Active;

        /// <summary>`if (index < 0 || index > 10) return;` — swap the single
        /// embedded ldc 10 for the configured max (the only ldc.i4.s 10 in
        /// the method; -1 and 0 load through different opcodes).</summary>
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var patched = false;
            foreach (var instruction in instructions)
            {
                if (!patched && instruction.opcode == OpCodes.Ldc_I4_S && instruction.operand is sbyte b && b == 10)
                {
                    instruction.opcode = OpCodes.Ldc_I4;
                    instruction.operand = Core.Settings.DifficultyFilterMax;
                    patched = true;
                }
                yield return instruction;
            }
            if (!patched)
                Core.LogWarning("[DifficultyFilter] cap instruction not found — OnDifficultySelectionChanged left at vanilla 10");
        }
    }
}
