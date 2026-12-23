using System;

namespace ZombieR
{
    /// <summary>Who rises in each hour of the night. It has no last hour.</summary>
    public static class Hours
    {
        /// <summary>Seconds between two strikes of the clock.</summary>
        private const float HourLasts = 25f;
        /// <summary>The part of an hour in which they rise. The rest is a pause for a player who has kept up.</summary>
        private const float RiseFor = 17f;

        private const float FastestPace = 1.7f, PacePerHour = 0.09f;

        /// <summary>Behind the title they gather round the player and stare.</summary>
        public static readonly Wave Title = new Wave { Walkers = 9, Runners = 2, Brutes = 1, Gap = 0.4f, Lasts = float.MaxValue, Pace = 1f, KeepOff = 5f };

        /// <param name="hour">Counted from midnight, which is 0.</param>
        public static Wave Wave(int hour)
        {
            int walkers = 5 + hour * 2, runners = hour < 2 ? 0 : hour + hour * hour / 12, brutes = hour < 4 ? 0 : (hour - 2) / 2;
            return new Wave
            {
                Walkers = walkers,
                Runners = runners,
                Brutes = brutes,
                Pace = Math.Min(FastestPace, 1f + PacePerHour * hour),
                Gap = RiseFor / (walkers + runners + brutes),
                Lasts = HourLasts,
            };
        }
    }
}
