using System;
using System.Numerics;

namespace ZombieR
{
    public sealed class Zombie
    {
        public const float RiseFor = 1.4f;
        /// <summary>The gap a zombie leaves between itself and the player when it stops to strike.</summary>
        public const float ArmsLength = 0.35f;
        private const float WindUp = 0.45f, SwingFor = 1.1f, Lunge = 0.25f;
        private const float StaggerFor = 0.3f, StaggerSpeed = 0.15f;

        private readonly float speed, keepOff;
        private float age, stagger, swing;

        public Breed Breed { get; }
        public Vector2 At { get; private set; }
        /// <summary>The way it faces, as a yaw.</summary>
        public float Yaw { get; private set; }
        public int Health { get; private set; }
        /// <summary>How far it has climbed out of the ground, from 0 to 1.</summary>
        public float Risen => Math.Min(1f, age / RiseFor);
        /// <summary>How far it has walked, for its steps.</summary>
        public float Walked { get; private set; }

        /// <summary>How far the swing of its arms is, from 0 to 1. Zero when it does not strike.</summary>
        public float SwingShare => swing / SwingFor;

        /// <param name="pace">How many times the usual speed of its breed it walks.</param>
        /// <param name="keepOff">It comes this close to the player and then only stares.</param>
        public Zombie(Breed breed, float pace, Vector2 at, Vector2 player, float keepOff = 0f)
        {
            this.keepOff = keepOff;
            Breed = breed;
            speed = breed.Speed * pace;
            At = at;
            Health = breed.Health;
            Face(player - at);
        }

        /// <summary>Returns what it did, or null when it only moved.</summary>
        public What? Step(float dt, Player player, Yard yard)
        {
            age += dt;
            stagger -= dt;
            if (Risen < 1f) return null;
            var gap = player.At - At;
            Face(gap);
            if (gap.Length() < keepOff) return null;
            var left = gap.Length() - (Breed.Radius + Player.Radius + ArmsLength);
            if (left > 0f && swing < WindUp)
            {
                var step = Math.Min(left, speed * (stagger > 0f ? StaggerSpeed : 1f) * dt);
                Walked += step;
                left -= step;
                At = yard.Settle(At + WayRound(gap, yard) * step, Breed.Radius);
            }
            if (swing > 0f) return Swing(dt, left);
            if (left > 0f) return null;
            swing = dt;
            return What.Swing;
        }

        private What? Swing(float dt, float left)
        {
            var before = swing;
            swing += dt;
            if (swing >= SwingFor) swing = 0f;
            return before < WindUp && before + dt >= WindUp && left <= Lunge ? What.PlayerHit : (What?)null;
        }

        public void Hurt(int damage)
        {
            Health -= damage;
            stagger = StaggerFor;
        }

        /// <summary>Moves two zombies out of each other.</summary>
        public static void Part(Zombie a, Zombie b, Yard yard)
        {
            if (a.Risen < 1f || b.Risen < 1f) return;
            var away = a.At - b.At;
            float far = away.Length(), apart = a.Breed.Radius + b.Breed.Radius;
            if (far >= apart) return;
            var push = (far > 0f ? away / far : Vector2.UnitX) * ((apart - far) / 2f);
            a.At = yard.Settle(a.At + push, a.Breed.Radius);
            b.At = yard.Settle(b.At - push, b.Breed.Radius);
        }

        private void Face(Vector2 way) => Yaw = (float)Math.Atan2(way.X, way.Y);

        /// <summary>The direction to walk in: at the player, or along the edge of the first stone in between.</summary>
        private Vector2 WayRound(Vector2 gap, Yard yard)
        {
            var far = gap.Length();
            var ahead = gap / far;
            var way = ahead;
            var first = far;
            foreach (var stone in yard.Stones)
            {
                var to = stone.At - At;
                float along = Vector2.Dot(to, ahead), side = to.X * ahead.Y - to.Y * ahead.X;
                var clear = stone.Radius + Breed.Radius + 0.1f;
                if (along <= 0f || along >= first || Math.Abs(side) >= clear) continue;
                first = along;
                var turn = Math.Asin(Math.Min(1f, clear / to.Length())) * (side < 0f ? -1.0 : 1.0);
                var straight = Vector2.Normalize(to);
                float cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
                way = new Vector2(straight.X * cos - straight.Y * sin, straight.X * sin + straight.Y * cos);
            }
            return way;
        }
    }
}
