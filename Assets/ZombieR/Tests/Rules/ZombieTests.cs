using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using ZombieR;

public class ZombieTests
{
    private static readonly Vector2 Grave = new Vector2(0f, 14f);

    [Test]
    public void AZombieClimbsOutOfAGraveBeforeItWalks()
    {
        var watch = new Watch(waves: _ => Watch.Of(walkers: 1));

        watch.Until(night => night.Zombies.Count == 1, _ => default);
        var zombie = watch.Night.Zombies[0];
        Assert.That(zombie.At, Is.EqualTo(Grave));
        Assert.That(zombie.Risen, Is.LessThan(0.1f));

        watch.Wait(0.5f);
        Assert.That(zombie.At, Is.EqualTo(Grave), "It walked while it was still in the ground");

        watch.Wait(3f);
        Assert.That(zombie.Risen, Is.EqualTo(1f));
        Assert.That(Vector2.Distance(zombie.At, watch.Night.Player.At), Is.LessThan(Vector2.Distance(Grave, watch.Night.Player.At) - 1f));
        Assert.That(watch.Count(What.Rose), Is.EqualTo(1));
    }

    [Test]
    public void ZombiesRiseOneByOneWithAGapBetweenThem()
    {
        var watch = new Watch(waves: _ => Watch.Of(walkers: 3, gap: 1f));

        watch.Wait(1.5f);
        Assert.That(watch.Count(What.Rose), Is.EqualTo(2));
        watch.Wait(1f);
        Assert.That(watch.Count(What.Rose), Is.EqualTo(3));
    }

    [Test]
    public void NoZombieRisesNextToThePlayer()
    {
        var watch = new Watch(Yard.Clock, _ => Watch.Of(walkers: 12, gap: 0.5f));
        var closest = float.MaxValue;

        // The player walks to the grave at twelve and waits on it.
        for (var i = 0; i < 400; i++)
        {
            var before = watch.Log.Count;
            watch.Run(Watch.Tick, night => new Controls(forward: night.Player.At.Y < 16f ? 1f : 0f));
            foreach (var rose in watch.Log.Skip(before).Where(h => h.What == What.Rose))
                closest = Math.Min(closest, Vector2.Distance(rose.At, watch.Night.Player.At));
        }

        Assert.That(watch.Count(What.Rose), Is.EqualTo(12));
        Assert.That(watch.Log.Where(h => h.What == What.Rose).Select(h => h.At).Distinct().Count(), Is.GreaterThan(4), "They all rose in the same few graves");
        Assert.That(closest, Is.GreaterThan(6f));
    }

    [Test]
    public void ARunnerOutrunsThePlayerAndAWalkerDoesNot()
    {
        Assert.That(Breed.Runner.Speed, Is.GreaterThan(Player.Speed));
        Assert.That(Breed.Walker.Speed, Is.LessThan(Player.Speed));
        Assert.That(Breed.Brute.Speed, Is.LessThan(Breed.Walker.Speed));
    }

    [Test]
    public void AQuickerHourSendsQuickerZombies()
    {
        float Walked(float pace)
        {
            var watch = new Watch(waves: _ => new Wave { Walkers = 1, Gap = 1f, Lasts = 1000f, Pace = pace });
            return Vector2.Distance(Grave, watch.Wait(3.4f).Night.Zombies[0].At);
        }

        Assert.That(Walked(1.5f), Is.EqualTo(Walked(1f) * 1.5f).Within(0.1f));
    }

    [Test]
    public void AZombieFindsItsWayRoundAStone()
    {
        var wall = new Stone(StoneKind.Column, new Vector2(0f, 6f), 2.5f, 3f);
        var watch = new Watch(Watch.Bare(wall), _ => Watch.Of(walkers: 1));

        watch.Until(night => night.Zombies.Count > 0 && Vector2.Distance(night.Zombies[0].At, night.Player.At) < 1.5f, _ => default, atMost: 25f);
    }

    [TestCase(0.5f, ExpectedResult = -1)]
    [TestCase(-0.5f, ExpectedResult = 1)]
    public int AZombiePassesAStoneOnTheShorterSide(float stoneX)
    {
        var watch = new Watch(Watch.Bare(new Stone(StoneKind.Column, new Vector2(stoneX, 6f), 1f, 3f)), _ => Watch.Of(walkers: 1));

        watch.Until(night => night.Zombies.Count > 0 && night.Zombies[0].At.Y < 6f, _ => default);

        return Math.Sign(watch.Night.Zombies[0].At.X);
    }

    [Test]
    public void TheNearerOfTwoStonesDecidesTheWayRound()
    {
        var near = new Stone(StoneKind.Column, new Vector2(0.4f, 11f), 0.5f, 3f);
        var far = new Stone(StoneKind.Column, new Vector2(-0.4f, 5f), 0.5f, 3f);
        foreach (var yard in new[] { Watch.Bare(near, far), Watch.Bare(far, near) })
        {
            var watch = new Watch(yard, _ => Watch.Of(walkers: 1)).Until(night => night.Zombies.Count > 0 && night.Zombies[0].At.Y < 12f, _ => default);
            Assert.That(watch.Night.Zombies[0].At.X, Is.LessThan(-0.2f));
        }
    }

    [Test]
    public void NoTwoRiseInTheSameGraveInARow()
    {
        var graves = new Watch(Yard.Clock, _ => new Wave { Walkers = 24, Gap = 0.1f, Lasts = 1000f, Pace = 1f, KeepOff = 5f }).Wait(5f)
            .Log.Where(h => h.What == What.Rose).Select(h => h.At).ToList();

        Assert.That(graves.Count, Is.EqualTo(24));
        Assert.That(graves.Zip(graves.Skip(1), (one, next) => one == next), Has.None.True);
    }

    [Test]
    public void TheYardHoldsTwentySixAndTheRestWaitForRoom()
    {
        var watch = new Watch(Yard.Clock, _ => new Wave { Walkers = 40, Gap = 0.1f, Lasts = 1000f, Pace = 1f, KeepOff = 5f });

        watch.Wait(10f);
        Assert.That(watch.Night.Zombies.Count, Is.EqualTo(26));

        watch.Until(night => night.Kills == 1, night => new Controls(turn: 0.02f, auto: true)).Wait(0.2f);
        Assert.That(watch.Night.Zombies.Count, Is.EqualTo(26));
        Assert.That(watch.Count(What.Rose), Is.EqualTo(27));
    }

    [Test]
    public void ZombiesDoNotStandInsideEachOther()
    {
        var watch = new Watch(waves: _ => Watch.Of(walkers: 6, gap: 0.3f));

        watch.Run(6f, _ => new Controls(forward: -0.3f));

        var zombies = watch.Night.Zombies;
        Assert.That(zombies.Count, Is.EqualTo(6));
        for (var i = 0; i < zombies.Count; i++)
        for (var j = 0; j < i; j++)
            Assert.That(Vector2.Distance(zombies[i].At, zombies[j].At), Is.GreaterThan(0.6f));
    }
}
