using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Kit;
using ZombieR;

/// <summary>Runs a night the way the game does and keeps everything that happened.</summary>
public sealed class Watch
{
    public const float Tick = 1f / 60f;

    /// <summary>A yard with a fence, one grave to the north, and nothing to hide behind.</summary>
    public static Yard Bare(params Stone[] stones) => new Yard(stones, new[] { new Vector2(0f, 14f) });

    public readonly Night Night;
    public readonly List<Happening> Log = new List<Happening>();

    public Watch(Yard yard = null, Func<int, Wave> waves = null, uint seed = 1) =>
        Night = new Night(yard ?? Bare(), new Dice(seed), waves ?? (_ => Quiet));

    public static readonly Wave Quiet = new Wave();

    public static Wave Of(int walkers = 0, int runners = 0, int brutes = 0, float gap = 0.1f, float lasts = 1000f) =>
        new Wave { Walkers = walkers, Runners = runners, Brutes = brutes, Gap = gap, Lasts = lasts, Pace = 1f };

    public Watch Run(float seconds, Func<Night, Controls> pilot)
    {
        for (var left = seconds; left > 1e-4f && !Night.Over; left -= Tick)
        {
            var controls = pilot(Night);
            Night.Step(Tick, controls, Log);
        }
        return this;
    }

    public Watch Wait(float seconds) => Run(seconds, _ => default);

    public Watch Until(Func<Night, bool> done, Func<Night, Controls> pilot, float atMost = 60f)
    {
        for (var left = atMost; left > 0f; left -= Tick)
        {
            if (done(Night)) return this;
            Run(Tick, pilot);
        }
        throw new InvalidOperationException($"It did not happen within {atMost} seconds");
    }

    public int Count(What what) => Log.Count(h => h.What == what);
}
