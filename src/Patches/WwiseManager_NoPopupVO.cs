using System.Linq;
using HarmonyLib;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Popups shown without an explicit audio event (PauseNotification.Show with
    /// an empty string — e.g. ArmorRepair's "'Mech Repairs Needed" or vanilla's
    /// "Navigation Change" / "Arrived") post a random crew voice line directly
    /// through the generic WwiseManager.PostEvent overload — a path the Silence
    /// mod cannot see (it filters PlayAudioEvent defIds and PostEventByName
    /// strings only). This prefix blocks exactly that one event; stop-events and
    /// every other VO post are untouched. Applied manually in Core.Init: the
    /// target is a constructed generic method, which attributes cannot express.
    /// </summary>
    public static class WwiseManager_NoPopupVO
    {
        public static void Apply(Harmony harmony)
        {
            var generic = typeof(WwiseManager)
                .GetMethods()
                .FirstOrDefault(m => m.Name == nameof(WwiseManager.PostEvent) && m.IsGenericMethodDefinition);
            if (generic == null)
            {
                Core.LogWarning("WwiseManager.PostEvent generic method not found — popup VO patch skipped");
                return;
            }

            harmony.Patch(
                generic.MakeGenericMethod(typeof(AudioEventList_vo)),
                prefix: new HarmonyMethod(typeof(WwiseManager_NoPopupVO), nameof(PostEventVoPrefix)));
        }

        private static bool PostEventVoPrefix(AudioEventList_vo eventEnumValue)
        {
            return eventEnumValue != AudioEventList_vo.vo_play_argo_simgame;
        }
    }
}
