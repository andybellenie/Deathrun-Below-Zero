using System.Collections.Generic;
using DeathrunBelowZero.Configuration;
using DeathrunBelowZero.Objects;
using DeathrunBelowZero.Patches;
using Nautilus.Handlers;

namespace DeathrunBelowZero.Handlers
{
    internal static class EncyclopediaHandler
    {
        private const string EncyCategory = "Deathrun";
        private const string EncyPrefix = "Deathrun_";
        private static readonly List<string> _encyKeys = new List<string>
        {
            EncyPrefix + "Intro",
            EncyPrefix + "Aggression",
            EncyPrefix + "Atmosphere",
            EncyPrefix + "CrushDepth",
            EncyPrefix + "Nitrogen",
            EncyPrefix + "PowerCosts",
        };

        public static void Init()
        {
            RegisterPdaEntries();
            // No need to register an OnReset event, the LocalisationHandler will see to it.
            WaitScreenHandler.RegisterEarlyLoadTask(DeathrunInit.NAME, _ => FormatEncyEntries(SaveData.Main.Config),
                "Formatting PDA encyclopedia entries");
        }

        /// <summary>
        /// Create the encyclopedia entries based on language keys. The text for the entries is found in the
        /// localisation files.
        /// </summary>
        private static void RegisterPdaEntries()
        {
            foreach (string key in _encyKeys)
            {
                PDAHandler.AddEncyclopediaEntry(key, EncyCategory, null, null);
            }
        }

        /// <summary>
        /// Patch any encyclopedia entries containing placeholders and replace them with values based on settings.
        /// </summary>
        public static void FormatEncyEntries(ConfigSave config)
        {
            LocalisationHandler.FormatExistingLine("EncyDesc_Deathrun_CrushDepth",
                CrushDepthHandler.SuitlessCrushDepth);
            LocalisationHandler.FormatExistingLine("EncyDesc_Deathrun_PowerCosts",
                5 * PowerPatcher.GetPowerCostMult(config.PowerCosts));
        }
    }
}
