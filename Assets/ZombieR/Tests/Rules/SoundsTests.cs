using System;
using System.Linq;
using Kit;
using NUnit.Framework;
using ZombieR;

public class SoundsTests
{
    [Test]
    public void EverythingThatHappensMakesASound([Values] What what)
    {
        var sound = Sounds.For(what);
        var samples = Synth.Render(sound.Notes, sound.Seconds);

        Assert.That(samples.Max(Math.Abs), Is.InRange(0.05f, 0.95f));
        Assert.That(sound.Notes.Max(n => n.Start + n.Length), Is.LessThanOrEqualTo(sound.Seconds + 1e-4f), "A note is cut off.");
    }

    [Test]
    public void TheNightLoopsWithoutAClickAndLeavesRoomForTheSounds()
    {
        var night = Synth.Render(Sounds.Night.Notes, Sounds.Night.Seconds, loop: true);

        Assert.That(night.Length, Is.EqualTo(24 * Synth.Rate));
        Assert.That(Math.Abs(night[0] - night[night.Length - 1]), Is.LessThan(0.02f));
        Assert.That(night.Max(Math.Abs), Is.InRange(0.2f, 0.9f));
    }
}
