using System;
using BattleTech.UI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace BTMenuSilence.Patches
{
    /// <summary>
    /// UCU fix for the "empty MechLab slots after a vehicle loadout" bug.
    /// Field-verified 09.12 (LabDisabledDump): after viewing a vehicle
    /// loadout, the next 'Mech's slot elements come out of the pool with
    /// their inner components still disabled from parking — layout groups,
    /// DOTween animations, SVGImages, color trackers (1431 components vs 18
    /// in a healthy open; those 18 live on layout_armor, outside the slot
    /// containers, and stay untouched). Collapsed layouts + disabled
    /// renderers read as "empty slots" while tonnage still counts the items.
    ///
    /// A single pass at LoadMech heals only about half of them: the lab
    /// fills slot lists asynchronously after LoadMech, and DOTween
    /// animations re-disable themselves after being enabled. So the healer
    /// keeps a short polling window instead: first pass at LoadMech, then
    /// every frame for a few seconds (skipping the walk entirely on frames
    /// where the previous pass found nothing), healing every disabled
    /// component under the location slot containers (inventoryParent) on
    /// visible objects only. Healthy opens carry zero disabled components
    /// there, so the walk is a no-op for them.
    /// </summary>
    [HarmonyPatch(typeof(MechLabPanel), nameof(MechLabPanel.LoadMech))]
    public static class MechLabPanel_VehicleSlotHealer
    {
        private const float WindowSeconds = 3f;

        private static MechLabPanel activeLab;
        private static float healUntil;
        private static bool dirty = true; // walk at least once per window

        /// <summary>True when no polling window is open — the Ticker
        /// destroys itself on this signal.</summary>
        public static bool WindowClosed => activeLab == null;

        public static bool Prepare()
        {
            return Core.Settings?.HealVehicleLabSlots == true;
        }

        public static void Postfix(MechLabPanel __instance)
        {
            activeLab = __instance;
            healUntil = Time.realtimeSinceStartup + WindowSeconds;
            dirty = true;
            HealPass(__instance);
            Ticker.EnsureAlive();
        }

        /// <summary>Frame tick while the window is open; the walk is skipped
        /// on clean frames (one bool check per frame after that).</summary>
        public static void UpdateTick()
        {
            if (activeLab == null || Time.realtimeSinceStartup > healUntil)
            {
                activeLab = null;
                return;
            }
            if (!dirty) return;
            HealPass(activeLab);
        }

        private static void HealPass(MechLabPanel lab)
        {
            try
            {
                // Walk the WHOLE location-widget subtree (not just the slot
                // container): the vehicle pass pools the armor column too —
                // bracket SVGImages on T/B/L/R, layout_txt text rows, their
                // tweens — and those live outside inventoryParent (field
                // session 13:06: 702 healed under the containers, 719 left
                // elsewhere in the same widgets).
                var locations = lab.gameObject.GetComponentsInChildren<MechLabLocationWidget>(true);
                var healed = 0;
                foreach (var location in locations)
                {
                    if (location == null) continue;

                    foreach (var behaviour in location.GetComponentsInChildren<Behaviour>(true))
                    {
                        if (behaviour == null || behaviour.enabled) continue;
                        if (!behaviour.gameObject.activeInHierarchy)
                            continue; // pool object — park state is normal there
                        // legitimate exception: healthy opens keep exactly
                        // Image + ContentSizeFitter disabled on 'layout_armor'
                        if (behaviour.gameObject.name == "layout_armor"
                            && (behaviour is Image || behaviour is ContentSizeFitter))
                            continue;
                        behaviour.enabled = true;
                        healed++;
                    }

                    if (healed > 0)
                        LayoutRebuilder.ForceRebuildLayoutImmediate(location.transform as RectTransform);
                }

                if (healed == 0)
                    dirty = false; // clean — stop walking until the window closes
                else
                    Core.Log($"[LabSlotHealer] pass: re-enabled {healed}");
            }
            catch (Exception e)
            {
                Core.LogWarning($"[LabSlotHealer] failed: {e.Message}");
                dirty = false;
            }
        }
    }

    /// <summary>Drives the healer's polling window. MechLabPanel has no
    /// Update method to patch (field lesson 09.12: an attribute patch on a
    /// missing target throws during PatchAll and takes the whole mod down),
    /// so the ticker is our own hidden MonoBehaviour, created on demand at
    /// LoadMech and destroyed once its window closes.</summary>
    public class Ticker : MonoBehaviour
    {
        private static Ticker instance;

        public static void EnsureAlive()
        {
            if (instance != null) return;
            var go = new GameObject("BTMenuSilence.LabSlotHealerTicker");
            instance = go.AddComponent<Ticker>();
        }

        private void Update()
        {
            MechLabPanel_VehicleSlotHealer.UpdateTick();
            if (MechLabPanel_VehicleSlotHealer.WindowClosed)
            {
                Destroy(gameObject);
                instance = null;
            }
        }
    }
}
