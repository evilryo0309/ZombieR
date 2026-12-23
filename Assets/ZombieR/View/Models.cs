using System.Collections.Generic;
using Kit;
using UnityEngine;

namespace ZombieR
{
    /// <summary>Every shape in the yard, built once when the game starts.</summary>
    public static class Models
    {
        private static readonly Ink Stone = Ink.Hex("#7C6E92"), StoneDark = Ink.Hex("#544765"), Earth = Ink.Hex("#352648");
        private static readonly Ink Bark = Ink.Hex("#4A3B58"), Skin = Ink.Hex("#8C7AA6"), Moon = Ink.Hex("#CFC6D6");

        /// <summary>The clock face over the gate, looking south at the yard.</summary>
        public static readonly Vector3 ClockFace = new Vector3(0f, 9.6f, 27f);
        public const float ClockRadius = 2.7f;

        public static Mesh Ground()
        {
            var model = new Model { Place = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)) };
            model.Use(DialInk.Disc).Disc(70f, 0f, 48);
            model.Use(Earth).Disc(Yard.Radius, -0.01f, 72);
            foreach (var radius in new[] { 3f, 9f, 15.4f }) model.Use(DialInk.Orbit).Ring(radius, radius + 0.07f, sides: 96, z: -0.02f);
            model.Use(DialInk.Tick).Ring(20.6f, 20.7f, sides: 120, z: -0.02f);
            for (var minute = 0; minute < 60; minute++)
            {
                var hour = minute % 5 == 0;
                model.Use(hour ? DialInk.Tick : DialInk.Orbit).TickMark(minute * Mathf.PI / 30f, hour ? 3.6f : 14.5f, 15.4f, hour ? 0.1f : 0.06f, -0.02f);
            }
            foreach (var grave in Yard.Clock.Graves)
            {
                model.Place = Matrix4x4.TRS(On(grave), Quaternion.LookRotation(On(grave)) * Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                model.Use(DialInk.Orbit).Ring(1.05f, 1.15f, sides: 24, z: -0.04f);
                model.Use(DialInk.Night).Disc(1.05f, -0.03f, 24);
            }
            return model.Build("Ground");
        }

        public static Mesh Stones()
        {
            var model = new Model();
            for (var i = 0; i < Yard.Clock.Stones.Count; i++)
            {
                var stone = Yard.Clock.Stones[i];
                model.Place = Matrix4x4.TRS(On(stone.At), Quaternion.LookRotation(-On(stone.At)), Vector3.one);
                switch (stone.Kind)
                {
                    case StoneKind.Headstone:
                        AddHeadstone(model, stone, i);
                        break;
                    case StoneKind.Column:
                        AddColumn(model, stone);
                        break;
                    case StoneKind.Tree:
                        AddTree(model, stone, i);
                        break;
                }
            }
            return model.Build("Stones");
        }

        private static void AddHeadstone(Model model, Stone stone, int number)
        {
            var lean = Matrix4x4.Rotate(Quaternion.Euler(Curve.Scatter(number) * 8f - 4f, 0f, Curve.Scatter(number, 1) * 10f - 5f));
            model.Place *= lean;
            model.Use(StoneDark).Box(new Vector3(0f, 0.1f, 0f), new Vector3(1.25f, 0.2f, 0.6f));
            model.Use(Stone).Box(new Vector3(0f, 0.6f, 0f), new Vector3(0.95f, 1f, 0.26f));
            model.Tube(new Vector3(0f, 1.08f, -0.13f), new Vector3(0f, 1.08f, 0.13f), 0.475f, 0.475f, 20);
            // A small dial instead of a name.
            model.Place *= Matrix4x4.Translate(new Vector3(0f, 1.02f, 0.14f));
            model.Use(DialInk.ThenDark).Ring(0.24f, 0.28f, sides: 24);
            for (var i = 0; i < 12; i++) model.TickMark(i * Mathf.PI / 6f, 0.16f, 0.22f, 0.025f);
        }

        private static void AddColumn(Model model, Stone stone)
        {
            model.Use(StoneDark).Box(new Vector3(0f, 0.15f, 0f), new Vector3(1.25f, 0.3f, 1.25f));
            model.Use(Stone).Tube(new Vector3(0f, 0.3f, 0f), new Vector3(0f, stone.Height - 0.45f, 0f), 0.46f, 0.38f, 10);
            model.Use(StoneDark).Box(new Vector3(0f, stone.Height - 0.32f, 0f), new Vector3(0.85f, 0.26f, 0.85f), 1.35f);
            model.Use(Stone).Box(new Vector3(0f, stone.Height - 0.09f, 0f), new Vector3(1.25f, 0.2f, 1.25f));
        }

        private static void AddTree(Model model, Stone stone, int number)
        {
            model.Use(Bark);
            AddBranch(model, Vector3.zero, Vector3.up, stone.Radius * 0.75f, stone.Height * 0.36f, 4, number * 17);
        }

        private static void AddBranch(Model model, Vector3 from, Vector3 way, float radius, float length, int left, int seed)
        {
            var to = from + way * length;
            model.Tube(from, to, radius, left == 0 ? 0f : radius * 0.62f, left > 2 ? 7 : 4);
            if (left == 0) return;
            var children = left > 2 ? 3 : 2;
            for (var i = 0; i < children; i++)
            {
                var turn = (i + Curve.Scatter(seed + i)) * 360f / children;
                var bent = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(28f + Curve.Scatter(seed + i, 2) * 34f, 0f, 0f) * Vector3.up;
                AddBranch(model, to, Vector3.Normalize(way * 0.75f + bent), radius * 0.6f, length * (0.62f + Curve.Scatter(seed + i, 3) * 0.24f), left - 1, seed * 3 + i + 1);
            }
        }

        /// <summary>The fence, and the clock tower behind it.</summary>
        public static Mesh Fence()
        {
            const int posts = 96;
            var model = new Model().Use(DialInk.Tick);
            for (var i = 0; i < posts; i++)
            {
                var turn = Quaternion.Euler(0f, i * 360f / posts, 0f);
                model.Place = Matrix4x4.TRS(turn * Vector3.forward * (Yard.Radius + 0.3f), turn, Vector3.one);
                var tall = i % 8 == 0;
                model.Use(tall ? Stone : DialInk.Tick).Tube(Vector3.zero, new Vector3(0f, tall ? 2.7f : 2.2f, 0f), tall ? 0.16f : 0.04f, tall ? 0.13f : 0.04f, tall ? 6 : 4);
                model.Tube(new Vector3(0f, tall ? 2.7f : 2.2f, 0f), new Vector3(0f, tall ? 3.1f : 2.45f, 0f), tall ? 0.22f : 0.08f, 0f, 4);
                foreach (var height in new[] { 0.5f, 1.95f }) model.Use(DialInk.Tick).Box(new Vector3(0f, height, 0f), new Vector3(1.48f, 0.06f, 0.05f));
            }
            AddTower(model);
            return model.Build("Fence");
        }

        private static void AddTower(Model model)
        {
            model.Place = Matrix4x4.Translate(new Vector3(ClockFace.x, 0f, ClockFace.z + 2.2f));
            model.Use(StoneDark).Box(new Vector3(0f, 6.6f, 0f), new Vector3(6.4f, 13.2f, 4f), 0.92f);
            model.Use(Stone).Box(new Vector3(0f, 13.4f, 0f), new Vector3(7f, 0.6f, 4.8f));
            model.Use(StoneDark).Box(new Vector3(0f, 15.4f, 0f), new Vector3(6.4f, 3.6f, 4.2f), 0.05f);
            model.Clear = 0.35f;
            model.Place = Matrix4x4.TRS(ClockFace, Quaternion.identity, Vector3.one);
            model.Use(DialInk.Orbit, 1f).Disc(ClockRadius + 0.35f, 0.02f, 48);
            model.Use(DialInk.Disc, 1f).Disc(ClockRadius, 0f, 48);
            model.Use(DialInk.Light, 1f);
            for (var i = 0; i < 60; i++)
                if (i % 5 == 0) model.TickMark(i * Mathf.PI / 30f, ClockRadius * 0.8f, ClockRadius * 0.94f, 0.12f, -0.02f);
            model.Clear = 0f;
        }

        /// <summary>One hand of the tower's clock, pointing at twelve.</summary>
        public static Mesh ClockHand(float length, float width)
        {
            var model = new Model { Clear = 0.35f };
            model.Use(DialInk.Now, 1f).TickMark(0f, -length * 0.16f, length, width);
            return model.Build("Clock hand");
        }

        /// <summary>The moon is the dial of the portfolio site. It follows the player, so it never comes closer.</summary>
        public static Mesh Sky()
        {
            var model = new Model { Clear = 1f, Place = Matrix4x4.TRS(new Vector3(-34f, 40f, 62f), Quaternion.LookRotation(new Vector3(-34f, 40f, 62f)), Vector3.one) };
            foreach (var orbit in new[] { 17f, 25f, 34f }) model.Use(Ink.Hex("#2A1F38"), 1f).Ring(orbit, orbit + 0.16f, sides: 96);
            model.Use(DialInk.Tick, 1f);
            for (var i = 0; i < 60; i++) model.TickMark(i * Mathf.PI / 30f, 10.6f, i % 5 == 0 ? 12f : 11.2f, 0.14f);
            model.Use(Moon, 1f).Disc(9.6f, 0f, 64);
            model.Use(Ink.Hex("#B3A8BF"), 1f);
            foreach (var (x, y, size) in new[] { (-3.4f, 2.6f, 1.7f), (2.8f, -3.2f, 2.3f), (4.2f, 3.6f, 1f), (-4.6f, -3.4f, 1.1f), (0.4f, 5.4f, 0.8f) })
            {
                var place = model.Place;
                model.Place = place * Matrix4x4.Translate(new Vector3(x, y, -0.05f));
                model.Disc(size, 0f, 24);
                model.Place = place;
            }
            for (var i = 0; i < 90; i++)
            {
                var way = Quaternion.Euler(-8f - Curve.Scatter(i) * 74f, Curve.Scatter(i, 1) * 360f, 0f);
                model.Place = Matrix4x4.TRS(way * Vector3.forward * 85f, way, Vector3.one);
                model.Use(i % 3 == 0 ? DialInk.Tick : DialInk.Orbit, 1f).Disc(i % 3 == 0 ? 0.2f : 0.16f, 0f, 6);
            }
            return model.Build("Sky");
        }

        /// <summary>A zombie of one breed, standing with its feet at the origin and its arms down. It looks along z.</summary>
        public static Mesh Zombie(Breed breed, out Vector3 hip)
        {
            float tall = breed.Height, wide = breed.Radius * 1.5f, head = breed.HeadRadius * 1.12f;
            var (hips, shoulders) = (tall * 0.5f, tall * 0.97f);
            hip = new Vector3(0f, hips, 0f);
            var cloth = breed == Breed.Runner ? Ink.Hex("#6B5B82") : breed == Breed.Brute ? Ink.Hex("#5A4775") : Ink.Hex("#74618E");
            var model = new Model();
            var neck = new Vector3(0f, shoulders, 0f);

            model.Move(Limbs.Body, hip);
            model.Use(cloth).Box(new Vector3(0f, (hips + shoulders) / 2f, 0f), new Vector3(wide * 0.72f, shoulders - hips, wide * 0.42f), 1.32f);
            model.Use(DialInk.ThenDark).Box(new Vector3(0f, hips, 0f), new Vector3(wide * 0.76f, tall * 0.09f, wide * 0.46f));
            // The torn hem of a coat.
            for (var i = -2; i <= 2; i++)
                model.Use(cloth).Box(new Vector3(i * wide * 0.15f, hips - tall * (0.09f + Curve.Scatter(i + 9) * 0.06f), wide * 0.19f), new Vector3(wide * 0.11f, tall * 0.13f, 0.03f), 1.5f);

            model.Move(Limbs.Head, neck);
            var face = new Vector3(0f, breed.HeadHeight, 0f);
            model.Use(DialInk.ThenDark).Tube(face + new Vector3(0f, 0f, -head * 0.45f), face + new Vector3(0f, 0f, head * 0.42f), head * 0.82f, head, 22);
            model.Use(Skin).Tube(neck + new Vector3(0f, -0.04f, 0f), face, head * 0.4f, head * 0.4f, 6);
            AddFace(model, face + new Vector3(0f, 0f, head * 0.43f), head, neck);
            if (breed == Breed.Brute) AddRim(model, face + new Vector3(0f, 0f, head * 0.2f), head, neck);

            foreach (var side in new[] { -1f, 1f })
            {
                var shoulder = new Vector3(side * wide * 0.5f, shoulders - tall * 0.05f, 0f);
                var hand = shoulder + new Vector3(side * 0.02f, -tall * 0.42f, 0f);
                model.Move(side < 0f ? Limbs.LeftArm : Limbs.RightArm, shoulder);
                model.Use(cloth).Tube(shoulder, Vector3.Lerp(shoulder, hand, 0.62f), wide * 0.13f, wide * 0.12f, 6);
                model.Use(Skin).Tube(Vector3.Lerp(shoulder, hand, 0.55f), hand, wide * 0.075f, wide * 0.06f, 5);
                for (var finger = -1; finger <= 1; finger++)
                    model.Tube(hand, hand + new Vector3(finger * wide * 0.06f, -tall * 0.075f, wide * 0.03f), wide * 0.026f, 0.004f, 4);

                var top = new Vector3(side * wide * 0.2f, hips, 0f);
                var foot = new Vector3(side * wide * 0.22f, 0.05f, 0f);
                model.Move(side < 0f ? Limbs.LeftLeg : Limbs.RightLeg, top);
                model.Use(DialInk.ThenDark).Tube(top, Vector3.Lerp(top, foot, 0.8f), wide * 0.17f, wide * 0.12f, 6);
                model.Use(Skin).Tube(Vector3.Lerp(top, foot, 0.75f), foot, wide * 0.075f, wide * 0.07f, 5);
                model.Use(StoneDark).Box(foot + new Vector3(0f, 0f, wide * 0.1f), new Vector3(wide * 0.2f, 0.1f, wide * 0.42f), 0.8f);
            }
            return model.Build(breed.Name);
        }

        /// <summary>The enemy's face in the dial look: a bright disc with a mouth. One half of it can go.</summary>
        private static void AddFace(Model model, Vector3 middle, float radius, Vector3 neck)
        {
            const float mouth = 0.42f;
            // The face looks along z, so seen from the front its x runs the other way.
            var front = Matrix4x4.TRS(middle, Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            foreach (var half in new[] { Limbs.Head, Limbs.HalfFace })
            {
                model.Move(half, neck);
                model.Place = front;
                var right = half == Limbs.Head;
                model.Use(DialInk.Then, 1f).Ring(0f, radius * 0.96f, right ? 0f : Mathf.PI + mouth, right ? Mathf.PI - mouth : Mathf.PI * 2f, 36);
                var side = right ? 1f : -1f;
                model.Place = front * Matrix4x4.Translate(new Vector3(side * radius * 0.36f, radius * 0.2f, -0.012f));
                model.Use(DialInk.Night, 1f).Disc(radius * 0.23f, 0f, 14);
                // A brow that slants down to the middle makes it angry.
                model.Use(DialInk.Then, 1f).Face(
                    new Vector3(side * radius * 0.28f, radius * 0.36f, -0.01f), new Vector3(-side * radius * 0.3f, radius * 0.36f, -0.01f),
                    new Vector3(-side * radius * 0.3f, -radius * 0.02f, -0.01f), new Vector3(side * radius * 0.28f, radius * 0.17f, -0.01f));
            }
            model.Place = Matrix4x4.identity;
        }

        /// <summary>The brute's head is a clock of its own.</summary>
        private static void AddRim(Model model, Vector3 middle, float radius, Vector3 neck)
        {
            model.Move(Limbs.Head, neck);
            model.Place = Matrix4x4.TRS(middle, Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            model.Use(DialInk.Then, 0.6f);
            for (var i = 0; i < 24; i++) model.TickMark(i * Mathf.PI / 12f, radius * 1.16f, radius * (i % 6 == 0 ? 1.42f : 1.28f), 0.025f);
            model.Place = Matrix4x4.identity;
        }

        /// <summary>The gun in the player's hand, with its barrel along z.</summary>
        public static Mesh Gun()
        {
            var model = new Model();
            model.Use(Ink.Hex("#5B4B70")).Box(new Vector3(0f, 0.035f, 0.1f), new Vector3(0.05f, 0.062f, 0.36f));
            model.Use(Ink.Hex("#463857")).Box(new Vector3(0f, -0.012f, 0.06f), new Vector3(0.044f, 0.045f, 0.24f));
            model.Use(Ink.Hex("#2E2140")).Tube(new Vector3(0f, 0.038f, 0.27f), new Vector3(0f, 0.038f, 0.3f), 0.018f, 0.018f, 10);
            model.Use(DialInk.Now, 0.55f).Box(new Vector3(0f, 0.072f, 0.255f), new Vector3(0.01f, 0.016f, 0.018f));
            model.Box(new Vector3(-0.0265f, 0.036f, 0.06f), new Vector3(0.004f, 0.012f, 0.19f));
            foreach (var side in new[] { -1f, 1f }) model.Use(Ink.Hex("#463857")).Box(new Vector3(side * 0.015f, 0.074f, -0.06f), new Vector3(0.01f, 0.02f, 0.02f));
            model.Place = Matrix4x4.TRS(new Vector3(0f, -0.09f, -0.045f), Quaternion.Euler(-14f, 0f, 0f), Vector3.one);
            model.Use(Ink.Hex("#3A2C48")).Box(Vector3.zero, new Vector3(0.042f, 0.16f, 0.07f));
            // The hand and the sleeve.
            model.Use(Ink.Hex("#C8B49A")).Box(new Vector3(0f, -0.005f, 0.008f), new Vector3(0.064f, 0.085f, 0.09f));
            model.Place = Matrix4x4.identity;
            model.Use(Ink.Hex("#C8B49A")).Tube(new Vector3(0.005f, -0.12f, -0.09f), new Vector3(0.015f, -0.17f, -0.2f), 0.034f, 0.038f, 8);
            model.Use(DialInk.Orbit).Tube(new Vector3(0.014f, -0.165f, -0.18f), new Vector3(0.05f, -0.3f, -0.52f), 0.052f, 0.075f, 8);
            return model.Build("Gun");
        }

        /// <summary>The lamp that waits in an empty yard.</summary>
        public static Mesh Lamp()
        {
            var model = new Model();
            model.Use(StoneDark).Tube(Vector3.zero, new Vector3(0f, 0.08f, 0f), 0.2f, 0.17f, 10);
            model.Use(DialInk.Now, 1f).Tube(new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.42f, 0f), 0.12f, 0.12f, 10);
            model.Use(DialInk.Light, 1f).Tube(new Vector3(0f, 0.14f, 0f), new Vector3(0f, 0.34f, 0f), 0.125f, 0.05f, 10);
            model.Use(StoneDark).Tube(new Vector3(0f, 0.42f, 0f), new Vector3(0f, 0.54f, 0f), 0.18f, 0.04f, 10);
            for (var i = 0; i < 4; i++)
            {
                var way = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 0.15f;
                model.Tube(way + new Vector3(0f, 0.06f, 0f), way + new Vector3(0f, 0.44f, 0f), 0.012f, 0.012f, 4);
            }
            return model.Build("Lamp");
        }

        private static Vector3 On(System.Numerics.Vector2 at) => new Vector3(at.X, 0f, at.Y);
    }
}
