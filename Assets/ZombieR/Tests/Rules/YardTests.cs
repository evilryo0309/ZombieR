using System;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using ZombieR;

/// <summary>The one scene of the game.</summary>
public class YardTests
{
    [Test]
    public void TheYardIsAClockWithAGraveAtEveryHour()
    {
        var hours = Yard.Clock.Graves.Select(grave => (int)Math.Round(Math.Atan2(grave.X, grave.Y) / (Math.PI / 6.0) + 12) % 12);

        Assert.That(hours.OrderBy(hour => hour), Is.EqualTo(Enumerable.Range(0, 12)));
        Assert.That(Yard.Clock.Graves.All(grave => grave.Length() < Yard.Radius));
    }

    [Test]
    public void NothingStandsWhereTheyRiseOrWhereThePlayerStarts()
    {
        foreach (var spot in Yard.Clock.Graves.Append(Player.Start))
        foreach (var stone in Yard.Clock.Stones)
            Assert.That(Vector2.Distance(spot, stone.At), Is.GreaterThan(stone.Radius + 0.4f), $"{stone.Kind} at {stone.At} covers {spot}");
    }

    [Test]
    public void TheBiggestZombieFitsBetweenAnyTwoStones()
    {
        var stones = Yard.Clock.Stones;
        for (var i = 0; i < stones.Count; i++)
        for (var j = 0; j < i; j++)
        {
            var gap = Vector2.Distance(stones[i].At, stones[j].At) - stones[i].Radius - stones[j].Radius;
            Assert.That(gap, Is.GreaterThan(Breed.Brute.Radius * 2f + 0.2f), $"{stones[i].At} and {stones[j].At}");
        }
    }
}
