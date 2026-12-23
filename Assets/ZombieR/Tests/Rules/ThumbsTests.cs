using NUnit.Framework;
using ZombieR;

/// <summary>Two thumbs on a phone of 390 by 844.</summary>
public class ThumbsTests
{
    private static Finger At(int id, float x, float y, bool began = false) => new Finger(id, x, y, began);

    private static Controls Read(Thumbs thumbs, params Finger[] fingers) => thumbs.Read(fingers, 390f, 844f);

    [Test]
    public void TheLeftThumbWalksTowardsWhereItIsPushed()
    {
        var thumbs = new Thumbs();
        Assert.That(Read(thumbs, At(0, 100f, 200f, began: true)).Forward, Is.Zero);

        var up = Read(thumbs, At(0, 100f, 300f));
        Assert.That(up.Forward, Is.EqualTo(1f));
        Assert.That(up.Strafe, Is.EqualTo(0f));

        var left = Read(thumbs, At(0, 0f, 200f));
        Assert.That(left.Strafe, Is.EqualTo(-1f));
    }

    [Test]
    public void AHalfPushWalksSlower()
    {
        var thumbs = new Thumbs();
        Read(thumbs, At(0, 100f, 200f, began: true));

        Assert.That(Read(thumbs, At(0, 100f, 200f + 390f * Thumbs.StickRadius / 2f)).Forward, Is.EqualTo(0.5f).Within(0.01f));
    }

    [Test]
    public void TheRightThumbTurnsByHowFarItMoved()
    {
        var thumbs = new Thumbs();
        Assert.That(Read(thumbs, At(0, 300f, 200f, began: true)).Turn, Is.Zero);

        var right = Read(thumbs, At(0, 320f, 200f));
        Assert.That(right.Turn, Is.InRange(0.1f, 0.3f));
        Assert.That(right.Tilt, Is.Zero);
        Assert.That(right.Forward, Is.Zero);
        Assert.That(Read(thumbs, At(0, 320f, 200f)).Turn, Is.Zero, "A thumb that rests does not turn");
        Assert.That(Read(thumbs, At(0, 320f, 220f)).Tilt, Is.GreaterThan(0f));
    }

    [Test]
    public void AThumbThatLiftsAndLandsWithinOneFrameStartsANewSwipe()
    {
        var thumbs = new Thumbs();
        Read(thumbs, At(0, 300f, 200f, began: true));
        Read(thumbs, At(0, 380f, 200f));

        Assert.That(Read(thumbs, At(0, 300f, 200f, began: true)).Turn, Is.Zero, "It turned back by the whole swipe");
        Assert.That(Read(thumbs, At(0, 320f, 200f)).Turn, Is.GreaterThan(0f));
    }

    [Test]
    public void BothThumbsWorkTogetherAndKeepTheirJobWhenTheyCrossTheMiddle()
    {
        var thumbs = new Thumbs();
        Read(thumbs, At(0, 150f, 200f, began: true), At(1, 230f, 200f, began: true));

        var both = Read(thumbs, At(1, 180f, 200f), At(0, 215f, 200f));

        Assert.That(both.Strafe, Is.EqualTo(1f));
        Assert.That(both.Turn, Is.LessThan(0f));
    }

    [Test]
    public void ASecondFingerOnTheRightDoesNotTakeOverTheLook()
    {
        var thumbs = new Thumbs();
        Read(thumbs, At(0, 300f, 200f, began: true));
        Read(thumbs, At(0, 300f, 200f), At(1, 360f, 100f, began: true));

        Assert.That(Read(thumbs, At(0, 300f, 200f), At(1, 380f, 100f)).Turn, Is.Zero);
        Assert.That(Read(thumbs, At(0, 320f, 200f), At(1, 380f, 100f)).Turn, Is.GreaterThan(0f));
    }

    [Test]
    public void ALiftedThumbStopsAndTheGunFiresByItself()
    {
        var thumbs = new Thumbs();
        Read(thumbs, At(0, 100f, 200f, began: true));
        Read(thumbs, At(0, 100f, 300f));

        var lifted = Read(thumbs);

        Assert.That(lifted.Forward, Is.Zero);
        Assert.That(lifted.Auto, Is.True);
        Assert.That(thumbs.Stick, Is.Null);
    }

    [Test]
    public void TheStickIsWhereTheThumbLanded()
    {
        var thumbs = new Thumbs();
        Read(thumbs, At(0, 100f, 200f, began: true));
        Read(thumbs, At(0, 120f, 230f));

        Assert.That(thumbs.Stick, Is.EqualTo((100f, 200f, 120f, 230f)));
    }
}
