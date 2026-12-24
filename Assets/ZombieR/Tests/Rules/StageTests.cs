using System;
using System.Linq;
using System.Numerics;
using Kit;
using NUnit.Framework;
using ZombieR;

/// <summary>A whole visit: the title, a night, its end, and the next night.</summary>
public class StageTests
{
    private const float Frame = 1f / 60f;

    private static Stage Open(int best = 0, bool calm = false) => new Stage(Words.En, seed: 1, best: best, calm: calm);

    private static void Run(Stage stage, float seconds, Controls controls = default)
    {
        for (var left = seconds; left > 1e-4f; left -= Frame) stage.Advance(Frame, controls, press: false);
    }

    private static Stage Playing(int best = 0, bool calm = false)
    {
        var stage = Open(best, calm);
        stage.Advance(Frame, default, press: true);
        return stage;
    }

    private static Stage Lost(int best = 0)
    {
        var stage = Playing(best);
        for (var i = 0; i < 60 * 90 && stage.Flow.Step == FlowStep.Playing; i++) stage.Advance(Frame, default, press: false);
        return stage;
    }

    [Test]
    public void BehindTheTitleACrowdStandsRoundThePlayerAndOnlyStares()
    {
        var stage = Open();
        float[] Gaps() => stage.Night.Zombies.Select(zombie => Vector2.Distance(zombie.At, stage.Night.Player.At)).ToArray();

        Assert.That(Gaps().Count(gap => gap < 7f), Is.GreaterThanOrEqualTo(5), "The first picture has no crowd");

        Run(stage, 30f);
        Assert.That(Gaps().Min(), Is.GreaterThan(3f), "One stands within reach");
        Assert.That(stage.Night.Player.Health, Is.EqualTo(4));
        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Title));
    }

    [Test]
    public void TheTitleNeverLosesSightOfTheClockInTheNorth()
    {
        var stage = Open();
        var most = 0f;
        for (var i = 0; i < 60; i++)
        {
            Run(stage, 1f);
            most = Math.Max(most, Math.Abs(stage.Night.Player.Yaw));
        }

        Assert.That(most, Is.InRange(0.1f, 0.35f));
    }

    [Test]
    public void TheTitleLooksRoundByItselfAndTakesNoControls()
    {
        var (left, steered) = (Open(), Open());
        Run(left, 2f);
        Run(steered, 2f, new Controls(forward: 1f, turn: 0.1f, fire: true));

        Assert.That(steered.Night.Player.At, Is.EqualTo(Player.Start));
        Assert.That(steered.Night.Player.Yaw, Is.EqualTo(left.Night.Player.Yaw));
        Assert.That(left.Night.Player.Yaw, Is.Not.Zero);
        Assert.That(steered.Night.Gun.Rounds, Is.EqualTo(8));
    }

    [Test]
    public void APressStartsAFreshNightAndTheClockStrikes()
    {
        var stage = Open();
        Run(stage, 10f);

        stage.Advance(Frame, default, press: true);

        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(stage.Happenings.Select(h => h.What), Does.Contain(What.HourStruck));
        Assert.That(stage.Night.Survived, Is.LessThan(0.1f));
        Assert.That(stage.Night.Player.Yaw, Is.Zero);
    }

    [Test]
    public void ThePressThatStartsANightDoesNotFire()
    {
        var held = new Controls(fire: true);
        var stage = Open();

        stage.Advance(Frame, held, press: true);
        Run(stage, 0.5f, held);
        Assert.That(stage.Night.Gun.Rounds, Is.EqualTo(8), "The night opened with a shot");

        Run(stage, Frame);
        Run(stage, Frame, held);
        Assert.That(stage.Night.Gun.Rounds, Is.EqualTo(7), "The next press did not fire");
    }

    [Test]
    public void TheEndKeepsTheLongestTimeInWholeSeconds()
    {
        var stage = Lost(best: 5);
        var survived = (int)stage.Night.Survived;

        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Lost));
        Assert.That(survived, Is.GreaterThan(5));
        Assert.That(stage.Longest, Is.EqualTo(survived));
        Assert.That(stage.IsRecord, Is.True);
    }

    [Test]
    public void AShorterNightLeavesTheRecord()
    {
        var stage = Lost(best: 500);

        Assert.That(stage.Longest, Is.EqualTo(500));
        Assert.That(stage.IsRecord, Is.False);
    }

    [Test]
    public void AfterTheEndAPressStartsAgainWithFullHealth()
    {
        var stage = Lost();
        stage.Advance(Frame, default, press: true);
        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Lost), "A finger that was still down skipped the end");

        Run(stage, 1f);
        stage.Advance(Frame, default, press: true);

        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(stage.Night.Player.Health, Is.EqualTo(4));
        Assert.That(stage.Night.Score, Is.Zero);
        Assert.That(stage.IsRecord, Is.False);
    }

    /// <summary>Plays with a gun that turns to the first zombie, until it hits.</summary>
    private static Stage JustHit(What what, bool calm)
    {
        var stage = Playing(calm: calm);
        for (var i = 0; i < 60 * 60; i++)
        {
            var first = stage.Night.Zombies.FirstOrDefault();
            var gap = first == null ? Vector2.UnitY : first.At - stage.Night.Player.At;
            stage.Advance(Frame, new Controls(turn: (float)Math.Atan2(gap.X, gap.Y) - stage.Night.Player.Yaw, auto: true), press: false);
            if (stage.Happenings.Any(h => h.What == what)) return stage;
        }
        throw new InvalidOperationException($"No {what} within a minute");
    }

    [Test]
    public void TheWorldHoldsStillForAMomentAfterAKillButThePlayerCanStillTurn()
    {
        var stage = JustHit(What.ZombieDown, calm: false);
        var (survived, yaw) = (stage.Night.Survived, stage.Night.Player.Yaw);

        stage.Advance(Frame, new Controls(turn: 0.2f), press: false);

        Assert.That(stage.Night.Survived, Is.EqualTo(survived));
        Assert.That(stage.Night.Player.Yaw - yaw, Is.EqualTo(0.2f).Within(1e-3f));
        Assert.That(stage.Shake, Is.GreaterThan(0f));
        Run(stage, 0.4f);
        Assert.That(stage.Night.Survived, Is.GreaterThan(survived));
        Assert.That(stage.Shake, Is.Zero);
    }

    [Test]
    public void ReducedMotionTakesOutTheShakeAndThePause()
    {
        var stage = JustHit(What.ZombieDown, calm: true);
        var survived = stage.Night.Survived;

        stage.Advance(Frame, default, press: false);

        Assert.That(stage.Night.Survived, Is.GreaterThan(survived));
        Assert.That(stage.Shake, Is.Zero);
    }

    [Test]
    public void ASlowFrameLosesNoTurnAndDoesNotJump()
    {
        var stage = Playing();

        stage.Advance(3f, new Controls(turn: 0.5f), press: false);

        Assert.That(stage.Night.Player.Yaw, Is.EqualTo(0.5f).Within(1e-3f));
        Assert.That(stage.Night.Survived, Is.LessThan(0.2f), "A tab that slept for three seconds should not lose them all at once");
    }

    [Test]
    public void APausedNightHoldsEverythingUntilThePlayerGoesOn()
    {
        var stage = Playing();
        Run(stage, 1f);
        stage.Halt();
        string Now() => $"{stage.Night.Survived} {stage.Night.Player.Yaw} {stage.Clock} {stage.Flow.Age} {stage.Effects.Count} {stage.Digits.Share}";
        var before = Now();

        for (var i = 0; i < 300; i++) stage.Advance(Frame, new Controls(forward: 1f, turn: 0.1f, fire: true), press: true);

        Assert.That(stage.Pause.Step, Is.EqualTo(PauseStep.Menu));
        Assert.That(Now(), Is.EqualTo(before));

        var survived = stage.Night.Survived;
        stage.Advance(Frame, default, press: false, PauseChoice.GoOn);
        Run(stage, 1f);
        Assert.That(stage.Pause.IsOn, Is.False);
        Assert.That(stage.Night.Survived, Is.EqualTo(survived + 1f).Within(0.05f));
    }

    [Test]
    public void ThePressThatGoesOnWithAPausedNightDoesNotFire()
    {
        var held = new Controls(fire: true);
        var stage = Playing();
        stage.Halt();

        stage.Advance(Frame, held, press: true, PauseChoice.GoOn);
        Run(stage, 0.5f, held);

        Assert.That(stage.Pause.IsOn, Is.False);
        Assert.That(stage.Night.Gun.Rounds, Is.EqualTo(8));
    }

    [Test]
    public void OnlyANightInPlayCanPause()
    {
        foreach (var stage in new[] { Open(), Lost() })
        {
            stage.Halt();

            Assert.That(stage.CanPause, Is.False);
            Assert.That(stage.Pause.IsOn, Is.False);
        }
    }

    [Test]
    public void APauseDoesNotRepeatTheSoundsOfTheFrameBefore()
    {
        var stage = Playing();
        Assert.That(stage.Happenings, Is.Not.Empty);

        stage.Halt();
        Run(stage, Frame);

        Assert.That(stage.Happenings, Is.Empty);
    }

    [Test]
    public void ThePauseCanStartAFreshNight()
    {
        var held = new Controls(fire: true);
        var stage = JustHit(What.ZombieDown, calm: false);
        stage.Halt();

        stage.Advance(Frame, held, press: true, PauseChoice.StartAgain);

        Assert.That(stage.Pause.IsOn, Is.False);
        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(stage.Night.Score, Is.Zero);
        Assert.That(stage.Night.Survived, Is.Zero);
        Assert.That(stage.Night.Player.Yaw, Is.Zero);
        Assert.That(stage.Happenings.Select(h => h.What), Is.EqualTo(new[] { What.HourStruck }));
        Assert.That(stage.Effects.Select(effect => effect.What.What), Is.EqualTo(new[] { What.HourStruck }), "Something of the last night still shows");
        Assert.That(stage.Shake, Is.Zero);
        Run(stage, 0.5f, held);
        Assert.That(stage.Night.Gun.Rounds, Is.EqualTo(8), "The night opened with a shot");
    }

    [Test]
    public void ThePauseCanLeaveForTheTitleAndItsCrowd()
    {
        var stage = Playing(best: 5);
        Run(stage, 7f);
        stage.Halt();

        stage.Advance(Frame, default, press: false, PauseChoice.Title);

        Assert.That(stage.Pause.IsOn, Is.False);
        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Title));
        Assert.That(stage.Happenings, Is.Empty);
        Assert.That(stage.Longest, Is.EqualTo(5), "Only a night that was played to its end counts");
        Assert.That(stage.Night.Zombies.Count(zombie => Vector2.Distance(zombie.At, stage.Night.Player.At) < 7f), Is.GreaterThanOrEqualTo(5));
        for (var i = 0; i < 60; i++)
        {
            Run(stage, 1f);
            Assert.That(Math.Abs(stage.Night.Player.Yaw), Is.LessThan(0.35f), "The title turned away from the clock");
        }

        stage.Advance(Frame, default, press: true);
        Assert.That(stage.Flow.Step, Is.EqualTo(FlowStep.Playing));
        Assert.That(stage.Night.Survived, Is.LessThan(0.1f));
    }

    [Test]
    public void ThePlayerSeesTheControlsTheyHave()
    {
        var stage = Open();
        stage.Touch = true;
        var touch = stage.HowTo;
        stage.Touch = false;

        Assert.That(touch, Is.Not.EqualTo(stage.HowTo));
    }

    [Test]
    public void ASoundIsQuieterFromFurtherAway()
    {
        var stage = Playing();
        var near = stage.LoudnessOf(new Happening(What.Rose, new Vector2(0f, 1f)));
        var far = stage.LoudnessOf(new Happening(What.Rose, new Vector2(0f, 17f)));

        Assert.That(near, Is.GreaterThan(far * 1.5f));
        Assert.That(far, Is.GreaterThan(0.1f));
        Assert.That(stage.LoudnessOf(new Happening(What.Shot, new Vector2(0f, 40f))), Is.EqualTo(1f), "The gun is in the player's hand");
    }
}
