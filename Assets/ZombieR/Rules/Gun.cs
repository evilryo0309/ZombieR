using System.Collections.Generic;

namespace ZombieR
{
    public sealed class Gun
    {
        public const int Magazine = 8;
        private const float ReloadFor = 1.1f, ShotEvery = 0.22f;

        private float untilReady, reloadLeft;

        public int Rounds { get; private set; } = Magazine;
        public bool Reloading => reloadLeft > 0f;
        /// <summary>How far the reload is, from 0 to 1.</summary>
        public float ReloadShare => Reloading ? 1f - reloadLeft / ReloadFor : 0f;

        /// <summary>Returns true when a shot leaves the gun. An empty gun reloads by itself.</summary>
        public bool Step(float dt, bool fire, bool reload, List<Happening> happenings)
        {
            untilReady -= dt;
            if (Reloading)
            {
                reloadLeft -= dt;
                if (Reloading) return false;
                Rounds = Magazine;
                happenings.Add(new Happening(What.Reloaded));
            }
            var shoots = fire && untilReady <= 0f;
            if (shoots)
            {
                Rounds--;
                untilReady = ShotEvery;
            }
            if (Rounds == 0 || reload && Rounds < Magazine)
            {
                reloadLeft = ReloadFor;
                happenings.Add(new Happening(What.ReloadStarted));
            }
            return shoots;
        }
    }
}
