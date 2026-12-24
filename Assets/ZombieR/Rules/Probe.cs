using System;
using System.Globalization;
using System.Linq;
using Kit;

namespace ZombieR
{
    /// <summary>Writes the game as JSON, so tools/play.mjs can play it in a real browser.</summary>
    public static class Probe
    {
        public static string Describe(Stage stage, in View view)
        {
            var night = stage.Night;
            var player = night.Player;
            var howTo = stage.HowTo.Replace("\n", "\\n");
            var lamp = night.Lamp is { } at ? Numbers(at.X, at.Y) : "null";
            var zombies = night.Zombies.Select(z => Numbers(z.At.X, z.At.Y, z.Risen, z.Breed.Speed, z.Breed.HeadHeight));
            return FormattableString.Invariant($"{{\"step\":\"{stage.Flow.Step}\",\"howTo\":\"{howTo}\",\"hour\":{night.Hour},\"survived\":{night.Survived:0.0},") +
                   $"\"score\":{night.Score},\"kills\":{night.Kills},\"health\":{player.Health},\"rounds\":{night.Gun.Rounds}," +
                   FormattableString.Invariant($"\"x\":{player.At.X:0.00},\"y\":{player.At.Y:0.00},\"yaw\":{player.Yaw:0.00},\"pitch\":{player.Pitch:0.00},") +
                   FormattableString.Invariant($"\"width\":{view.Right - view.Left:0},\"height\":{view.Bottom - view.Top:0},") +
                   PauseProbe.Describe(stage.Pause, stage.Words.Pause, view, stage.CanPause) +
                   $",\"lamp\":{lamp},\"zombies\":[{string.Join(",", zombies)}]}}";
        }

        private static string Numbers(params float[] values) =>
            "[" + string.Join(",", values.Select(value => value.ToString("0.00", CultureInfo.InvariantCulture))) + "]";
    }
}
