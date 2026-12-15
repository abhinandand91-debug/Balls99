using System;

namespace Balls99.Runtime
{
    public enum GameMode { Endless, Daily }

    /// <summary>
    /// Same board for every player on a given day: the row generator is seeded from the UTC date, so identical
    /// shots produce identical rows. A large odd multiplier spreads consecutive dates across the seed space.
    /// </summary>
    public static class DailySeed
    {
        public static DateTime TodayUtc => DateTime.UtcNow.Date;

        public static int For(DateTime day)
        {
            int key = day.Year * 10000 + day.Month * 100 + day.Day;
            unchecked
            {
                return key * 2654435 + 97;
            }
        }

        public static string Label(DateTime day) => day.ToString("MMM d").ToUpperInvariant();

        public static string Key(DateTime day) => day.ToString("yyyy-MM-dd");
    }
}
