using System;
using System.Collections.Generic;
using System.Numerics;
using Kit;

namespace ZombieR
{
    /// <summary>One night in the yard, from the first zombie to the last hit.</summary>
    public sealed class Night
    {
        /// <summary>No zombie climbs out closer to the player than this, and no lamp is lit closer than half of it.</summary>
        private const float FairDistance = 7f;
        private const float LampsFromMiddle = 6f, LampReach = 1f;
        private const int HeadDamage = 2, HeadPoints = 50, SpareLampPoints = 200;
        /// <summary>The rest wait in the ground until there is room.</summary>
        private const int MostAtOnce = 26;
        /// <summary>How fast the clock goes once the yard is empty and its lamp is taken.</summary>
        private const float Hurry = 3f;

        private readonly Dice dice;
        private readonly Func<int, Wave> waves;
        private readonly List<Zombie> zombies = new List<Zombie>();
        private readonly List<Breed> toRise = new List<Breed>();
        private Wave wave;
        private float hourAge, untilNext;
        private int lastGrave = -1;
        private bool lampOwed, hurries;

        public Player Player { get; } = new Player();
        public Gun Gun { get; } = new Gun();
        public Yard Yard { get; }
        public IReadOnlyList<Zombie> Zombies => zombies;
        /// <summary>Where an amber lamp waits to be taken, or null.</summary>
        public Vector2? Lamp { get; private set; }

        /// <summary>How many times the clock has struck since midnight.</summary>
        public int Hour { get; private set; }
        /// <summary>How far this hour is, from 0 to 1.</summary>
        public float HourShare => Math.Min(1f, hourAge / wave.Lasts);
        /// <summary>Seconds.</summary>
        public float Survived { get; private set; }
        public int Kills { get; private set; }
        public int Score { get; private set; }
        public bool Over => Player.Health == 0;

        private bool YardIsEmpty => zombies.Count == 0 && toRise.Count == 0;

        /// <summary>The zombie the gun points at, or null.</summary>
        public Zombie InSights => Aim.From(Player, Yard, zombies).Zombie;

        /// <param name="waves">Who rises in each hour, counted from midnight.</param>
        public Night(Yard yard, Dice dice, Func<int, Wave> waves)
        {
            Yard = yard;
            this.dice = dice;
            this.waves = waves;
            CallWave();
        }

        /// <summary>Moves the night on. With no time to pass, the player can still look round.</summary>
        public void Step(float dt, Controls controls, List<Happening> happenings)
        {
            if (Over) return;
            Player.Look(controls);
            if (dt <= 0f) return;
            Survived += dt;
            Player.Walk(dt, controls, Yard);
            var fire = controls.Fire || controls.Auto && InSights != null;
            if (Gun.Step(dt, fire, controls.Reload, happenings)) Shoot(happenings);
            PassTime(dt, happenings);
            Raise(dt, happenings);
            TendLamp(happenings);
            MoveZombies(dt, happenings);
        }

        private void Shoot(List<Happening> happenings)
        {
            var aim = Aim.From(Player, Yard, zombies);
            happenings.Add(new Happening(What.Shot, aim.At, aim.Height));
            if (aim.Stone) happenings.Add(new Happening(What.StoneHit, aim.At, aim.Height));
            var zombie = aim.Zombie;
            if (zombie == null) return;
            zombie.Hurt(aim.Head ? HeadDamage : 1);
            if (zombie.Health > 0)
            {
                happenings.Add(new Happening(What.ZombieHit, aim.At, aim.Height, zombie, aim.Head));
                return;
            }
            zombies.Remove(zombie);
            Kills++;
            var points = zombie.Breed.Points + (aim.Head ? HeadPoints : 0);
            Score += points;
            happenings.Add(new Happening(What.ZombieDown, aim.At, aim.Height, zombie, aim.Head, points));
        }

        private void PassTime(float dt, List<Happening> happenings)
        {
            hourAge += hurries ? dt * Hurry : dt;
            if (hourAge < wave.Lasts) return;
            Hour++;
            CallWave();
            happenings.Add(new Happening(What.HourStruck));
        }

        private void CallWave()
        {
            wave = waves(Hour);
            hourAge = untilNext = 0f;
            hurries = false;
            for (var i = 0; i < wave.Walkers; i++) toRise.Add(Breed.Walker);
            for (var i = 0; i < wave.Runners; i++) toRise.Add(Breed.Runner);
            for (var i = 0; i < wave.Brutes; i++) toRise.Add(Breed.Brute);
        }

        private void Raise(float dt, List<Happening> happenings)
        {
            untilNext -= dt;
            if (untilNext > 0f || toRise.Count == 0 || zombies.Count >= MostAtOnce) return;
            untilNext += wave.Gap;
            var fair = new List<int>();
            for (var i = 0; i < Yard.Graves.Count; i++)
                if (Vector2.Distance(Yard.Graves[i], Player.At) >= FairDistance) fair.Add(i);
            if (fair.Count > 1) fair.Remove(lastGrave);
            if (fair.Count == 0) return;
            lastGrave = fair[dice.Pick(fair.Count)];
            var next = dice.Pick(toRise.Count);
            var zombie = new Zombie(toRise[next], wave.Pace, Yard.Graves[lastGrave], Player.At, wave.KeepOff);
            toRise.RemoveAt(next);
            zombies.Add(zombie);
            lampOwed = true;
            happenings.Add(new Happening(What.Rose, zombie.At, 0f, zombie));
        }

        /// <summary>An empty yard lights one lamp. It heals one hit, or scores when there is nothing to heal.</summary>
        private void TendLamp(List<Happening> happenings)
        {
            if (Lamp is Vector2 lamp && Vector2.Distance(lamp, Player.At) < LampReach)
            {
                var points = Player.Health < Player.MostHealth ? 0 : SpareLampPoints;
                if (points == 0) Player.Heal();
                Score += points;
                Lamp = null;
                hurries = YardIsEmpty;
                happenings.Add(new Happening(What.LampTaken, lamp, points: points));
            }
            if (!lampOwed || !YardIsEmpty) return;
            lampOwed = false;
            do Lamp = Yard.OnTheHour(dice.Pick(12), LampsFromMiddle);
            while (Vector2.Distance(Lamp.Value, Player.At) < FairDistance / 2f);
            happenings.Add(new Happening(What.LampLit, Lamp.Value));
        }

        private void MoveZombies(float dt, List<Happening> happenings)
        {
            foreach (var zombie in zombies)
            {
                var did = zombie.Step(dt, Player, Yard);
                if (did == null || did == What.PlayerHit && !Player.Hurt()) continue;
                happenings.Add(new Happening(Over ? What.PlayerDown : did.Value, zombie.At, 0f, zombie));
                if (Over) return;
            }
            for (var i = 0; i < zombies.Count; i++)
            for (var j = 0; j < i; j++)
                Zombie.Part(zombies[i], zombies[j], Yard);
        }
    }
}
