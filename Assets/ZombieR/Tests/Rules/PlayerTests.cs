using System;
using System.Numerics;
using NUnit.Framework;
using ZombieR;

public class PlayerTests
{
    private const float East = (float)Math.PI / 2f;

    [Test]
    public void ThePlayerWalksWhereTheyLook()
    {
        var watch = new Watch();
        var from = watch.Night.Player.At;

        watch.Run(1f, _ => new Controls(forward: 1f));
        var north = watch.Night.Player.At - from;
        watch.Run(Watch.Tick, _ => new Controls(turn: East));
        from = watch.Night.Player.At;
        watch.Run(1f, _ => new Controls(forward: 1f));
        var east = watch.Night.Player.At - from;

        Assert.That(north.Y, Is.GreaterThan(2f));
        Assert.That(north.X, Is.EqualTo(0f).Within(0.01f));
        Assert.That(east.X, Is.GreaterThan(2f));
        Assert.That(east.Y, Is.EqualTo(0f).Within(0.01f));
    }

    [Test]
    public void ASideStepGoesToTheRightHand()
    {
        var watch = new Watch();
        var from = watch.Night.Player.At;

        watch.Run(1f, _ => new Controls(strafe: 1f));

        Assert.That(watch.Night.Player.At.X - from.X, Is.GreaterThan(2f));
    }

    [Test]
    public void WalkingAtAnAngleIsNoFasterThanWalkingStraight()
    {
        float Walked(Controls controls)
        {
            var watch = new Watch();
            var from = watch.Night.Player.At;
            return Vector2.Distance(from, watch.Run(1f, _ => controls).Night.Player.At);
        }

        Assert.That(Walked(new Controls(1f, 1f)), Is.EqualTo(Walked(new Controls(forward: 1f))).Within(0.05f));
    }

    [Test]
    public void TheFenceHoldsThePlayerIn()
    {
        var watch = new Watch();

        watch.Run(30f, _ => new Controls(forward: 1f));

        Assert.That(watch.Night.Player.At.Length(), Is.LessThan(Yard.Radius));
        Assert.That(watch.Night.Player.At.Y, Is.GreaterThan(Yard.Radius - 1.5f));
    }

    [Test]
    public void AStoneStopsThePlayerButLetsThemSlidePast()
    {
        var stone = new Stone(StoneKind.Column, new Vector2(0.2f, 0f), 1f, 3f);
        var watch = new Watch(Watch.Bare(stone));
        var closest = float.MaxValue;

        watch.Run(8f, night =>
        {
            closest = Math.Min(closest, Vector2.Distance(night.Player.At, stone.At));
            return new Controls(forward: 1f);
        });

        Assert.That(closest, Is.GreaterThan(1.2f), "The player walked into the stone");
        Assert.That(watch.Night.Player.At.Y, Is.GreaterThan(8f), "The stone caught the player");
    }

    [Test]
    public void ThePlayerCannotLookFurtherThanUpOrDown()
    {
        var watch = new Watch();

        watch.Run(1f, _ => new Controls(tilt: 1f));
        var up = watch.Night.Player.Pitch;
        watch.Run(1f, _ => new Controls(tilt: -1f));
        var down = watch.Night.Player.Pitch;

        Assert.That(up, Is.InRange(0.8f, 1.5f));
        Assert.That(down, Is.InRange(-1.5f, -0.6f));
    }
}
