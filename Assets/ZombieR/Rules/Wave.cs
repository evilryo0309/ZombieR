namespace ZombieR
{
    /// <summary>Who rises during one hour of the clock.</summary>
    public sealed class Wave
    {
        public int Walkers, Runners, Brutes;
        /// <summary>How many times their usual speed they walk.</summary>
        public float Pace;
        /// <summary>They come this close and then only stare. At zero they come all the way.</summary>
        public float KeepOff;
        /// <summary>Seconds between two of them.</summary>
        public float Gap;
        /// <summary>Seconds until the clock strikes the next hour.</summary>
        public float Lasts;
    }
}
