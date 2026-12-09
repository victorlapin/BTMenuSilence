using System.Collections.Generic;
using BattleTech.UI;
using HarmonyLib;
using UnityEngine;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// Hides the noise banners on the main menu:
    /// - Paradox account breadcrumb (top-right, uixPrfWidget_profileBreadcrumb_widget)
    /// - Bottom-right corner: HBS/Paradox logos, social media (Facebook, Twitter),
    ///   external links (BattleTech Website, Forum, Support, Help), Credits,
    ///   SeasonPass/DLC promo.
    ///
    /// The breadcrumb is a private field on MainMenu; the footer items are
    /// GameObjects in the prefab hierarchy found by name (they are the same
    /// names the button-press handler receives, e.g. button == "Paradox").
    /// </summary>
    [HarmonyPatch(typeof(MainMenu), "OnAddedToHierarchy")]
    public static class MainMenu_HideBanners
    {
        /// <summary>GameObject names to deactivate in the menu hierarchy.
        /// layout_colophon — parent container of the entire bottom-right cluster
        /// (social icons icon-BT/PDX/FB/Twitter, txt-copyright, button-HBS/Paradox).
        /// uixPrfPanl_mainMenuDLCBanner-Widget — the DLC promo banner.</summary>
        private static readonly HashSet<string> NoiseNames = new HashSet<string>
        {
            "layout_colophon",
            "uixPrfPanl_mainMenuDLCBanner-Widget",
        };

        public static bool Prepare()
        {
            return Core.Settings?.HideBanners == true;
        }

        public static void Postfix(MainMenu __instance)
        {
            // Top-right: Paradox account breadcrumb
            var breadcrumb = Traverse.Create(__instance)
                .Field<ProfileBreadcrumb>("_profileBreadcrumb").Value;
            if (breadcrumb != null)
            {
                breadcrumb.gameObject.SetActive(false);
            }

            // Bottom-right: the whole colophon cluster + DLC banner
            var hidden = new List<string>();
            foreach (var t in __instance.GetComponentsInChildren<Transform>(true))
            {
                if (NoiseNames.Contains(t.name))
                {
                    t.gameObject.SetActive(false);
                    hidden.Add(t.name);
                }
            }
            if (hidden.Count > 0)
            {
                Core.Log($"[HideBanners] hidden: {string.Join(", ", hidden)}");
            }
        }
    }
}
