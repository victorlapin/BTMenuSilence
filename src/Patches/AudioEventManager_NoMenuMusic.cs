using BattleTech;
using HarmonyLib;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// The main menu sets the Wwise music state to menu_main via
    /// PlayMainMenuMusic() on every show (MainMenu.OnAddedToHierarchy). Instead,
    /// set the state to nothing — the same thing the game itself does to pause
    /// music (SuspendMusic). Also correctly silences any leftover music when
    /// quitting to the menu from a career. In-game music is untouched.
    /// </summary>
    [HarmonyPatch(typeof(AudioEventManager), nameof(AudioEventManager.PlayMainMenuMusic))]
    public static class AudioEventManager_NoMenuMusic
    {
        public static bool Prepare()
        {
            return Core.Settings?.SilenceMainMenu == true;
        }

        public static bool Prefix()
        {
            AudioEventManager.SuspendMusic(false);
            return false;
        }
    }
}
