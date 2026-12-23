using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZombieR
{
    /// <summary>What the line from the player's eye meets first.</summary>
    public readonly struct Aim
    {
        /// <summary>The zombie it meets, or null.</summary>
        public readonly Zombie Zombie;
        public readonly bool Head;
        /// <summary>True when a stone is in the way.</summary>
        public readonly bool Stone;
        /// <summary>Where it ends, and how high above the ground.</summary>
        public readonly Vector2 At;
        public readonly float Height;

        private const float Range = 60f;
        /// <summary>How far past a body a shot still counts, in radians. The head has to be met.</summary>
        private const float Forgiven = 0.03f;

        private Aim(Player player, float along, Zombie zombie, bool head, bool stone)
        {
            Zombie = zombie;
            Head = head;
            Stone = stone;
            At = player.At + player.Ahead * along;
            Height = Player.EyeHeight + (float)Math.Tan(player.Pitch) * along;
        }

        public static Aim From(Player player, Yard yard, IReadOnlyList<Zombie> zombies)
        {
            var nearest = Range;
            Zombie met = null;
            bool head = false, blocked = false;
            foreach (var stone in yard.Stones)
            {
                var along = ToColumn(player, stone.At, stone.Radius, stone.Height);
                if (along >= nearest) continue;
                nearest = along;
                blocked = true;
            }
            foreach (var zombie in zombies)
            {
                var breed = zombie.Breed;
                // While it climbs out, only the part above the ground can be hit.
                var sunk = (1f - zombie.Risen) * breed.HeadHeight;
                float toHead = ToBall(player, zombie.At, breed.HeadHeight - sunk, breed.HeadRadius), toBody = ToBody(player, zombie, breed.Height - sunk);
                var along = Math.Min(toHead, toBody);
                if (along >= nearest) continue;
                nearest = along;
                met = zombie;
                head = toHead < Range;
            }
            return new Aim(player, nearest, met, head, blocked && met == null);
        }

        private static float ToBody(Player player, Zombie zombie, float height)
        {
            var spare = Vector2.Distance(zombie.At, player.At) * Forgiven;
            return ToColumn(player, zombie.At, zombie.Breed.Radius + spare, height + spare);
        }

        /// <summary>Metres along the ground to an upright column, or infinity.</summary>
        private static float ToColumn(Player player, Vector2 at, float radius, float height)
        {
            var along = ToCircle(player, at, radius);
            var meets = Player.EyeHeight + Math.Tan(player.Pitch) * along;
            return meets >= 0.0 && meets <= height ? along : float.PositiveInfinity;
        }

        private static float ToBall(Player player, Vector2 at, float height, float radius)
        {
            var to = at - player.At;
            float cos = (float)Math.Cos(player.Pitch), sin = (float)Math.Sin(player.Pitch), up = height - Player.EyeHeight;
            var along = Vector2.Dot(to, player.Ahead) * cos + up * sin;
            var off = to.LengthSquared() + up * up - along * along;
            return along <= 0f || off > radius * radius ? float.PositiveInfinity : (along - (float)Math.Sqrt(radius * radius - off)) * cos;
        }

        private static float ToCircle(Player player, Vector2 at, float radius)
        {
            var to = at - player.At;
            var along = Vector2.Dot(to, player.Ahead);
            var off = to.LengthSquared() - along * along;
            return along <= 0f || off > radius * radius ? float.PositiveInfinity : along - (float)Math.Sqrt(radius * radius - off);
        }
    }
}
