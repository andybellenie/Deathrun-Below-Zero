using DeathrunBelowZero.Components;
using DeathrunBelowZero.Handlers;
using DeathrunBelowZero.Objects.Attributes;
using DeathrunBelowZero.Objects.Enums;
using HarmonyLib;
using UnityEngine;

namespace DeathrunBelowZero.Patches
{
    /// <summary>
    /// This patcher does not handle nitrogen by itself but it does deal with some important interactions and edge cases
    /// which cannot be handled by <see cref="Handlers.NitrogenHandler"/> without harmony patching.
    /// </summary>
    [HarmonyPatch]
    [PatchCategory(ApplyPatch.Config)]
    internal static class NitrogenPatcher
    {
        /// <summary>
        /// Dissipate nitrogen while the player is within range of an active oxygen pipe.
        /// This is an update-like function which seems to run roughly ten times per second.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(OxygenArea), nameof(OxygenArea.OnTriggerStay))]
        private static void DecreaseNitrogenAtPipe(OxygenArea __instance, Collider other)
        {
            // Ensure this does not run when a random fish swims past.
            if (other.gameObject.FindAncestor<Player>() == null)
                return;

            Player.main.GetComponent<NitrogenHandler>().RemoveNitrogen(__instance.oxygenPerSecond * Time.deltaTime);
        }
    }
}
