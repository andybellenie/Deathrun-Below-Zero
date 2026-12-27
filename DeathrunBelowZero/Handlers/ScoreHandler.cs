using System;
using System.Collections.Generic;
using System.Linq;
using DeathrunBelowZero.Configuration;
using DeathrunBelowZero.Objects;
using DeathrunBelowZero.Objects.Enums;
using UnityEngine;
using ILogHandler = HootLib.Interfaces.ILogHandler;

namespace DeathrunBelowZero.Handlers
{
    /// <summary>
    /// Responsible for dealing with the stats of individual runs and calculating and updating scores.
    /// </summary>
    internal class ScoreHandler
    {
        // Score given for finishing very quickly.
        private const float SpeedBonus = 10000f;
        private const float MinSpeedBonus = 1000f;
        private const float SpeedGraceHours = 5f;
        private const float SpeedMaxHours = 15f;
        // Score given for every "segment" of time survived.
        private const float SurvivalScoreBase = 1000f;
        // Score awarded for reaching the very bottom.
        private const float MaxDepthBonus = 5000f;
        // Extra score awarded for victory.
        private const float VictoryBonus = 10000f;
        // The additive score multipliers for each difficulty level.
        private const float HardMult = 0.1f;
        private const float DeathrunMult = 0.2f;
        private const float KharaaMult = 0.3f;
        // The flat bonuses for challenge settings.
        private const float SmallBonus = 1000f;
        private const float BigBonus = 2000f;
        private const float HardcoreBonus = 10000f;
        // After this many deaths the score cannot decrease any further (i.e. lose "all" points).
        private const int DeathsForMaxMalus = 7;
        // The minimum portion of your score you always retain even when racking up hundreds of deaths.
        private const float DeathMultFloor = 0.3f;
        // The extra score given for obtaining or managing certain things.
        private static readonly Dictionary<RunAchievements, float> _achievementRewards = new Dictionary<RunAchievements, float>
        {
            { RunAchievements.Seaglide, 500f },
            { RunAchievements.Exosuit, 2500f },
            { RunAchievements.HabitatBuilder, 1000f },
            { RunAchievements.ReinforcedSuit, 500f },
            { RunAchievements.UltraglideFins, 250f },
            { RunAchievements.DoubleTank, 100f },
            { RunAchievements.PlasteelTank, 250f },
            { RunAchievements.HighCapacityTank, 250f },
            { RunAchievements.WaterPark, 500f },
        };
        private ILogHandler _log;

        public ScoreHandler(ILogHandler log)
        {
            _log = log;
        }

        /// <summary>
        /// Compare two runs against each other to figure out which one was better.
        /// </summary>
        /// <returns>Less than zero if run1 was worse than run2, zero if they were equal, greater than zero if run1
        /// was better than run2.</returns>
        /// <seealso cref="Comparison{T}"/>
        public static int CompareRuns(RunStats run1, RunStats run2)
        {
            // Score is the primary deciding factor.
            if ((int)run1.scoreTotal != (int)run2.scoreTotal)
                return (int)(run1.scoreTotal - run2.scoreTotal);

            // If scores are equal, use the difficulty multiplier.
            if (!Mathf.Approximately(run1.scoreMult, run2.scoreMult))
                return (int)(run1.scoreMult - run2.scoreMult);
            // Or maybe victory?
            if (run1.victory != run2.victory)
                return (int)(run1.victory.ToFloat() - run2.victory.ToFloat());
            // Deaths??
            if (run1.deaths != run2.deaths)
                return run2.deaths - run1.deaths;
            // Depth or just give up.
            return (int)(run1.depthReached - run2.depthReached);
        }

        /// <summary>
        /// Recalculate and update the scoring for the given run.
        /// </summary>
        public void UpdateScore(ref RunStats stats)
        {
            _log.Debug($"Updating score for run with id {stats.id}");
            stats.scoreBase = CalculateScoreBase(stats);
            _log.Debug($"Base score: {stats.scoreBase}");

            stats.scoreBonus = CalculateScoreBonus(stats.config, stats.victory, stats.gameMode);
            _log.Debug($"Bonus: {stats.scoreBonus}");

            stats.scoreMult = CalculateScoreMultiplier(stats.config);
            _log.Debug($"Multiplier: {stats.scoreMult}");

            float total = (stats.scoreBase + stats.scoreBonus) * stats.scoreMult;
            total *= GetDeathMultiplier(stats.deaths);
            _log.Debug($"Total: {total}");

            // The formatting on the highscore window hates too many digits. This high a score should be unreachable
            // anyway but it's good to make sure.
            stats.scoreTotal = Mathf.Min(total, 999999f);
        }

        /// <summary>
        /// Get the baseline score earned by the player on the given run.
        /// </summary>
        public static float CalculateScoreBase(RunStats stats)
        {
            float hours = (float)(stats.time / 3600.0);
            // Speed score. Rewards finishing as fast as possible, but tapers off with more time used.
            // Maximum score is achievable within the grace hours, and zero points is reached at max hours.
            float speedScore = 0f;
            if (stats.victory && hours <= SpeedMaxHours)
            {
                float speedMult = 1f - Mathf.Clamp01((hours - SpeedGraceHours) / (SpeedMaxHours - SpeedGraceHours));
                speedScore = speedMult * (SpeedBonus - MinSpeedBonus) + MinSpeedBonus;
            }

            // Survival score. Rewards time survived but grows slower as time goes on. Points for every log-base2 hours
            // lived. Capped so that it can never outpace the bonus for speed.
            // E.g. 1 hour = 1, 2 hours = 2, 4 hours = 3, 8 hours = 4, etc.
            float logHours = Mathf.Log(hours + 1, 2f);
            float survivalScore = Mathf.Min(logHours * SurvivalScoreBase, SpeedBonus * 0.5f);

            float achievements = CalculateAchievementScore(stats.achievements);

            // Depth score is a linear function of how deep the player managed to get out of the total possible.
            float depthMult = Mathf.Clamp(stats.depthReached, 0f, 1600f) / 1600f;
            float depthScore = depthMult * MaxDepthBonus;

            return speedScore + survivalScore + achievements + depthScore;
        }

        /// <summary>
        /// Get the flat bonus the player earns for their config settings.
        /// </summary>
        public static float CalculateScoreBonus(ConfigSave config, bool victory, GameModePresetId gameMode)
        {
            float bonus = 0f;

            bonus += config.FarmingChallenge switch
            {
                Difficulty3.Hard => SmallBonus,
                Difficulty3.Deathrun => BigBonus,
                _ => 0f
            };
            bonus += config.PacifistChallenge ? BigBonus : 0f;

            // Extra bonus for finishing the game.
            if (victory)
                bonus += VictoryBonus;
            // Extra bonus for playing on hardcore.
            if (gameMode == GameModePresetId.Hardcore)
                bonus += HardcoreBonus;

            return bonus;
        }

        /// <summary>
        /// Get the overall multiplier the player earns for their config settings.
        /// <br /><br />
        /// <list type="bullet">
        /// <listheader>Some settings were intentionally ignored: </listheader>
        /// <item>All challenges (those get flat bonuses)</item>
        /// <item>All UI options</item>
        /// </list>
        /// </summary>
        public static float CalculateScoreMultiplier(ConfigSave config)
        {
            // The absolute worst the player can get is 1. No sticks, only carrots.
            float total = 1f;

            total += GetStandardMult(config.PersonalCrushDepth);
            // No bonus at all for "LoveTaps".
            total += GetStandardMult(config.DamageTaken);
            // The bends are super impactful. Reflect that in the scoring.
            total += GetStandardMult(config.NitrogenBends) * 2f;
            total += GetStandardMult(config.SurfaceAir);
            total += GetStandardMult(config.CreatureAggression);
            total += config.WaterMurkiness switch
            {
                Murkiness.Dark => HardMult,
                Murkiness.Darker => DeathrunMult,
                Murkiness.Darkest => KharaaMult,
                _ => 0f
            };
            total += GetStandardMult(config.PowerCosts);

            return total;
        }

        /// <summary>
        /// Calculate the score awarded for all the things the player has achieved in this run.
        /// </summary>
        private static float CalculateAchievementScore(RunAchievements achievements)
        {
            return _achievementRewards
                .Where(kvpair => achievements.IsUnlocked(kvpair.Key))
                .Sum(kvpair => kvpair.Value);
        }

        /// <summary>
        /// Get the (score-reducing) multiplier for the number of times the player died. Punishing at first but
        /// increases more slowly with more and more deaths. The first death is free!
        /// </summary>
        private static float GetDeathMultiplier(int deaths)
        {
            // Reaches 0 after $constant number of deaths.
            float malus = 1 - Mathf.Log(deaths, DeathsForMaxMalus);
            return Mathf.Clamp(malus, DeathMultFloor, 1f);
        }

        private static float GetStandardMult<TEnum>(TEnum setting) where TEnum : Enum
        {
            return setting.ToString() switch
            {
                "Hard" => HardMult,
                "Deathrun" => DeathrunMult,
                "Kharaa" => KharaaMult,
                _ => 0f
            };
        }
    }
}
