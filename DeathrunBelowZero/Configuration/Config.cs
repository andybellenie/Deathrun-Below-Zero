using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using DeathrunBelowZero.Components;
using DeathrunBelowZero.Handlers;
using DeathrunBelowZero.Objects;
using DeathrunBelowZero.Objects.Enums;
using DeathrunBelowZero.Patches;
using HootLib;
using HootLib.Configuration;
using Nautilus.Options;
using UnityEngine;
using UnityEngine.UI;

namespace DeathrunBelowZero.Configuration
{
    internal class Config : HootConfig
    {
        // Section Keys. Intentionally static readonly to enable quick equality checks by reference.
        public static readonly string SectionPresets = "Presets";
        public static readonly string SectionChallenges = "Challenges";
        public static readonly string SectionCosts = "Costs";
        public static readonly string SectionEnvironment = "Environment";
        public static readonly string SectionSurvival = "Survival";
        public static readonly string SectionUI = "UI";

        public ConfigEntryWrapper<string> SelectedPreset;

        // Survival
        public ConfigEntryWrapper<Difficulty3> PersonalCrushDepth;
        public ConfigEntryWrapper<DamageDifficulty> DamageTaken;
        public ConfigEntryWrapper<Difficulty3> NitrogenBends;
        public ConfigEntryWrapper<SurfaceAirMode> SurfaceAir;

        // Environment
        public ConfigEntryWrapper<Difficulty4> CreatureAggression;
        public ConfigEntryWrapper<Murkiness> WaterMurkiness;

        // Costs
        public ConfigEntryWrapper<Difficulty4> PowerCosts;

        // Challenges
        public ConfigEntryWrapper<Difficulty3> FarmingChallenge;
        public ConfigEntryWrapper<bool> PacifistChallenge;

        // UI
        public ConfigEntryWrapper<bool> ShowHints;
        public ConfigEntryWrapper<Hints> ShowWarnings;
        public ConfigEntryWrapper<float> NitrogenUiPosX;
        public ConfigEntryWrapper<float> NitrogenUiPosY;
        public ConfigEntryWrapper<bool> HideNitrogenUiInPda;

        private Color _disabledOptionTint = new Color(1f, 0.4f, 0.4f, 0.15f);

        public Config(string path, BepInPlugin metadata) : base(path, metadata)
        {
            // Ensure the presets are always ready.
            ConfigPresets.LoadPresetFiles();
        }

        protected override void RegisterOptions()
        {
            SelectedPreset = RegisterEntry(
                section: SectionPresets,
                key: nameof(SelectedPreset),
                defaultValue: "Default",
                description: "Select a config preset to apply to the rest of the config. Only takes effect if you " +
                             "change it in the in-game mod menu.",
                new AcceptableValueList<string>(ConfigPresets.GetPresetNames())
            ).WithDescription("dr_options_preset_label", "dr_options_preset_tooltip");

            RegisterSurvivalOptions();
            RegisterEnvironmentOptions();
            RegisterCostOptions();
            RegisterChallengeOptions();
            RegisterUIOptions();
        }

        private void RegisterSurvivalOptions()
        {
            PersonalCrushDepth = RegisterEntry(
                section: SectionSurvival,
                key: nameof(PersonalCrushDepth),
                defaultValue: Difficulty3.Deathrun,
                description: $"Without a suitable diving suit, your crush depth is {CrushDepthHandler.SuitlessCrushDepth:F0}m."
            ).WithChoiceOptionStringsOverride(
                "Normal (Inactive)",
                "Hard (Reinforced Suit)",
                "Deathrun (800m suit limit)"
            ).WithDescription("Personal Crush Depth");
            DamageTaken = RegisterEntry(
                section: SectionSurvival,
                key: nameof(DamageTaken),
                defaultValue: DamageDifficulty.Deathrun,
                description: "Increase damage taken from all sources and decrease respawn health."
            ).WithChoiceOptionStringsOverride(
                "Normal (No changes)",
                $"Love Taps ({DamageTakenPatcher.GetDamageMult(DamageDifficulty.LoveTaps).Item1}x - {DamageTakenPatcher.GetDamageMult(DamageDifficulty.LoveTaps).Item2}x)",
                $"Hard ({DamageTakenPatcher.GetDamageMult(DamageDifficulty.Hard).Item1}x - {DamageTakenPatcher.GetDamageMult(DamageDifficulty.Hard).Item2}x)",
                $"Deathrun ({DamageTakenPatcher.GetDamageMult(DamageDifficulty.Deathrun).Item1}x - {DamageTakenPatcher.GetDamageMult(DamageDifficulty.Deathrun).Item2}x)",
                $"Kharaa ({DamageTakenPatcher.GetDamageMult(DamageDifficulty.Kharaa).Item1}x - {DamageTakenPatcher.GetDamageMult(DamageDifficulty.Kharaa).Item2}x)"
            ).WithDescription("Damage Taken");
            NitrogenBends = RegisterEntry(
                section: SectionSurvival,
                key: nameof(NitrogenBends),
                defaultValue: Difficulty3.Deathrun,
                description: "You get decompression sickness and take damage from surfacing too quickly. Ascend slowly "
                             + "and take care to let your safe diving depth adjust."
            ).WithChoiceOptionStringsOverride(
                "Normal (Inactive)",
                "Hard (Slower, lenient)",
                "Deathrun (Strict)"
            ).WithDescription("Nitrogen and the Bends");
            SurfaceAir = RegisterEntry(
                section: SectionSurvival,
                key: nameof(SurfaceAir),
                defaultValue: SurfaceAirMode.Deathrun,
                description: "Surface air is unbreathable on Deathrun difficulty."
            ).WithChoiceOptionStringsOverride(
                "Normal (Inactive)",
                "Deathrun (Always)"
            ).WithDescription("Surface Air Poisoning");
        }

        private void RegisterEnvironmentOptions()
        {
            CreatureAggression = RegisterEntry(
                section: SectionEnvironment,
                key: nameof(CreatureAggression),
                defaultValue: Difficulty4.Hard,
                description: "Creatures become more aggressive after 20 and 40 minutes and receive buffs to their vision. \n"
                             + "Normal: No changes. \n"
                             + "Hard: Creatures see you from further away. \n"
                             + "Deathrun: Creatures can sense you even when you're behind them. \n"
                             + "Kharaa: Creatures can sense you even through terrain."
            ).WithDescription("Creature Aggression");
            WaterMurkiness = RegisterEntry(
                section: SectionEnvironment,
                key: nameof(WaterMurkiness),
                defaultValue: Murkiness.Normal,
                description: "Increase the murkiness of the water, making it darker and more difficult to see."
            );
        }

        private void RegisterCostOptions()
        {
            PowerCosts = RegisterEntry(
                section: SectionCosts,
                key: nameof(PowerCosts),
                defaultValue: Difficulty4.Deathrun,
                description: "Increase power costs. Recharge speeds are also slower."
            ).WithChoiceOptionStringsOverride(
                "Normal (No changes)",
                $"Hard ({PowerPatcher.GetPowerCostMult(Difficulty4.Hard)}x)",
                $"Deathrun ({PowerPatcher.GetPowerCostMult(Difficulty4.Deathrun)}x)",
                $"Kharaa ({PowerPatcher.GetPowerCostMult(Difficulty4.Kharaa)}x)"
            ).WithDescription("Power Costs");
        }

        private void RegisterChallengeOptions()
        {
            FarmingChallenge = RegisterEntry(
                section: SectionChallenges,
                key: nameof(FarmingChallenge),
                defaultValue: Difficulty3.Normal,
                description: "Plants grow more slowly, making it more difficult to farm them."
            ).WithChoiceOptionStringsOverride(
                "Normal (No changes)",
                $"Hard (1/{FarmingChallengePatcher.GetDurationMult(Difficulty3.Hard)}x speed)",
                $"Deathrun (1/{FarmingChallengePatcher.GetDurationMult(Difficulty3.Deathrun)}x speed)"
            ).WithDescription("Challenge: Farming");
            PacifistChallenge = RegisterEntry(
                section: SectionChallenges,
                key: nameof(PacifistChallenge),
                defaultValue: false,
                description: "You cannot hurt animals; your knife does zero damage."
            ).WithDescription("Challenge: Pacifist");
        }

        private void RegisterUIOptions()
        {
            ShowHints = RegisterEntry(
                section: SectionUI,
                key: nameof(ShowHints),
                defaultValue: true,
                description: "Show helpful tips in the stats window in the main menu."
            ).WithDescription("Show Hints and Tips");
            ShowWarnings = RegisterEntry(
                section: SectionUI,
                key: nameof(ShowWarnings),
                defaultValue: Hints.Always,
                description: "Show warnings when you are about to do something harmful, like ascending very quickly."
            ).WithDescription("Show Warnings");
            NitrogenUiPosX = RegisterEntry(
                section: SectionUI,
                key: nameof(NitrogenUiPosX),
                defaultValue: 0.58f,
                description: "Sets the distance of the nitrogen UI from the left edge of the screen."
            ).WithDescription("Nitrogen UI Horiz. Position");
            NitrogenUiPosY = RegisterEntry(
                section: SectionUI,
                key: nameof(NitrogenUiPosY),
                defaultValue: 0.07f,
                description: "Sets the distance of the nitrogen UI from the top edge of the screen."
            ).WithDescription("Nitrogen UI Vert. Position");
            HideNitrogenUiInPda = RegisterEntry(
                section: SectionUI,
                key: nameof(HideNitrogenUiInPda),
                defaultValue: true,
                description: "Matches the behaviour of the vanilla depth compass and hides the nitrogen UI while the "
                             + "PDA is open."
            ).WithDescription("Hide Nitrogen UI in PDA");
        }

        protected override void RegisterControllingOptions() { }

        protected override void RegisterModOptions(HootModOptions modOptions)
        {
            modOptions.OnAddOptionToMenu += OnAddOptionToModMenu;
            modOptions.OnChanged += OnAnyOptionChanged;

            modOptions.AddText("dr_options_lockin_warning");
            // Add a preview of the score multiplier, which updates whenever the user changes an option.
            modOptions.AddDecorator(new ScoreMultPreviewText(this, "dr_options_multpreview"));

            modOptions.AddSeparator();
            modOptions.AddItem(ConfigPresets.CreatePresetButton(SelectedPreset, OnPresetChanged));

            modOptions.AddSeparator();
            modOptions.AddItem(PersonalCrushDepth.ToModChoiceOption());
            modOptions.AddItem(DamageTaken.ToModChoiceOption());
            modOptions.AddItem(NitrogenBends.ToModChoiceOption());
            modOptions.AddItem(SurfaceAir.ToModChoiceOption());

            modOptions.AddSeparator();
            modOptions.AddItem(CreatureAggression.ToModChoiceOption());
            modOptions.AddItem(WaterMurkiness.ToModChoiceOption());

            modOptions.AddSeparator();
            modOptions.AddItem(PowerCosts.ToModChoiceOption());

            modOptions.AddSeparator();
            modOptions.AddItem(FarmingChallenge.ToModChoiceOption());
            modOptions.AddItem(PacifistChallenge.ToModToggleOption());

            modOptions.AddSeparator();
            modOptions.AddText("dr_options_ui_infotext");
            modOptions.AddItem(ShowHints.ToModToggleOption());
            modOptions.AddItem(ShowWarnings.ToModChoiceOption());
            modOptions.AddItem(NitrogenUiPosX.ToModSliderOption(0f, 1f, stepSize: 0.01f));
            modOptions.AddItem(NitrogenUiPosY.ToModSliderOption(0f, 1f, stepSize: 0.01f));
            modOptions.AddItem(HideNitrogenUiInPda.ToModToggleOption());
        }

        private void OnAddOptionToModMenu(AddOptionToMenuEventArgs args)
        {
            if (args.IsMainMenu)
                return;

            ConfigEntryWrapperBase entry = GetEntryById(args.ID);
            // Don't do anything to UI options, those are always editable.
            if (entry.GetSection() == SectionUI)
                return;

            DeathrunInit._Log.Debug($"Locking down menu option '{args.ID}'.");
            // If the mod options menu is brought up in-game let the user look at, but not modify, the settings.
            HootModOptions.DisableOption(args.GameObject, _disabledOptionTint);
            // Additionally, change the value to the one that has been locked in for the current save.
            if (!SaveData.Main.Config.TryGetSavedValue(entry.GetKey(), out object value, out Type type))
            {
                DeathrunInit._Log.Warn($"Tried to adjust displayed value of in-game option '{args.ID}', but "
                                       + $"failed to find saved value!");
                return;
            }

            ChangeDisplayedOptionValue(args.GameObject, value, type);
        }

        private void ChangeDisplayedOptionValue(GameObject option, object value, Type type)
        {
            // Check for each of the different types of option this mod uses. Only one of these exists for each option.
            Toggle toggle = option.GetComponentInChildren<Toggle>();
            if (toggle != null)
            {
                toggle.SetIsOnWithoutNotify((bool)value);
                return;
            }

            uGUI_Choice choice = option.GetComponentInChildren<uGUI_Choice>();
            if (choice != null)
            {
                // Stop these changes from reaching the config file. Has no impact beyond this menu since all objects
                // are destroyed once it closes and the next rebuild will have the listeners on it again.
                choice.onValueChanged.RemoveAllListeners();

                // Try to set the value for enum-based choices.
                if (type.IsEnum || typeof(int).IsAssignableFrom(type))
                {
                    choice.value = (int)value;
                }
                else
                {
                    // Handle string-based choices.
                    DeathrunInit._Log.Debug("Using fallback choice override.");
                    choice.SetOptions(new[] { value.ToString() });
                    choice.value = 0;
                }

                return;
            }

            uGUI_SnappingSlider slider = option.GetComponentInChildren<uGUI_SnappingSlider>();
            if (slider != null)
            {
                slider.SetValueWithoutNotify((float)value);
                return;
            }
            DeathrunInit._Log.Warn($"Tried to adjust displayed value of in-game option {option.name} but failed "
                                   + $"to find option type.");
        }

        private void OnPresetChanged(string presetJson)
        {
            if (string.IsNullOrEmpty(presetJson))
                return;

            // Temporarily stop listening to these changes since we're about to change the whole config at once.
            ModOptions.OnChanged -= OnAnyOptionChanged;

            // Make sure the player cannot trap themselves into a cycle by loading a preset that has a different preset
            // in its settings.
            var preset = SelectedPreset.Value;
            FromJson(presetJson);
            // Override any preset contained inside the preset so the validation does not cause a loop.
            SelectedPreset.Entry.SetSerializedValue(preset);
            ModOptions.Validate();

            ModOptions.OnChanged += OnAnyOptionChanged;
        }

        private void OnAnyOptionChanged(object sender, OptionEventArgs optionEventArgs)
        {
            string section = GetEntryById(optionEventArgs.Id).GetSection();
            // Only consider options that influence the scores.
            if (section == SectionPresets || section == SectionUI)
                return;

            // When the user edits an option themselves, set their preset to "Custom".
            SelectedPreset.Entry.Value = ConfigPresets.CustomPresetId;
            ModOptions.Validate();
        }
    }
}
