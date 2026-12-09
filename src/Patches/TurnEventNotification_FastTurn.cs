using System.Collections.Generic;
using BattleTech.UI;
using HarmonyLib;
using UnityEngine.UI;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Speeds up the between-turn delay in combat.
    ///
    /// The game hardcodes a 1.5-second pause between team turns
    /// (WaitForDismissWithTimeoutCoroutine). This patch shortens it to
    /// Settings.TurnDelaySeconds (default 0.5s, matching the user's
    /// BetterPerformance value) and hides the slow-fill progress bar
    /// (tt_barFill) that visually counts down the delay.
    /// Ported from BetterPerformance (TurnDelay feature).
    /// </summary>
    [HarmonyPatch(typeof(TurnEventNotification), "WaitForDismissWithTimeoutCoroutine")]
    public static class TurnEventNotification_FastTurn
    {
        public static bool Prepare()
        {
            return Core.Settings?.FastTurnDelay == true;
        }

        public static void Prefix(ref float seconds)
        {
            if (seconds == 1.5f)
            {
                seconds = Core.Settings.TurnDelaySeconds;
            }
        }
    }

    /// <summary>Hides the tt_barFill progress bar that animates during the
    /// inter-turn delay (it visually creeps at the old 1.5s rate and looks
    /// wrong at faster speeds). Ported from BetterPerformance.</summary>
    [HarmonyPatch(typeof(TurnEventNotification), "ShowTeamNotification")]
    public static class TurnEventNotification_HideBarFill
    {
        public static bool Prepare()
        {
            return Core.Settings?.FastTurnDelay == true;
        }

        public static void Postfix(ref List<Graphic> ___graphicList)
        {
            var bar = ___graphicList.Find(x => x.name == "tt_barFill");
            if (bar != null)
            {
                bar.gameObject.SetActive(false);
            }
        }
    }
}
