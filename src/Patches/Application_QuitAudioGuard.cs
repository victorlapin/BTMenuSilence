using UnityEngine;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Guards against the Wwise teardown race on application quit.
    ///
    /// The quit path calls AK::SoundEngine::ClearBanks from managed code
    /// while the native audio mixer thread may still be mixing — the mixer
    /// then touches freed banks and crashes with an access violation in
    /// AkSoundEngine.dll (+0x47690, CAkMixer::MixOneInNChannels). Faster
    /// save-and-quit flows (e.g. IRTweaks ReduceSaveCompression) let the
    /// shutdown sequence reach ClearBanks before the mixer has drained,
    /// turning this latent race into a reliable crash-on-exit.
    ///
    /// Application.quitting fires at the very start of the quit sequence,
    /// before Unity tears the Wwise integration down. Stop every playing
    /// event and suspend the sound engine there so the mixer thread is
    /// idle by the time ClearBanks runs.
    /// </summary>
    public static class Application_QuitAudioGuard
    {
        public static void Install()
        {
            Application.quitting += OnQuitting;
        }

        private static void OnQuitting()
        {
            Core.Log("[QuitAudioGuard] application quitting: stopping and suspending Wwise before teardown");
            AkSoundEngine.StopAll();
            // renderAnyway=false — критично: Suspend(true) означает «продолжать микшировать
            // даже в suspend» и НЕ останавливает поток микшера (краш 2026-12-01 при живом гарде).
            AkSoundEngine.Suspend(false);
        }
    }
}
