using BattleTech;
using BattleTech.Network.Services;
using HarmonyLib;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Disables HBS telemetry and the internet-connectivity probe.
    ///
    /// Three patches (ported from BetterPerformance):
    /// - BattleTechAnalyticsAPI.Init: skip (no analytics initialization)
    /// - BattleTechAnalyticsAPI.ReportEvent: skip (no event reporting)
    /// - UnityGameInstance.CheckInternetConnectivity: immediately report
    ///   "offline" without probing (avoids a network round-trip on startup)
    /// </summary>
    [HarmonyPatch(typeof(BattleTechAnalyticsAPI), "Init")]
    public static class DisableAnalytics_Init
    {
        public static bool Prepare()
        {
            return Core.Settings?.DisableAnalytics == true;
        }

        public static bool Prefix()
        {
            return false;
        }
    }

    [HarmonyPatch(typeof(BattleTechAnalyticsAPI), "ReportEvent")]
    public static class DisableAnalytics_ReportEvent
    {
        public static bool Prepare()
        {
            return Core.Settings?.DisableAnalytics == true;
        }

        public static bool Prefix()
        {
            return false;
        }
    }

    [HarmonyPatch(typeof(UnityGameInstance), "CheckInternetConnectivity")]
    public static class DisableAnalytics_CheckConnectivity
    {
        public static bool Prepare()
        {
            return Core.Settings?.DisableAnalytics == true;
        }

        public static bool Prefix(UnityGameInstance __instance)
        {
            Traverse.Create(__instance).Method("OnInternetConnectivityResult", false).GetValue();
            return false;
        }
    }
}
