using System;
using System.Collections.Generic;
using System.Reflection;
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
    /// Two patches: this one replaces the dropdown entries (1..max, labeled
    /// with the raw difficulty value — the same number the DCE rung widgets
    /// show on map callouts and the system view; the vanilla label showed
    /// half of what the filter really compared against, since dropdown index
    /// == normalized difficulty), and SGNavigationScreen_DifficultyFilterCap
    /// re-routes extended selections past the vanilla cap.
    ///
    /// Rows 11+ require a difficulty mod that also extends the skull widget
    /// rendering (DCE patches SGDifficultyIndicatorWidget.SetDifficulty with
    /// rung icons — difficulty wraps at 10 with a colored chevron); the
    /// vanilla 5-pip widget indexes past its pips on difficulty 11+ and
    /// throws. The check runs at screen-build time, not in Prepare: ModTek
    /// mod init order is undefined, so an early type probe could miss a mod
    /// that simply has not loaded yet. Without the extender the dropdown
    /// falls back to the vanilla entries; the extended handler range is then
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

        private static readonly MethodInfo CreateDifficultyCallouts =
            AccessTools.Method(typeof(SGNavigationScreen), "CreateDifficultyCallouts", new[] { typeof(int) });
        private static readonly MethodInfo RefreshSystemIndicators =
            AccessTools.Method(typeof(SGNavigationScreen), "RefreshSystemIndicators", Type.EmptyTypes);

        /// <summary>Handles the extended range only (11..max); indexes 0–10
        /// fall through to the untouched vanilla body. The vanilla handler
        /// early-returns on `index &lt; 0 || index &gt; 10`, and raising that
        /// cap by IL patching is not portable: retail emits
        /// `ldarg.1; ldc.i4.s 10; ble.s`, while the UCU7 rebuild rewrites the
        /// check into an unsigned range idiom (`brfalse` for 0, then
        /// `(index-1) &lt;=u ldc.i4.s 9`) — there is no ldc 10 to match at all
        /// (field session 21.12: transpiler silently matched nothing). So the
        /// prefix re-routes extended indexes into the same private methods the
        /// vanilla body calls — CreateDifficultyCallouts clears the previous
        /// callouts itself, and method names are identical in both builds.</summary>
        public static bool Prefix(SGNavigationScreen __instance, int index)
        {
            if (index <= 10 || index > Core.Settings.DifficultyFilterMax)
            {
                return true; // vanilla range — run the original body
            }

            try
            {
                CreateDifficultyCallouts?.Invoke(__instance, new object[] { index });
                RefreshSystemIndicators?.Invoke(__instance, null);
            }
            catch (Exception e)
            {
                Core.LogWarning($"[DifficultyFilter] extended selection {index} failed: {e.Message}");
            }
            return false;
        }
    }
}
