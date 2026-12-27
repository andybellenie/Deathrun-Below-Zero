using System;
using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using DeathrunBelowZero.Components;
using DeathrunBelowZero.Components.NitrogenUI;
using DeathrunBelowZero.Configuration;
using DeathrunBelowZero.Handlers;
using DeathrunBelowZero.Objects;
using DeathrunBelowZero.Objects.Attributes;
using DeathrunBelowZero.Objects.Enums;
using DeathrunBelowZero.Objects.Exceptions;
using DeathrunBelowZero.Patches;
using HarmonyLib;
using HootLib;
using Nautilus.Handlers;
using UnityEngine;
using ILogHandler = HootLib.Interfaces.ILogHandler;

namespace DeathrunBelowZero
{
    [BepInPlugin(GUID, NAME, VERSION)]
    [BepInDependency("com.snmodding.nautilus", "1.0.0.42")]
    internal class DeathrunInit : BaseUnityPlugin
    {
        public const string GUID = "deathrun.belowzero";
        public const string NAME = "Deathrun Below Zero";
        public const string VERSION = "0.1.4";

        internal static Config _Config;
        internal static ILogHandler _Log;
        internal static RunHandler _RunHandler;

        // Persists across scenes, holds vital components.
        private GameObject _persistentObject;
        private Harmony _harmony;

        /// <summary>
        /// Called when a reset of all save-specific patches and changes is necessary so that everything is ready for
        /// immediately loading another save (or starting a new run).<br />
        /// This mostly concerns data sent to Nautilus like recipe changes.
        /// </summary>
        public static event Action OnReset;

        private void Awake()
        {
            _Log = new HootLogger(NAME);
            _Log.Info($"{NAME} v{VERSION} starting up.");
            CrashIfSmlHelper();

            // Create a holding GameObject under BepInEx's for data which should persist in both main menu and ingame.
            // Will not actually persist if the BepInEx manager object is not tagged with SceneCleanerPreserve.
            _persistentObject = new GameObject(NAME + " Components");
            _persistentObject.transform.SetParent(transform, false);

            // Registering config.
            _Config = new Config(Hootils.GetConfigFilePath(NAME), Info.Metadata);
            _Config.Setup();
            _Config.CreateModMenu(NAME, _persistentObject.transform);

            // Ensure the Reset event is always called just before the save data loads.
            WaitScreenHandler.RegisterEarlyLoadTask(NAME, _ => OnReset.Invoke(), "Preparing clean slate");
            // Register the in-game save game of the current run.
            SaveData.Main = SaveDataHandler.RegisterSaveDataCache<SaveData>();
            SaveData.Main.Init();

            try
            {
                InitHandlers();
                LanguageHandler.RegisterLocalizationFolder(Path.Combine("Assets", "Localization"));
                RegisterCommands();
                GameEventHandler.RegisterEvents();

                // Set up harmony patching so that we unpatch and re-patch every time the user enters the game.
                _harmony = new Harmony(GUID);
                // Patch everything that needs to be on regardless of settings.
                _Log.Debug("Applying general harmony patches.");
                _harmony.PatchTypesWithCategory(ApplyPatch.Always);
                OnReset += () => UnpatchHarmony(_harmony);
                // Set up mod loading tasks for anything save-specific that needs doing during the loading screen.
                WaitScreenHandler.RegisterEarlyAsyncLoadTask(NAME, OnEarlyModLoadingStage);
                WaitScreenHandler.RegisterLateAsyncLoadTask(NAME, OnLateModLoadingStage);
                _Log.Info("Startup complete. Save-slot filtering and the statistics window are disabled.");
            }
            catch (Exception ex)
            {
                DeathrunUtils.FatalError(ex);
            }
        }

        /// <summary>
        /// SMLHelper clashes with Nautilus in a multitude of ways and having both of them active is asking for
        /// anything from invisible player models over unbearable lag to save corruption. If SMLHelper is present,
        /// refuse to load.
        /// </summary>
        private void CrashIfSmlHelper()
        {
            if (!Chainloader.PluginInfos.ContainsKey("com.ahk1221.smlhelper"))
                return;

            _Log.InGameMessage($"{NAME} is incompatible with SMLHelper and has refused to load. Uninstall SMLHelper if "
                               + $"you want to play {NAME}.", true);
            DestroyImmediate(this);
            throw new SmlHelperIsPresentException();
        }

        /// <summary>
        /// Unpatch all harmony patches which should only be enabled with specific config settings.
        /// </summary>
        private void UnpatchHarmony(Harmony harmony)
        {
            try
            {
                _Log.Debug("Unpatching config-reliant harmony patches.");
                // Undo all config-reliant harmony patches so we can patch with a clean slate. Does nothing the first time
                // (telling Harmony to unpatch something it never patched is safe) but helps the mod not break when
                // trying to load into a game for the second time.
                harmony.UnpatchTypesWithCategory(ApplyPatch.Config);
            }
            catch (Exception ex)
            {
                DeathrunUtils.FatalError(ex);
            }
        }

        /// <summary>
        /// Execute all harmony patches that should only be applied with the right config options enabled. For that
        /// reason, they must be delayed until the game loads and the config is locked in.
        ///
        /// Some of these could totally run at the beginning of the game too, but why patch things when there's no
        /// need to?
        /// </summary>
        private void PatchHarmonyWithConfig(Harmony harmony, ConfigSave config)
        {
            try
            {
                _Log.Debug("Applying config-reliant harmony patches.");
                // I considered creating new categories for each config option but it's just not worth it when
                // each option only has 1-2 patching classes. Category-based unpatching is convenient enough.
                if (config.CreatureAggression != Difficulty4.Normal)
                    harmony.ApplyPatchType(typeof(AggressionPatcher));
                if (config.PersonalCrushDepth != Difficulty3.Normal && RequiresOxygen())
                    harmony.ApplyPatchType(typeof(CompassPatcher));
                if (config.DamageTaken != DamageDifficulty.Normal)
                    harmony.ApplyPatchType(typeof(DamageTakenPatcher));
                if (config.NitrogenBends != Difficulty3.Normal && RequiresOxygen())
                {
                    harmony.ApplyPatchType(typeof(NitrogenPatcher));
                    harmony.ApplyPatchType(typeof(SurvivalPatcher));
                }
                if (config.PowerCosts != Difficulty4.Normal)
                    harmony.ApplyPatchType(typeof(PowerPatcher));
                if (config.FarmingChallenge != Difficulty3.Normal)
                    harmony.ApplyPatchType(typeof(FarmingChallengePatcher));
                if (config.PacifistChallenge)
                    harmony.ApplyPatchType(typeof(PacifistPatcher));
            }
            catch (Exception ex)
            {
                DeathrunUtils.FatalError(ex);
            }
        }

        private void InitHandlers()
        {
            LocalisationHandler.Init();
            // Load statistics of all runs ever played.
            _RunHandler = new RunHandler(_Log);
            // Prepare in-game messaging.
            var notifications = _persistentObject.AddComponent<NotificationHandler>();
            _ = new WarningHandler(_Config, _Log, notifications, SaveData.Main);
            EncyclopediaHandler.Init();

            // Ensure that any variables are re-inserted into text when the language changes.
            Language.OnLanguageChanged += () => EncyclopediaHandler.FormatEncyEntries(SaveData.Main.Config);
            Language.OnLanguageChanged += () => TooltipHandler.OverrideVanillaTooltips(SaveData.Main.Config);
        }

        private IEnumerator OnEarlyModLoadingStage(WaitScreenHandler.WaitScreenTask task)
        {
            task.Status = "Setting up first aid quick slots";
            SaveData saveData = SaveData.Main;
            SetUpFirstAidKit();
            yield return null;

            task.Status = "Patching game according to mod settings";
            PatchHarmonyWithConfig(_harmony, saveData.Config);
        }

        /// <summary>
        /// Do everything that can only be set up once the config is locked in, i.e. either a new game was started or
        /// the save cache of an existing save was loaded during the loading process.
        /// Happens very early on in the loading process.
        /// </summary>
        private static void SetUpFirstAidKit()
        {
            // Add first aid kits to quick slots.
            CraftDataHandler.SetQuickSlotType(TechType.FirstAidKit, QuickSlotType.Selectable);
            CraftDataHandler.SetEquipmentType(TechType.FirstAidKit, EquipmentType.Hand);
        }

        /// <summary>
        /// Do all the necessary work to get the mod going which can only be done when the game has set up most of its
        /// systems and is about to be ready to play.
        /// </summary>
        private IEnumerator OnLateModLoadingStage(WaitScreenHandler.WaitScreenTask task)
        {
            ConfigSave config = SaveData.Main.Config;
            PreparePlayer(task, Player.main, config);
            // Wait a frame to reduce stuttering on weaker machines.
            yield return null;
        }

        /// <summary>
        /// Perform every save/config-specific change directly related to the player.
        /// </summary>
        private void PreparePlayer(WaitScreenHandler.WaitScreenTask task, Player player, ConfigSave config)
        {
            try
            {
                task.Status = "Setting up GUI";
                // Enable the tracker which updates all run statistics.
                player.gameObject.AddComponent<RunStatsTracker>();
                // Set up GUI components.
                TooltipHandler.OverrideVanillaTooltips(config);

                task.Status = "Preparing Player";
                // Enable crush depth if the player needs to breathe, i.e. is not in creative mode.
                if (config.PersonalCrushDepth != Difficulty3.Normal && RequiresOxygen())
                    player.tookBreathEvent.AddHandler(this, CrushDepthHandler.CrushPlayer);
                // Decrease the free health provided on respawn.
                if (config.DamageTaken != DamageDifficulty.Normal && player.liveMixin)
                    player.playerRespawnEvent.AddHandler(this, DamageTakenPatcher.DecreaseRespawnHealth);
                // Nitrogen and its UI if required by config and game mode settings.
                if (config.NitrogenBends != Difficulty3.Normal && RequiresOxygen())
                {
                    SafeDepthHud.Create();
                    player.gameObject.AddComponent<NitrogenHandler>();
                    player.gameObject.AddComponent<FastAscent>();
                }
            }
            catch (Exception ex)
            {
                DeathrunUtils.FatalError(ex);
            }
        }

        private static bool RequiresOxygen()
        {
            return GameModeManager.GetOption<bool>(GameOption.OxygenDepletes);
        }

        private void RegisterCommands()
        {
#if DEBUG
            ConsoleCommandsHandler.RegisterConsoleCommand<Action>("loc", DumpLocation);
#endif
        }

        private void DumpLocation()
        {
            _Log.Info($"Current location: {Player.main.transform.position}");
            _Log.InGameMessage($"Current location: {Player.main.transform.position}");
        }
    }
}
