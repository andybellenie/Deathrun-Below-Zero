using System.Linq;
using DeathrunBelowZero.Components;
using DeathrunBelowZero.Objects;
using UnityEngine;
using ILogHandler = HootLib.Interfaces.ILogHandler;

namespace DeathrunBelowZero.Handlers
{
    /// <summary>
    /// Responsible for dealing with the logistics of runs and the overall Deathrun save file. Adds new run data to
    /// highscores when the player dies.
    /// </summary>
    internal class RunHandler
    {

        public DeathrunStats ModStats;
        public ScoreHandler ScoreHandler;
        private ILogHandler _log;
        private string _deathCauseOverride;

        public RunHandler(ILogHandler log)
        {
            _log = log;
            ScoreHandler = new ScoreHandler(_log);
            GameEventHandler.OnPlayerDeath += OnDeath;
            DeathrunStats.LoadAsync().ContinueWith(task => Initialise(task.Result));
        }

        /// <summary>
        /// Set up as soon as we have finished loading existing data from disk.
        /// </summary>
        private void Initialise(DeathrunStats stats)
        {
            ModStats = stats;
            if (stats.version != DeathrunInit.VERSION)
                MigrateStats();
        }

        /// <summary>
        /// Migrate the stats from a prior version of this mod.
        /// </summary>
        private void MigrateStats()
        {
            _log.Info($"Migrating best runs (v{ModStats.version} --> v{DeathrunInit.VERSION})");

            // Recalculate to fix score calculations from prior versions.
            for (var index = 0; index < ModStats.bestRuns.Count; index++)
            {
                var run = ModStats.bestRuns[index];
                ScoreHandler.UpdateScore(ref run);
                ModStats.bestRuns[index] = run;
            }

            _ = ModStats.SaveAsync();
        }

        /// <summary>
        /// Add a newly completed run.
        /// </summary>
        public void AddCompletedRun(RunStats run)
        {
            run.version = DeathrunInit.VERSION;
            ScoreHandler.UpdateScore(ref run);
            ModStats.bestRuns.Add(run);
        }

        /// <summary>
        /// Add a completed run and immediately save the changes to disk. Prevents save scumming on death.
        /// </summary>
        /// <param name="run"></param>
        public void AddAndSaveRun(RunStats run)
        {
            AddCompletedRun(run);
            // Save immediately to prevent save scumming.
            _ = ModStats.SaveAsync();
            SaveData.Main.Save();
        }

        /// <inheritdoc cref="DeleteRun(int, float)"/>
        public void DeleteRun(RunStats run)
        {
            DeleteRun(run.id, run.scoreTotal);
        }

        /// <summary>
        /// Delete a run from the saved statistics.
        /// </summary>
        public void DeleteRun(int id, float scoreTotal)
        {
            ModStats.bestRuns = ModStats.bestRuns
                .Where(stats => stats.id != id && !Mathf.Approximately(stats.scoreTotal, scoreTotal))
                .ToList();
            _ = ModStats.SaveAsync();
        }

        /// <summary>
        /// Start a new run and set up everything for it to be tracked properly.
        /// </summary>
        public void StartNewRun(SaveData save)
        {
            int id = GetNewRunID();
            // Immediately save to keep track of the number of attempted runs, not just the number of deaths.
            _ = ModStats.SaveAsync();
            _log.Info($"Starting new run with id {id}");
            // The stats themselves do not need to be initialised because they are contained in a struct set up in
            // tandem with the save file. The struct defaults to values recognised as the player having done nothing.
            RunStatsTracker.InitStats(ref save.Stats, save.Config, id);
        }

        /// <summary>
        /// Figure out the cause of death from the type of damage that killed the player or an override set by a
        /// helper patch to capture cases the damage system does not cover.
        /// This works by some damage types <em>always</em> having a cause of death attached, so that causes are either
        /// never outdated or not applicable.
        /// </summary>
        private string GetCauseOfDeath(DamageType damageType)
        {
            if (!string.IsNullOrEmpty(_deathCauseOverride)
                && (damageType == DamageType.Normal || damageType == DamageType.Starve))
                return _deathCauseOverride;

            return damageType.ToString();
        }

        /// <summary>
        /// Get a unique id for a new run.
        /// </summary>
        private int GetNewRunID()
        {
            // Guard against a race condition which shouldn't really ever occur, but just in case.
            if (ModStats is null)
                return -1;
            return ModStats.totalRuns++;
        }

        private void OnDeath(Player player, DamageType damageType)
        {
            SaveData save = SaveData.Main;
            save.Stats.deaths++;
            save.Stats.causeOfDeath = GetCauseOfDeath(damageType);
            AddAndSaveRun(save.Stats);

            // Get the language lines and let the game insert stats variables for us.
            NotificationHandler.VanillaMessage("dr_run_death1",
                Mathf.Floor(DeathrunUtils.TimeToGameDays(save.Stats.time)), save.Stats.deaths);
            var deathCause = LocalisationHandler.GetLocalisedCauseOfDeath(save.Stats.causeOfDeath);
            NotificationHandler.VanillaMessage("dr_run_death2", deathCause);
        }

        /// <summary>
        /// Set an override for the cause of death for when the damage type alone just isn't enough.
        /// </summary>
        public void SetCauseOfDeathOverride(string cause)
        {
            _deathCauseOverride = cause;
            DeathrunInit._Log.Debug($"Setting death cause override: {_deathCauseOverride}");
        }

        /// <summary>
        /// Set an override for the cause of death for when the damage type alone just isn't enough.
        /// </summary>
        /// <param name="techType">The <see cref="TechType"/> of the thing or attacker causing the death.</param>
        public void SetCauseOfDeathOverride(TechType techType)
        {
            _deathCauseOverride = techType == TechType.None ? "Unknown Creature" : techType.AsString();
            DeathrunInit._Log.Debug($"Setting death cause override: {_deathCauseOverride}");
        }

        /// <summary>
        /// Set an override for the cause of death for when the damage type alone just isn't enough.
        /// </summary>
        /// <param name="gameObject">The attacker causing the death.</param>
        public void SetCauseOfDeathOverride(GameObject gameObject)
        {
            TechType techType = CraftData.GetTechType(gameObject);
            SetCauseOfDeathOverride(techType);
        }
    }
}
