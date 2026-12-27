using System;

namespace DeathrunBelowZero.Objects.Enums
{
    /// <summary>
    /// Represents things the player acquires or accomplishes during a run.
    /// </summary>
    [Flags]
    internal enum RunAchievements
    {
        None = 0,
        Seaglide = 0x1,
        Exosuit = 0x4,
        HabitatBuilder = 0x10,
        ReinforcedSuit = 0x100,
        LaserCutter = 0x400,
        UltraglideFins = 0x800,
        DoubleTank = 0x1000,
        PlasteelTank = 0x2000,
        HighCapacityTank = 0x4000,

        WaterPark = 0x10000,
    }

    internal static class RunAchievementsExtensions
    {

        /// <summary>
        /// Check whether the player has managed to unlock a specific flag.
        /// </summary>
        public static bool IsUnlocked(this RunAchievements achievements, RunAchievements flag)
        {
            return (achievements & flag) == flag;
        }

        /// <summary>
        /// Return a new achievement enum with the specified flag unlocked.
        /// </summary>
        public static RunAchievements Unlock(this RunAchievements achievements, RunAchievements unlock)
        {
            return achievements | unlock;
        }
    }
}
