using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using ZombieR;

public class NightTests
{
    private static bool Reaches(Night night) =>
        night.Zombies.Any(zombie => Vector2.Distance(zombie.At, night.Player.At) < zombie.Breed.Radius + Player.Radius + Zombie.ArmsLength + 0.02f);

    private static Watch Caught(int walkers = 1) =>
        new Watch(waves: _ => Watch.Of(walkers: walkers)).Until(Reaches, _ => default);

    [Test]
    public void AZombieSwingsBeforeItHurts()
    {
        var watch = Caught();

        watch.Wait(0.2f);
        Assert.That(watch.Night.Player.Health, Is.EqualTo(4), "There was no time to get away");
        Assert.That(watch.Count(What.Swing), Is.EqualTo(1));

        watch.Wait(0.5f);
        Assert.That(watch.Night.Player.Health, Is.EqualTo(3));
        Assert.That(watch.Count(What.PlayerHit), Is.EqualTo(1));
    }

    [Test]
    public void ThePlayerCanStepBackFromASwing()
    {
        var watch = Caught();

        watch.Until(_ => watch.Count(What.Swing) == 1, _ => default, atMost: 1f);
        watch.Run(0.8f, _ => new Controls(forward: -1f));

        Assert.That(watch.Night.Player.Health, Is.EqualTo(4));
    }

    [Test]
    public void ManyZombiesCannotHurtThePlayerAllAtOnce()
    {
        var watch = Caught(walkers: 5);

        watch.Until(night => night.Player.Health < 4, _ => default);
        watch.Wait(0.9f);

        Assert.That(watch.Night.Player.Health, Is.EqualTo(3));
    }

    [Test]
    public void TheFourthHitEndsTheNight()
    {
        var watch = Caught(walkers: 3).Wait(60f);

        Assert.That(watch.Night.Over, Is.True);
        Assert.That(watch.Count(What.PlayerHit), Is.EqualTo(3));
        Assert.That(watch.Count(What.PlayerDown), Is.EqualTo(1));
        Assert.That(watch.Log.Last().What, Is.EqualTo(What.PlayerDown));
        Assert.That(watch.Night.Survived, Is.LessThan(30f));
    }

    [Test]
    public void NothingMovesOnceTheNightIsOver()
    {
        var watch = Caught(walkers: 3).Wait(60f);
        var (survived, happened) = (watch.Night.Survived, watch.Log.Count);

        watch.Night.Step(1f, new Controls(forward: 1f, fire: true), watch.Log);

        Assert.That(watch.Night.Survived, Is.EqualTo(survived));
        Assert.That(watch.Log.Count, Is.EqualTo(happened));
    }

    [Test]
    public void TheClockStrikesEachHourAndSendsTheNextWave()
    {
        var watch = new Watch(waves: hour => Watch.Of(walkers: hour, lasts: 3f));

        watch.Wait(2.9f);
        Assert.That(watch.Night.Hour, Is.EqualTo(0));
        Assert.That(watch.Night.HourShare, Is.EqualTo(0.97f).Within(0.01f));
        watch.Wait(3f);
        Assert.That(watch.Night.Hour, Is.EqualTo(1));
        Assert.That(watch.Count(What.HourStruck), Is.EqualTo(1));
        watch.Wait(3f);
        Assert.That(watch.Night.Hour, Is.EqualTo(2));
        Assert.That(watch.Count(What.Rose), Is.EqualTo(3), "One in the first hour and two in the second");
        Assert.That(watch.Night.Survived, Is.EqualTo(8.9f).Within(0.05f));
    }

    [Test]
    public void AZombieLeftOverStaysWhenTheClockStrikes()
    {
        var watch = new Watch(waves: hour => Watch.Of(walkers: hour == 0 ? 1 : 0, lasts: 2f)).Wait(3f);

        Assert.That(watch.Night.Hour, Is.EqualTo(1));
        Assert.That(watch.Night.Zombies.Count, Is.EqualTo(1));
    }

    /// <summary>Stands still, turns to the first zombie and shoots it.</summary>
    private static Controls ShootTheFirst(Night night)
    {
        if (night.Zombies.Count == 0) return default;
        var gap = night.Zombies[0].At - night.Player.At;
        var turn = (float)Math.IEEERemainder(Math.Atan2(gap.X, gap.Y) - night.Player.Yaw, Math.PI * 2.0);
        return new Controls(turn: turn, tilt: -0.05f - night.Player.Pitch, fire: night.Zombies[0].Risen == 1f);
    }

    /// <summary>Walks to the lamp.</summary>
    private static Controls ToTheLamp(Night night)
    {
        if (night.Lamp == null) return default;
        var gap = night.Lamp.Value - night.Player.At;
        return new Controls(forward: 1f, turn: (float)Math.Atan2(gap.X, gap.Y) - night.Player.Yaw);
    }

    [Test]
    public void AnEmptyYardLightsALampThatHealsOneHit()
    {
        var watch = Caught(walkers: 2).Until(night => night.Player.Health == 3, _ => default);
        Assert.That(watch.Night.Lamp, Is.Null);

        watch.Until(night => night.Zombies.Count == 0, ShootTheFirst).Wait(0.1f);
        Assert.That(watch.Night.Lamp, Is.Not.Null);
        Assert.That(watch.Count(What.LampLit), Is.EqualTo(1));

        watch.Until(night => night.Player.Health == 4, ToTheLamp);
        Assert.That(watch.Night.Lamp, Is.Null);
        Assert.That(watch.Count(What.LampTaken), Is.EqualTo(1));
    }

    [Test]
    public void ALampIsNeverLitAtThePlayersFeet()
    {
        for (uint seed = 1; seed <= 20; seed++)
        {
            var watch = new Watch(waves: _ => Watch.Of(walkers: 1), seed: seed).Until(night => night.Player.At.Y > 6f, _ => new Controls(forward: 1f));

            watch.Until(night => night.Lamp != null, ShootTheFirst);

            Assert.That(Vector2.Distance(watch.Night.Lamp.Value, watch.Night.Player.At), Is.GreaterThan(3.4f), $"Seed {seed}");
        }
    }

    [Test]
    public void ALampIsWorthPointsToAPlayerWhoIsNotHurt()
    {
        var watch = new Watch(waves: _ => Watch.Of(walkers: 1)).Until(night => night.Lamp != null, ShootTheFirst);
        var before = watch.Night.Score;

        watch.Until(night => night.Lamp == null, ToTheLamp);

        Assert.That(watch.Night.Score - before, Is.EqualTo(200));
        Assert.That(watch.Night.Player.Health, Is.EqualTo(4));
    }

    [Test]
    public void TakingTheLampOfAnEmptyYardBringsTheNextHourSooner()
    {
        var watch = new Watch(waves: hour => Watch.Of(walkers: hour == 0 ? 1 : 0, lasts: 60f)).Until(night => night.Lamp != null, ShootTheFirst);
        var share = watch.Night.HourShare;
        watch.Wait(3f);
        Assert.That(watch.Night.HourShare - share, Is.EqualTo(3f / 60f).Within(0.001f), "The clock waits for a player who rests by the lamp");

        watch.Until(night => night.Lamp == null, ToTheLamp);
        share = watch.Night.HourShare;
        var survived = watch.Night.Survived;
        watch.Wait(3f);
        Assert.That(watch.Night.HourShare - share, Is.EqualTo(9f / 60f).Within(0.002f));
        Assert.That(watch.Night.Survived - survived, Is.EqualTo(3f).Within(0.02f), "The player's own time runs as before");

        watch.Until(night => night.Hour == 1, _ => default);
        watch.Wait(3f);
        Assert.That(watch.Night.HourShare, Is.EqualTo(3f / 60f).Within(0.001f), "The next hour is a whole one");
    }

    [Test]
    public void ALampTakenWithZombiesAboutDoesNotHurryTheClock()
    {
        var watch = new Watch(waves: hour => Watch.Of(walkers: 1, lasts: 20f)).Until(night => night.Lamp != null, ShootTheFirst);
        watch.Until(night => night.Hour == 1 && night.Zombies.Count == 1, _ => default);

        watch.Until(night => night.Lamp == null, ToTheLamp);
        var share = watch.Night.HourShare;
        watch.Wait(1f);

        Assert.That(watch.Night.HourShare - share, Is.EqualTo(1f / 20f).Within(0.002f));
    }

    [Test]
    public void NoLampIsLitWhileMoreAreStillToRise()
    {
        var watch = new Watch(waves: _ => Watch.Of(walkers: 2, gap: 8f));

        watch.Until(night => night.Kills == 1, ShootTheFirst).Wait(0.5f);

        Assert.That(watch.Night.Lamp, Is.Null);
    }

    [Test]
    public void KillsScoreAndAHeadShotScoresMore()
    {
        int Scored(float height)
        {
            var watch = new Watch(waves: _ => Watch.Of(walkers: 1)).Until(night => night.Zombies.Count == 1 && night.Zombies[0].Risen == 1f, _ => default);
            watch.Until(night => night.Kills == 1, night =>
            {
                var far = Vector2.Distance(night.Zombies[0].At, night.Player.At);
                return new Controls(tilt: (float)Math.Atan2(height - Player.EyeHeight, far) - night.Player.Pitch, fire: true);
            });
            Assert.That(watch.Log.Single(h => h.What == What.ZombieDown).Points, Is.EqualTo(watch.Night.Score));
            return watch.Night.Score;
        }

        Assert.That(Scored(1f), Is.EqualTo(100));
        Assert.That(Scored(Breed.Walker.HeadHeight), Is.EqualTo(150));
    }
}
