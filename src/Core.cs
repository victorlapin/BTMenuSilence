using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using HBS.Logging;
using Newtonsoft.Json;

[assembly: AssemblyVersion("1.8.0")]

namespace BTMenuSilence
{
    public static class Core
    {
        public const string ModName = "BTMenuSilence";
        private static readonly ILog log = Logger.GetLogger(ModName, LogLevel.Debug);

        public static Settings Settings { get; private set; }
        public static string ModDirectory { get; private set; }
        public static Harmony Harmony { get; private set; }

        public static void Init(string directory, string settingsJson)
        {
            ModDirectory = directory;
            Settings = LoadSettings(directory, settingsJson);

            Harmony = new Harmony(ModName);
            Harmony.PatchAll(typeof(Core).Assembly);
            if (Settings.SilencePopupVO)
            {
                Patches.WwiseManager_NoPopupVO.Apply(Harmony);
            }
            if (Settings.SuspendAudioOnQuit)
            {
                Patches.Application_QuitAudioGuard.Install();
            }
            if (Settings.GuardMaplessContractIntel)
            {
                Patches.MaplessIntelGuard.Apply(Harmony);
            }
            log.Log($"v{VersionString} loaded (silence main menu: {Settings.SilenceMainMenu}, " +
                    $"popup vo: {Settings.SilencePopupVO}, char hover glow: {Settings.SilenceCharHoverGlow}, " +
                    $"hide banners: {Settings.HideBanners}, quit audio guard: {Settings.SuspendAudioOnQuit}, " +
                    $"fast turn: {Settings.FastTurnDelay} ({Settings.TurnDelaySeconds}s), " +
                    $"no analytics: {Settings.DisableAnalytics}, " +
                    $"mapless intel guard: {Settings.GuardMaplessContractIntel}, " +
                    $"difficulty filter max: {Settings.DifficultyFilterMax}, " +
                    $"planet tag sync: {Settings.SyncPlanetTagsFromDefs})");
        }

        internal static string VersionString => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        internal static void Log(string message) => log.Log(message);

        /// <summary>Diagnostics-level line: shown only when the mod's logger
        /// is configured to accept DEBUG (HBS log levels; by default the
        /// ModTek console shows it, the summary view does not).</summary>
        internal static void LogDebug(string message) => log.LogDebug(message);

        internal static void LogWarning(string message) => log.LogWarning(message);

        /// <summary>ModTek 4.x does not merge the mod's settings.json into the
        /// entry-point settings argument — read the file from the mod directory
        /// directly (same pattern as BTLeopardStart/BTCantinaMissions).</summary>
        private static Settings LoadSettings(string directory, string settingsJson)
        {
            var path = Path.Combine(directory, "settings.json");
            try
            {
                if (File.Exists(path))
                {
                    return JsonConvert.DeserializeObject<Settings>(File.ReadAllText(path)) ?? new Settings();
                }
                log.LogWarning($"settings.json not found at {path}, falling back to ModTek-provided settings");
                return JsonConvert.DeserializeObject<Settings>(settingsJson) ?? new Settings();
            }
            catch (Exception e)
            {
                log.LogError($"Settings parse failed: {e.Message}, using defaults");
                return new Settings();
            }
        }
    }

    public class Settings
    {
        /// <summary>Replace the main menu music with silence. When false the menu
        /// patch is not applied at all.</summary>
        public bool SilenceMainMenu = true;

        /// <summary>Block the generic crew voice line that popups without an
        /// explicit audio event play directly via WwiseManager.PostEvent
        /// (vo_play_argo_simgame) — the one VO path the Silence mod does not
        /// cover. When false the patch is not applied at all.</summary>
        public bool SilencePopupVO = true;

        /// <summary>Silence the hover glow on sim-game characters and screens
        /// (SimGameCharacter.SetHighlightColor) — the crew highlight the Silence
        /// mod's DisableSimGameCharHighlights does not cover (it only handles
        /// three screen objects plus the pulse animation; the two stack).
        /// When false the patch is not applied at all.</summary>
        public bool SilenceCharHoverGlow = true;

        /// <summary>Hide the banner noise on the main menu: Paradox account
        /// breadcrumb (top-right) and the bottom-right corner — HBS/Paradox
        /// logos, social media links (Facebook, Twitter), external links
        /// (BattleTech Website, Forum, Support, Help), Credits and SeasonPass
        /// buttons. When false the patch is not applied at all.</summary>
        public bool HideBanners = true;

        /// <summary>On application quit, stop all Wwise events and suspend the
        /// sound engine before teardown. Works around the crash-on-exit race
        /// where AK::SoundEngine::ClearBanks frees banks while the native
        /// mixer thread is still mixing (AkSoundEngine.dll +0x47690).
        /// When false the handler is not subscribed at all.</summary>
        public bool SuspendAudioOnQuit = true;

        /// <summary>Shorten the 1.5-second inter-turn delay in combat.
        /// Ported from BetterPerformance (TurnDelay). When false the patches
        /// are not applied at all.</summary>
        public bool FastTurnDelay = true;

        /// <summary>Delay in seconds between combat turns when FastTurnDelay
        /// is enabled. Game default is 1.5s.</summary>
        public float TurnDelaySeconds = 1.5f;

        /// <summary>Disable HBS analytics telemetry and the internet
        /// connectivity probe. Ported from BetterPerformance
        /// (DisableAnalyticsAPI). When false the patches are not applied.</summary>
        public bool DisableAnalytics = true;

        /// <summary>CustomUnits' intel widget crashes on mapless travel
        /// contracts (rumor leads, WarTechIIC hire contracts, vanilla
        /// milestones) with a logged NRE on every contract-list population.
        /// true skips the minimap sprite for contracts without a map (it could
        /// not be produced anyway). No-op when CustomUnits is absent.</summary>
        public bool GuardMaplessContractIntel = true;

        /// <summary>UCU (Unity 6/7 port) only: CustomAmmoCategories tints projectile
        /// tracers through a legacy particle shader property that no longer
        /// exists after the engine migration — every colored shot logged a
        /// Material color-property error ("_ColorBB", later "_Color" after
        /// UCU's own fix attempt) while the color was not applied anyway.
        /// true makes those exact cases silent. Retail is never patched.</summary>
        public bool SuppressLegacyColorSpam = true;

        /// <summary>Diagnostics for the UCU "empty MechLab slots after a
        /// vehicle loadout" bug: logs every disabled component in the location
        /// widgets when the MechLab initializes a unit. Run the vehicle→mech
        /// repro once and read the dump — it is the exact kill list a healer
        /// needs.</summary>
        public bool LabDisabledDump = true;

        /// <summary>UCU fix for the same bug: after a vehicle loadout, the
        /// next 'Mech's slot elements come out of the pool with their layout
        /// groups, tweens and renderers still disabled (park state) — lists
        /// render collapsed/empty while tonnage counts the items. true
        /// re-enables every disabled component under the slot containers at
        /// LoadMech and rebuilds the layouts. No-op for healthy opens (zero
        /// disabled components there).</summary>
        public bool HealVehicleLabSlots = true;

        /// <summary>Max difficulty offered by the star map's difficulty
        /// filter dropdown. 10 (game default) leaves the vanilla entries and
        /// handler untouched. Higher values extend both to the DCE difficulty
        /// scale and need DropCostsEnhanced (rung widget rendering, maxDifficulty
        /// >= this value); without it the mod falls back to the vanilla
        /// entries. Career mode only: campaign difficulty is clamped to 10 by
        /// the game, so entries above it would never match a system.</summary>
        public int DifficultyFilterMax = 10;

        /// <summary>Star system tags are serialized with the campaign save,
        /// so starsystemdef tag edits never reach an existing career — the
        /// save restores its own snapshot at every load. true re-syncs defs
        /// into the loaded systems at Rehydrate: every def tag missing from a
        /// system is added. Additive only — runtime tags (WarTechIIC control
        /// markers) are never touched, and tag removals in defs deliberately
        /// do not apply.</summary>
        public bool SyncPlanetTagsFromDefs = true;
    }
}
