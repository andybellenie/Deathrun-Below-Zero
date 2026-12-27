using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using DeathrunBelowZero.Handlers;
using DeathrunBelowZero.Objects;
using DeathrunBelowZero.Objects.Attributes;
using DeathrunBelowZero.Objects.Enums;
using HarmonyLib;
using UnityEngine;

namespace DeathrunBelowZero.Patches
{
    [HarmonyPatch]
    [PatchCategory(ApplyPatch.Config)]
    internal class PowerPatcher
    {
        [HarmonyPrefix]
        [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.AddEnergy))]
        private static void AddBaseEnergy(IPowerInterface powerInterface, ref float amount)
        {
            amount = ModifyAddEnergy(amount);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(PowerSystem), nameof(PowerSystem.ConsumeEnergy))]
        private static void ConsumeBaseEnergy(IPowerInterface powerInterface, ref float amount)
        {
            amount = ModifyConsumeEnergy(amount);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EnergyMixin), nameof(EnergyMixin.AddEnergy))]
        private static void AddMixinEnergy(EnergyMixin __instance, ref float amount)
        {
            amount = ModifyAddEnergy(amount);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(EnergyMixin), nameof(EnergyMixin.ConsumeEnergy))]
        private static void ConsumeMixinEnergy(EnergyMixin __instance, ref float amount)
        {
            amount = ModifyConsumeEnergy(amount);
            // Reduce power consumption of all tools.
            if (__instance.GetComponent<Pickupable>())
                amount /= 2f;
        }

        /// <summary>
        /// Solar panels modify the PowerRelay directly and do not use the PowerSystem methods we patched above.
        /// Instead, patch the amount the panel recharges directly.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SolarPanel), nameof(SolarPanel.GetRechargeScalar))]
        private static void ModifySolarPanelRecharge(SolarPanel __instance, ref float __result)
        {
            __result = ModifyAddEnergy(__result);
        }

        /// <summary>
        /// In vanilla, trying to craft something when you don't have the energy available to do so fails, but
        /// consumes the energy anyway. This gets egregious when combined with the increased power costs, so stop it
        /// from happening by cancelling the craft entirely.
        /// </summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(CrafterLogic), nameof(CrafterLogic.ConsumeEnergy))]
        private static bool PreventFabricatorConsumption(PowerRelay powerRelay, float amount, ref bool __result)
        {
            // Don't do anything when NoCost cheat is active or game mode is creative.
            if (!GameModeManager.GetOption<bool>(GameOption.CraftingRequiresResources))
                return true;

            amount = ModifyConsumeEnergy(amount);
            if (powerRelay.GetPower() < amount)
            {
                NotificationHandler.VanillaMessage("dr_notEnoughCraftPower", amount);
                __result = false;
                return false;
            }

            return true;
        }

        /// <summary>
        /// The scanner room has a passive power drain even when it is not actively running. This gets extremely
        /// punishing and honestly unfair when combined with the power cost increases. This transpiler removes the
        /// inactive power cost entirely.
        /// </summary>
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(MapRoomFunctionality), nameof(MapRoomFunctionality.UpdateScanning))]
        private static IEnumerable<CodeInstruction> RemovePassiveScannerDrain(IEnumerable<CodeInstruction> instructions)
        {
            CodeMatcher matcher = new CodeMatcher(instructions);
            // Find the constant used for the passive drain.
            matcher.MatchForward(false, new CodeMatch(OpCodes.Ldc_R4, 0.15f));
            // This is a likely target for other mods to patch too. Only try and change anything if we actually found
            // the constant. Replacing the constant with a zero makes the scanner room drain no power.
            if (matcher.IsValid)
                matcher.Set(OpCodes.Ldc_R4, 0f);

            return matcher.InstructionEnumeration();
        }

        public static float GetPowerCostMult(Difficulty4 difficulty)
        {
            return difficulty switch
            {
                Difficulty4.Hard => 2f,
                Difficulty4.Deathrun => 3f,
                Difficulty4.Kharaa => 3.5f,
                _ => 1f
            };
        }

        /// <summary>
        /// When gaining power through any means, modify the amount that actually ends up getting added to the power
        /// grid based on difficulty.
        /// </summary>
        private static float ModifyAddEnergy(float energy)
        {
            float divisor = SaveData.Main.Config.PowerCosts switch
            {
                Difficulty4.Hard => 3f,
                Difficulty4.Deathrun => 5f,
                Difficulty4.Kharaa => 6f,
                _ => 1f
            };

            return energy / divisor;
        }

        /// <summary>
        /// When consuming power, modify the amount that actually ends up getting consumed from the power grid
        /// based on difficulty.
        /// </summary>
        private static float ModifyConsumeEnergy(float energy)
        {
            float mult = GetPowerCostMult(SaveData.Main.Config.PowerCosts);
            return energy * mult;
        }
    }
}
