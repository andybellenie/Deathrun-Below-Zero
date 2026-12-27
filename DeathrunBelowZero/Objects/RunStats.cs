using System;
using DeathrunBelowZero.Configuration;
using DeathrunBelowZero.Objects.Enums;

namespace DeathrunBelowZero.Objects
{
    /// <summary>
    /// Represents the stats stemming from a single run.
    /// </summary>
    [Serializable]
    internal struct RunStats
    {
        public RunAchievements achievements;
        public string causeOfDeath;
        public int deaths;
        public float depthReached;
        public float scoreBase;
        public float scoreMult;
        public float scoreBonus;
        public float scoreTotal;
        public double time;
        public bool victory;

        // Technical information that isn't really about what the player did.
        public int id;
        public string version;
        public GameModePresetId gameMode;
        public ConfigSave config;
    }
}
