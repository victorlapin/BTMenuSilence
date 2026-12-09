using BattleTech;
using HarmonyLib;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Sim-game characters and screens glow when the mouse cursor hovers over
    /// them (SimGameCharacter.SetHighlightColor(true) from OnPointerEnter /
    /// OnPointerUp). Complementary to LittleThings' DisableSimGameCharHighlights,
    /// which only covers three screen objects (contracts monitor, memorial,
    /// heraldry) plus the pulse animation — the crew (Darius, Yang...) keeps its
    /// hover glow there on any ship. This patch silences the hover glow for ALL
    /// SimGameCharacters. Both mods stack fine on the same method; no conflicts.
    /// </summary>
    [HarmonyPatch(typeof(SimGameCharacter), "SetHighlightColor")]
    public static class SimGameCharacter_NoHoverGlow
    {
        public static bool Prepare()
        {
            return Core.Settings?.SilenceCharHoverGlow == true;
        }

        public static void Prefix(ref bool state)
        {
            state = false;
        }
    }
}
