using System;
using System.Numerics;

namespace ZombieR
{
    public sealed class Player
    {
        public const float Radius = 0.4f, EyeHeight = 1.5f, Speed = 3.4f;
        public const int MostHealth = 4;
        private const float HighestLook = 1.1f, LowestLook = -0.9f, SafeAfterHit = 1.2f;

        private float safeFor;

        /// <summary>The middle of the clock, a step back, so the first grave is straight ahead.</summary>
        public static readonly Vector2 Start = new Vector2(0f, -3f);

        public Vector2 At { get; private set; } = Start;
        /// <summary>Zero looks north. It grows as the player turns to the right.</summary>
        public float Yaw { get; private set; }
        /// <summary>Zero looks level. It grows as the player looks up.</summary>
        public float Pitch { get; private set; }

        /// <summary>How many hits are left. The last one ends the night.</summary>
        public int Health { get; private set; } = MostHealth;

        public Vector2 Ahead => new Vector2((float)Math.Sin(Yaw), (float)Math.Cos(Yaw));

        public void Look(Controls controls)
        {
            Yaw = (float)Math.IEEERemainder(Yaw + controls.Turn, Math.PI * 2.0);
            Pitch = Math.Clamp(Pitch + controls.Tilt, LowestLook, HighestLook);
        }

        /// <summary>Returns false when the player is still safe from the hit before.</summary>
        public bool Hurt()
        {
            if (safeFor > 0f) return false;
            safeFor = SafeAfterHit;
            Health--;
            return true;
        }

        public void Heal() => Health++;

        public void Walk(float dt, Controls controls, Yard yard)
        {
            safeFor -= dt;
            var step = Ahead * controls.Forward + new Vector2(Ahead.Y, -Ahead.X) * controls.Strafe;
            if (step.LengthSquared() > 1f) step = Vector2.Normalize(step);
            At = yard.Settle(At + step * (Speed * dt), Radius);
        }
    }
}
