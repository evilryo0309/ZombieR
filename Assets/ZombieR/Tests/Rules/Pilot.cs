using System;
using System.Linq;
using System.Numerics;
using Kit;
using ZombieR;

/// <summary>Plays a night the way a person would: it turns at a limited speed, aims a little off, and backs away.</summary>
public sealed class Pilot
{
    private readonly float turnSpeed, slip, notice;
    private readonly bool shoots, aimsHigh;
    private readonly Dice dice;
    private float untilSlip, slipTurn, slipTilt, untilNotice;
    private Zombie threat;

    /// <param name="turnSpeed">The fastest it can look round, in radians a second.</param>
    /// <param name="aimsHigh">True to aim at the head and not at the body.</param>
    /// <param name="slip">How far its aim is off, in radians.</param>
    /// <param name="notice">How long it stays with one zombie before it looks for a more dangerous one, in seconds.</param>
    private Pilot(float turnSpeed, float slip, float notice, bool shoots, uint seed, bool aimsHigh = false)
    {
        this.aimsHigh = aimsHigh;
        this.notice = notice;
        this.turnSpeed = turnSpeed;
        this.slip = slip;
        this.shoots = shoots;
        dice = new Dice(seed);
    }

    public static Pilot Careful(uint seed) => new Pilot(5f, 0.02f, 0.15f, true, seed, aimsHigh: true);
    public static Pilot Beginner(uint seed) => new Pilot(2f, 0.09f, 0.7f, true, seed);
    public static Pilot OnlyRuns(uint seed) => new Pilot(3f, 0f, 0.3f, false, seed);

    /// <summary>Plays one whole night and returns it.</summary>
    public static Night Play(Func<uint, Pilot> pilot, uint seed, float atMost = 1800f)
    {
        var watch = new Watch(Yard.Clock, Hours.Wave, seed);
        return watch.Run(atMost, pilot(seed).Fly).Night;
    }

    /// <summary>How long the middle one of five nights lasts, in seconds.</summary>
    public static float Typical(Func<uint, Pilot> pilot) =>
        Enumerable.Range(1, 5).Select(seed => Play(pilot, (uint)seed).Survived).OrderBy(seconds => seconds).ElementAt(2);

    public Controls Fly(Night night)
    {
        Slip();
        var player = night.Player;
        untilNotice -= Watch.Tick;
        if (untilNotice <= 0f || threat == null || threat.Health <= 0)
        {
            untilNotice = notice;
            threat = night.Zombies.Where(zombie => zombie.Risen > 0.6f)
                .OrderBy(zombie => Vector2.Distance(zombie.At, player.At) / zombie.Breed.Speed)
                .FirstOrDefault();
        }
        var step = Step(night);
        float turn = 0f, tilt = -player.Pitch * 0.1f;
        if (threat != null)
        {
            var gap = threat.At - player.At;
            var most = turnSpeed * Watch.Tick;
            turn = Math.Clamp((float)Math.IEEERemainder(Math.Atan2(gap.X, gap.Y) + slipTurn - player.Yaw, Math.PI * 2.0), -most, most);
            tilt = Math.Clamp((float)Math.Atan2((aimsHigh ? threat.Breed.HeadHeight : threat.Breed.Height * 0.7f) - Player.EyeHeight, gap.Length()) + slipTilt - player.Pitch, -most, most);
        }
        var right = new Vector2(player.Ahead.Y, -player.Ahead.X);
        return new Controls(Vector2.Dot(step, player.Ahead), Vector2.Dot(step, right), turn, tilt, shoots && night.InSights != null);
    }

    private void Slip()
    {
        untilSlip -= Watch.Tick;
        if (untilSlip > 0f) return;
        untilSlip = 0.25f;
        slipTurn = (dice.Next() - 0.5f) * 2f * slip;
        slipTilt = (dice.Next() - 0.5f) * 2f * slip;
    }

    /// <summary>Away from everything that is close, towards the middle, and to the lamp when the way is clear.</summary>
    private static Vector2 Step(Night night)
    {
        var at = night.Player.At;
        var step = -at * 0.04f;
        foreach (var zombie in night.Zombies.Where(zombie => zombie.Risen == 1f))
        {
            var away = at - zombie.At;
            var far = Math.Max(0.5f, away.Length() - 1f);
            if (far < 9f) step += Vector2.Normalize(away) * (4f / (far * far));
        }
        if (night.Lamp is Vector2 lamp) step += Vector2.Normalize(lamp - at) * 0.7f;
        return step.Length() > 1f ? Vector2.Normalize(step) : step;
    }
}
