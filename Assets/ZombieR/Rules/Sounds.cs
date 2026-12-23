using System.Collections.Generic;
using Kit;

namespace ZombieR
{
    /// <summary>All sound in the game, written as notes. No sound file is needed.</summary>
    public static class Sounds
    {
        private static readonly IReadOnlyDictionary<What, Sound> All = new Dictionary<What, Sound>
        {
            // A bell: one low tone and the uneven overtones that make it metal.
            [What.HourStruck] = new Sound(3.4f,
                new Note(Timbre.Sine, 0f, 3.4f, 110f, volume: 0.4f),
                new Note(Timbre.Sine, 0f, 2.6f, 220.8f, volume: 0.22f),
                new Note(Timbre.Sine, 0f, 1.9f, 303f, volume: 0.14f),
                new Note(Timbre.Sine, 0f, 1.3f, 598f, volume: 0.09f),
                new Note(Timbre.Noise, 0f, 0.05f, 2400f, 600f, 0.2f)),
            [What.Rose] = new Sound(1.4f,
                new Note(Timbre.Noise, 0f, 0.9f, 420f, 160f, 0.35f),
                new Note(Timbre.Square, 0.35f, 1f, 74f, 58f, 0.16f),
                new Note(Timbre.Triangle, 0.35f, 1f, 111f, 82f, 0.22f)),
            [What.Swing] = new Sound(0.5f,
                new Note(Timbre.Square, 0f, 0.45f, 128f, 176f, 0.16f),
                new Note(Timbre.Noise, 0.1f, 0.35f, 700f, 1800f, 0.2f)),
            [What.PlayerHit] = new Sound(0.5f,
                new Note(Timbre.Noise, 0f, 0.2f, 1300f, 240f, 0.4f),
                new Note(Timbre.Sine, 0f, 0.45f, 150f, 42f, 0.5f)),
            [What.PlayerDown] = new Sound(2.2f,
                new Note(Timbre.Noise, 0f, 0.7f, 900f, 90f, 0.35f),
                new Note(Timbre.Sine, 0f, 1f, 190f, 34f, 0.5f),
                new Note(Timbre.Sine, 0.6f, 1.6f, 110f, volume: 0.24f),
                new Note(Timbre.Sine, 0.6f, 1.4f, 116.5f, volume: 0.16f)),
            [What.Shot] = new Sound(0.4f,
                new Note(Timbre.Noise, 0f, 0.05f, 9000f, 3000f, 0.4f),
                new Note(Timbre.Noise, 0f, 0.36f, 1900f, 200f, 0.3f),
                new Note(Timbre.Sine, 0f, 0.16f, 190f, 46f, 0.5f)),
            [What.StoneHit] = new Sound(0.2f,
                new Note(Timbre.Noise, 0f, 0.06f, 5200f, volume: 0.24f),
                new Note(Timbre.Triangle, 0f, 0.18f, 1900f, 900f, 0.14f)),
            [What.ZombieHit] = new Sound(0.22f,
                new Note(Timbre.Noise, 0f, 0.12f, 1500f, 400f, 0.36f),
                new Note(Timbre.Triangle, 0f, 0.2f, 240f, 120f, 0.3f)),
            [What.ZombieDown] = new Sound(0.8f,
                new Note(Timbre.Noise, 0f, 0.16f, 1200f, 300f, 0.36f),
                new Note(Timbre.Square, 0f, 0.7f, 120f, 44f, 0.16f),
                new Note(Timbre.Triangle, 0.02f, 0.4f, 440f, volume: 0.13f),
                new Note(Timbre.Triangle, 0.1f, 0.4f, 659.3f, volume: 0.13f)),
            [What.ReloadStarted] = new Sound(0.2f,
                new Note(Timbre.Noise, 0f, 0.04f, 3400f, volume: 0.26f),
                new Note(Timbre.Triangle, 0f, 0.1f, 520f, 300f, 0.2f)),
            [What.Reloaded] = new Sound(0.22f,
                new Note(Timbre.Noise, 0f, 0.03f, 4200f, volume: 0.24f),
                new Note(Timbre.Noise, 0.09f, 0.05f, 5600f, volume: 0.3f),
                new Note(Timbre.Triangle, 0.09f, 0.1f, 700f, volume: 0.18f)),
            [What.LampLit] = new Sound(1.2f,
                new Note(Timbre.Sine, 0f, 0.5f, 523.3f, volume: 0.24f),
                new Note(Timbre.Sine, 0.18f, 0.5f, 659.3f, volume: 0.24f),
                new Note(Timbre.Sine, 0.36f, 0.8f, 784f, volume: 0.26f)),
            [What.LampTaken] = new Sound(1f,
                new Note(Timbre.Triangle, 0f, 0.3f, 523.3f, volume: 0.22f),
                new Note(Timbre.Triangle, 0.1f, 0.3f, 784f, volume: 0.22f),
                new Note(Timbre.Triangle, 0.2f, 0.75f, 1046.5f, volume: 0.24f)),
        };

        /// <summary>The sound under the whole night: a slow clock over two low tones that never quite agree.</summary>
        public static readonly Sound Night = Compose();

        public static Sound For(What what) => All[what];

        private static Sound Compose()
        {
            const float bar = 4f;
            var low = new[] { 55f, 55f, 51.9f, 49f, 55f, 46.2f };
            // One or two high notes a bar, far apart, each a little sour against the low one.
            var high = new[] { (1.5f, 415.3f), (6.5f, 329.6f), (9f, 440f), (11.5f, 392f), (14f, 370f), (17.5f, 415.3f), (20f, 311.1f), (22f, 293.7f) };
            var notes = new List<Note>();
            for (var i = 0; i < low.Length; i++)
            {
                notes.Add(new Note(Timbre.Triangle, i * bar, bar, low[i], volume: 0.3f));
                notes.Add(new Note(Timbre.Sine, i * bar, bar, low[i] * 2f + 0.7f, volume: 0.16f));
                notes.Add(new Note(Timbre.Sine, i * bar, bar, low[i] * 3f - 0.9f, volume: 0.07f));
                for (var second = 0; second < 4; second++)
                {
                    var tock = second % 2 == 1;
                    notes.Add(new Note(Timbre.Noise, i * bar + second, 0.03f, tock ? 2600f : 4200f, volume: 0.16f));
                    notes.Add(new Note(Timbre.Triangle, i * bar + second, 0.05f, tock ? 880f : 1174.7f, volume: 0.07f));
                }
            }
            foreach (var (at, tone) in high) notes.Add(new Note(Timbre.Sine, at, 2f, tone, volume: 0.06f));
            return new Sound(low.Length * bar, notes.ToArray());
        }
    }
}
