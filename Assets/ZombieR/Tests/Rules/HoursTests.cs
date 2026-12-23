using System.Linq;
using NUnit.Framework;
using ZombieR;

/// <summary>Whether the night is fair, gets harder, and always ends.</summary>
public class HoursTests
{
    private static int Rising(int hour)
    {
        var wave = Hours.Wave(hour);
        return wave.Walkers + wave.Runners + wave.Brutes;
    }

    [Test]
    public void EveryHourSendsMoreThanTheOneBefore() =>
        Assert.That(Enumerable.Range(1, 40).All(hour => Rising(hour) > Rising(hour - 1)));

    [Test]
    public void TheyGetFasterThroughTheNightButNotForever()
    {
        Assert.That(Hours.Wave(0).Pace, Is.EqualTo(1f));
        Assert.That(Hours.Wave(5).Pace, Is.GreaterThan(1.2f));
        Assert.That(Hours.Wave(40).Pace, Is.LessThan(2f));
    }

    [Test]
    public void EveryoneOfAnHourRisesBeforeTheNextStrike()
    {
        for (var hour = 0; hour < 40; hour++)
            Assert.That(Hours.Wave(hour).Gap * Rising(hour), Is.LessThan(Hours.Wave(hour).Lasts), $"Hour {hour}");
    }

    [Test]
    public void RunnersComeFromTwoOClockAndBrutesFromFour()
    {
        Assert.That(Rising(0), Is.EqualTo(Hours.Wave(0).Walkers));
        var firstRunner = Enumerable.Range(0, 40).First(hour => Hours.Wave(hour).Runners > 0);
        var firstBrute = Enumerable.Range(0, 40).First(hour => Hours.Wave(hour).Brutes > 0);

        Assert.That(firstRunner, Is.EqualTo(2));
        Assert.That(firstBrute, Is.EqualTo(4));
        Assert.That(new[] { 4, 6, 8 }.Select(hour => Hours.Wave(hour).Brutes), Is.EqualTo(new[] { 1, 2, 3 }), "One more every two hours");
    }

    [Test]
    public void StandingStillEndsTheNightWithinAMinute() =>
        Assert.That(new Watch(Yard.Clock, Hours.Wave).Wait(120f).Night.Survived, Is.InRange(12f, 60f));

    [Test]
    public void RunningWithoutShootingEndsTheNight() =>
        Assert.That(Pilot.Typical(Pilot.OnlyRuns), Is.InRange(40f, 150f));

    [Test]
    public void ABeginnerGetsMoreThanAMinute() =>
        Assert.That(Pilot.Typical(Pilot.Beginner), Is.InRange(75f, 240f));

    [Test]
    public void ACarefulPlayerLastsMuchLongerThanABeginner() =>
        Assert.That(Pilot.Typical(Pilot.Careful), Is.GreaterThan(Pilot.Typical(Pilot.Beginner) * 1.3f));

    [Test]
    public void NobodyLastsForever()
    {
        foreach (var seed in Enumerable.Range(1, 5))
            Assert.That(Pilot.Play(Pilot.Careful, (uint)seed).Over, Is.True, $"Seed {seed} was still alive after half an hour");
    }
}
