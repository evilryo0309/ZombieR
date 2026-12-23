using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using ZombieR;

/// <summary>The player starts south of the only grave and looks straight at it.</summary>
public class GunTests
{
    private static readonly Controls Fire = new Controls(fire: true);

    private static Watch Facing(int walkers = 0, int runners = 0, int brutes = 0, Yard yard = null) =>
        new Watch(yard, _ => Watch.Of(walkers, runners, brutes)).Until(night => night.Zombies.Count > 0 && night.Zombies[0].Risen == 1f, _ => default);

    /// <summary>One press of the trigger, then time for the gun to be ready again.</summary>
    private static void Shoot(Watch watch, float tilt = 0f)
    {
        watch.Run(Watch.Tick, _ => new Controls(tilt: tilt, fire: true));
        watch.Wait(0.4f);
    }

    /// <summary>How far to look up or down to point at a height on the first zombie.</summary>
    private static float TiltTo(Night night, float height)
    {
        var far = Vector2.Distance(night.Zombies[0].At, night.Player.At);
        return (float)Math.Atan2(height - Player.EyeHeight, far) - night.Player.Pitch;
    }

    [Test]
    public void TwoShotsInTheBodyStopAWalker()
    {
        var watch = Facing(walkers: 1);

        Shoot(watch, TiltTo(watch.Night, 1f));
        Assert.That(watch.Count(What.ZombieHit), Is.EqualTo(1));
        Assert.That(watch.Night.Zombies.Count, Is.EqualTo(1));

        Shoot(watch);
        Assert.That(watch.Night.Zombies, Is.Empty);
        Assert.That(watch.Log.Single(h => h.What == What.ZombieDown).Head, Is.False);
    }

    [Test]
    public void OneShotInTheHeadStopsAWalker()
    {
        var watch = Facing(walkers: 1);

        Shoot(watch, TiltTo(watch.Night, Breed.Walker.HeadHeight));

        Assert.That(watch.Night.Zombies, Is.Empty);
        Assert.That(watch.Log.Single(h => h.What == What.ZombieDown).Head, Is.True);
    }

    [TestCase(1, 0, ExpectedResult = 1)]
    [TestCase(0, 1, ExpectedResult = 8)]
    public int ShotsInTheBodyThatOthersNeed(int runners, int brutes)
    {
        var watch = Facing(0, runners, brutes);
        var shots = 0;
        while (watch.Night.Zombies.Count > 0)
        {
            Shoot(watch, TiltTo(watch.Night, 1f));
            shots++;
        }
        return shots;
    }

    [Test]
    public void AShotOverTheHeadMisses()
    {
        var watch = Facing(walkers: 1);

        Shoot(watch, TiltTo(watch.Night, 2.4f));

        Assert.That(watch.Count(What.Shot), Is.EqualTo(1));
        Assert.That(watch.Count(What.ZombieHit) + watch.Count(What.ZombieDown), Is.Zero);
    }

    [Test]
    public void AShotIntoTheGroundInFrontMisses()
    {
        var watch = Facing(walkers: 1);

        // The line is half a metre under the ground by the time it reaches the zombie.
        Shoot(watch, TiltTo(watch.Night, -0.5f));

        Assert.That(watch.Count(What.Shot), Is.EqualTo(1));
        Assert.That(watch.Count(What.ZombieHit) + watch.Count(What.ZombieDown), Is.Zero);
    }

    [TestCase(1.78f, ExpectedResult = 0)]
    [TestCase(0.89f, ExpectedResult = 1)]
    public int OnlyThePartAboveTheGroundCanBeHitWhileItClimbsOut(float height)
    {
        var watch = new Watch(waves: _ => Watch.Of(walkers: 1)).Until(night => night.Zombies.Count > 0 && night.Zombies[0].Risen >= 0.5f, _ => default);

        Shoot(watch, TiltTo(watch.Night, height));

        return watch.Log.Count(h => h.Head);
    }

    [Test]
    public void AShotToTheSideMisses()
    {
        var watch = Facing(walkers: 1);

        watch.Run(Watch.Tick, _ => new Controls(turn: 0.15f, fire: true));

        Assert.That(watch.Count(What.Shot), Is.EqualTo(1));
        Assert.That(watch.Count(What.ZombieHit), Is.Zero);
    }

    [Test]
    public void ANearMissOfTheBodyStillCounts()
    {
        var watch = Facing(walkers: 1);
        var far = Vector2.Distance(watch.Night.Zombies[0].At, watch.Night.Player.At);

        // The line passes a hand's width beside the shoulder.
        watch.Run(Watch.Tick, _ => new Controls(turn: (Breed.Walker.Radius + 0.1f) / far, fire: true));

        Assert.That(watch.Count(What.ZombieHit), Is.EqualTo(1));
    }

    [Test]
    public void ALevelShotHitsTheBodyOfEveryKind()
    {
        foreach (var watch in new[] { Facing(walkers: 1), Facing(runners: 1), Facing(brutes: 1) })
        {
            Shoot(watch);
            var hit = watch.Log.Single(h => h.What == What.ZombieHit || h.What == What.ZombieDown);
            Assert.That(hit.Head, Is.False, hit.Zombie.Breed.Name);
        }
    }

    [Test]
    public void AnAutomaticGunFiresOnlyWhenItPointsAtAZombie()
    {
        var watch = Facing(walkers: 1);

        watch.Run(0.5f, night => new Controls(turn: 0.5f - night.Player.Yaw, auto: true));
        Assert.That(watch.Count(What.Shot), Is.Zero);

        watch.Run(0.1f, night => new Controls(turn: -night.Player.Yaw, auto: true));
        Assert.That(watch.Count(What.Shot), Is.EqualTo(1));
    }

    [Test]
    public void AStoneStopsTheShot()
    {
        var watch = Facing(walkers: 1, yard: Watch.Bare(new Stone(StoneKind.Column, new Vector2(0f, 3f), 0.5f, 3f)));

        Shoot(watch, TiltTo(watch.Night, 1f));

        Assert.That(watch.Count(What.ZombieHit), Is.Zero);
        var spark = watch.Log.Single(h => h.What == What.StoneHit);
        Assert.That(spark.At.Y, Is.EqualTo(2.5f).Within(0.01f));
    }

    [Test]
    public void AShotGoesOverALowStone()
    {
        var watch = Facing(walkers: 1, yard: Watch.Bare(new Stone(StoneKind.Headstone, new Vector2(0f, 0f), 0.5f, 1f)));

        Shoot(watch, TiltTo(watch.Night, Breed.Walker.HeadHeight));

        Assert.That(watch.Count(What.ZombieDown), Is.EqualTo(1));
    }

    [Test]
    public void OnlyTheNearerOfTwoIsHit()
    {
        var watch = new Watch(waves: _ => Watch.Of(walkers: 2, gap: 2.5f)).Until(night => night.Zombies.Count == 2 && night.Zombies[1].Risen == 1f, _ => default);

        Shoot(watch, TiltTo(watch.Night, 1f));

        Assert.That(Vector2.Distance(watch.Log.Single(h => h.What == What.ZombieHit).At, watch.Night.Zombies[0].At), Is.LessThan(1f));
        Assert.That(watch.Night.Zombies[0].Health, Is.LessThan(watch.Night.Zombies[1].Health));
    }

    [Test]
    public void HoldingTheTriggerFiresEightAndThenReloads()
    {
        var watch = new Watch();

        watch.Run(2.2f, _ => Fire);
        Assert.That(watch.Count(What.Shot), Is.EqualTo(8));
        Assert.That(watch.Night.Gun.Reloading, Is.True);

        watch.Run(0.9f, _ => Fire);
        Assert.That(watch.Count(What.Shot), Is.GreaterThan(8), "It did not come back after the reload");
        Assert.That(watch.Count(What.Reloaded), Is.EqualTo(1));
    }

    [Test]
    public void ThePlayerCanReloadEarlyButNotAFullGun()
    {
        var watch = new Watch();
        watch.Run(0.5f, _ => new Controls(reload: true));
        Assert.That(watch.Night.Gun.Reloading, Is.False);

        Shoot(watch);
        Assert.That(watch.Night.Gun.Rounds, Is.EqualTo(7));
        watch.Run(Watch.Tick, _ => new Controls(reload: true));
        Assert.That(watch.Night.Gun.Reloading, Is.True);
        watch.Wait(2f);
        Assert.That(watch.Night.Gun.Rounds, Is.EqualTo(8));
    }

    [Test]
    public void TheNightKnowsWhichZombieTheGunPointsAt()
    {
        var watch = Facing(walkers: 1);

        watch.Run(Watch.Tick, night => new Controls(tilt: TiltTo(night, 1f)));
        Assert.That(watch.Night.InSights, Is.SameAs(watch.Night.Zombies[0]));

        watch.Run(Watch.Tick, _ => new Controls(turn: 0.3f));
        Assert.That(watch.Night.InSights, Is.Null);
    }

    [Test]
    public void AHitSlowsAZombieForAMoment()
    {
        float Walked(bool shot)
        {
            var watch = Facing(brutes: 1);
            watch.Run(Watch.Tick, night => new Controls(tilt: TiltTo(night, 1f), fire: shot));
            var from = watch.Night.Zombies[0].At;
            watch.Wait(0.2f);
            return Vector2.Distance(from, watch.Night.Zombies[0].At);
        }

        Assert.That(Walked(true), Is.LessThan(Walked(false) * 0.6f));
    }
}
