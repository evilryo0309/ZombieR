using System.Numerics;

namespace ZombieR
{
    public enum What
    {
        HourStruck, Rose, Swing, PlayerHit, PlayerDown,
        Shot, StoneHit, ZombieHit, ZombieDown, ReloadStarted, Reloaded,
        LampLit, LampTaken,
    }

    /// <summary>One thing that happened during a step, for the sounds and the effects.</summary>
    public readonly struct Happening
    {
        public readonly What What;
        /// <summary>Where it happened, and how high above the ground.</summary>
        public readonly Vector2 At;
        public readonly float Height;
        /// <summary>The zombie it happened to, or null.</summary>
        public readonly Zombie Zombie;
        /// <summary>True for a shot in the head.</summary>
        public readonly bool Head;
        public readonly int Points;

        public Happening(What what, Vector2 at = default, float height = 0f, Zombie zombie = null, bool head = false, int points = 0)
        {
            What = what;
            At = at;
            Height = height;
            Zombie = zombie;
            Head = head;
            Points = points;
        }
    }
}
