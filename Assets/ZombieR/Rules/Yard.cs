using System;
using System.Collections.Generic;
using System.Numerics;

namespace ZombieR
{
    public enum StoneKind { Headstone, Column, Tree }

    /// <summary>Something round that stands in the yard and stops feet and bullets.</summary>
    public readonly struct Stone
    {
        public readonly StoneKind Kind;
        public readonly Vector2 At;
        public readonly float Radius, Height;

        public Stone(StoneKind kind, Vector2 at, float radius, float height)
        {
            Kind = kind;
            At = at;
            Radius = radius;
            Height = height;
        }
    }

    /// <summary>The one scene. Seen from above, X is east and Y is north, in metres, with 0, 0 in the middle.</summary>
    public sealed class Yard
    {
        /// <summary>Where the fence stands.</summary>
        public const float Radius = 22f;

        /// <summary>Where they climb out of the ground.</summary>
        public readonly IReadOnlyList<Vector2> Graves;
        public readonly IReadOnlyList<Stone> Stones;

        public Yard(IReadOnlyList<Stone> stones, IReadOnlyList<Vector2> graves)
        {
            Stones = stones;
            Graves = graves;
        }

        /// <summary>A yard laid out as a clock, with a grave at every hour.</summary>
        public static readonly Yard Clock = LayOut();

        /// <summary>The point <paramref name="far"/> from the middle where the hour hand points at <paramref name="hour"/>.</summary>
        public static Vector2 OnTheHour(float hour, float far)
        {
            var angle = hour * Math.PI / 6.0;
            return new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle)) * far;
        }

        /// <summary>The nearest place to <paramref name="at"/> where something this wide can stand.</summary>
        public Vector2 Settle(Vector2 at, float radius)
        {
            foreach (var stone in Stones)
            {
                var away = at - stone.At;
                float apart = stone.Radius + radius, far = away.Length();
                if (far < apart) at = stone.At + (far > 0f ? away / far : Vector2.UnitX) * apart;
            }
            var limit = Radius - radius;
            return at.LengthSquared() > limit * limit ? Vector2.Normalize(at) * limit : at;
        }

        private static Yard LayOut()
        {
            var graves = new List<Vector2>();
            var stones = new List<Stone>();
            for (var hour = 0; hour < 12; hour++)
            {
                graves.Add(OnTheHour(hour, 17.4f));
                stones.Add(new Stone(StoneKind.Headstone, OnTheHour(hour, 19.2f), 0.6f, 1.5f));
                if (hour % 2 == 1) stones.Add(new Stone(StoneKind.Column, OnTheHour(hour, 9f), 0.55f, 4.4f));
            }
            foreach (var (hour, far) in new[] { (0.5f, 13.2f), (3.5f, 14.4f), (4.6f, 12.4f), (7.4f, 14f), (9.5f, 12.8f), (11.4f, 14.6f) })
                stones.Add(new Stone(StoneKind.Tree, OnTheHour(hour, far), 0.4f, 5.5f));
            return new Yard(stones, graves);
        }
    }
}
