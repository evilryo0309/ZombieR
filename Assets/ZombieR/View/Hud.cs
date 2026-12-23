using System;
using Kit;
using UnityEngine;

namespace ZombieR
{
    /// <summary>
    /// What lies over the yard, in the dial look: the round score dial, the ring of rounds, and the words. Amber is the
    /// player and what the player did. Bright purple is the enemy.
    /// </summary>
    [Serializable]
    public sealed class Hud
    {
        private const float Turn = Dial.Turn, Up = Dial.Up;
        private const float DialRadius = 168f, DialShows = 86f;
        /// <summary>The size of the ring round the sight, and of the pause words.</summary>
        public const float Sight = 25f, PausedSize = 27f;

        [Tooltip("Anybody, 118% wide: the score and English titles.")]
        [SerializeField] private Font wide;
        [Tooltip("Anybody, 100% wide: the points at a hit.")]
        [SerializeField] private Font narrow;
        [SerializeField] private Font serif;
        [SerializeField] private Font sans;

        /// <summary>The part of the drawing that every screen shows, whatever its shape.</summary>
        public static View Fit(float pixelWidth, float pixelHeight) =>
            pixelWidth < pixelHeight ? View.Fit(pixelWidth, pixelHeight, 390f, 660f) : View.Fit(pixelWidth, pixelHeight, 900f, 540f);

        /// <summary>The line the pause words stand on, under the clock tower and over the sight.</summary>
        public static float PausedY(View view) => (view.Top + view.Bottom) / 2f - Sight - 13f;

        /// <param name="stick">Where the left thumb landed and where it is, in pixels, or null.</param>
        public void Draw(Painter painter, Stage stage, Camera camera, (float X, float Y, float ThumbX, float ThumbY)? stick)
        {
            var frame = new Frame(painter, stage, camera);
            if (stage.Flow.Step == FlowStep.Title) DrawTitle(frame);
            else
            {
                foreach (var effect in stage.Effects) DrawEffect(frame, effect);
                DrawPain(frame);
                DrawDial(frame);
                DrawStatus(frame);
                if (stage.Flow.Step == FlowStep.Playing) DrawPlay(frame, stick);
                else DrawEnd(frame);
            }
            DrawIris(frame);
            // Over the iris, which stands still with the night.
            if (stage.Paused) Headline(frame, stage.Words.Paused, frame.MiddleX, PausedY(frame.View), PausedSize, DialInk.Now);
            DrawMuteButton(frame);
        }

        /// <summary>What every part of one frame needs.</summary>
        private readonly struct Frame
        {
            public readonly Painter Painter;
            public readonly Stage Stage;
            private readonly Camera camera;

            public Frame(Painter painter, Stage stage, Camera camera)
            {
                Painter = painter;
                Stage = stage;
                this.camera = camera;
            }

            public Shapes Shapes => Painter.Shapes;
            public View View => Painter.View;
            public Night Night => Stage.Night;
            public Words Words => Stage.Words;
            public float MiddleX => (View.Left + View.Right) / 2f;
            public float MiddleY => (View.Top + View.Bottom) / 2f;
            public float HeadlineY => View.Top + (View.Bottom - View.Top) * 0.27f;
            public bool Tall => View.Bottom - View.Top > View.Right - View.Left;

            /// <summary>Where a place in the yard is on the screen. False when it is behind the player.</summary>
            public bool Find(System.Numerics.Vector2 at, float height, out float x, out float y, out float far)
            {
                var point = camera.WorldToScreenPoint(new Vector3(at.X, height, at.Y));
                far = point.z;
                View.ToField(point.x, point.y, out x, out y);
                return far > 0.3f;
            }

            /// <summary>Which way something is from the player: 0 is ahead, and right is positive.</summary>
            public float Bearing(System.Numerics.Vector2 at)
            {
                var gap = at - Night.Player.At;
                return Mathf.DeltaAngle(Night.Player.Yaw * Mathf.Rad2Deg, Mathf.Atan2(gap.X, gap.Y) * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            }
        }

        private void DrawEffect(in Frame frame, in Moment<Happening> effect)
        {
            var what = effect.What;
            var age = effect.Age;
            switch (what.What)
            {
                case What.ZombieHit:
                    if (age < 0.35f && frame.Find(what.At, what.Height, out var hitX, out var hitY, out _)) Dial.Hit(frame.Shapes, hitX, hitY, age);
                    return;
                case What.ZombieDown:
                    if (age > 0.9f || !frame.Find(what.At, what.Height, out var x, out var y, out var far)) return;
                    var scale = Mathf.Clamp(5f / far, 0.3f, 1.1f) * (what.Zombie.Breed == Breed.Brute ? 1.6f : 1f);
                    Dial.Burst(frame.Shapes, x, y, age, scale, DialInk.Now);
                    if (!frame.Stage.Calm) Dial.Shards(frame.Shapes, x, y, age, effect.Number, 30f, scale, DialInk.Then);
                    DrawPoints(frame, what, age, x, y);
                    return;
                case What.LampTaken:
                    if (age > 1.4f) return;
                    var text = what.Points > 0 ? "+" + what.Points : frame.Words.Healed;
                    var font = what.Points > 0 ? narrow : sans;
                    frame.Painter.Text(font, text, frame.MiddleX, frame.MiddleY + 78f - 12f * Curve.Out(age / 0.8f), what.Points > 0 ? 28f : 19f, DialInk.Now.Fade(1f - Curve.Seg(age, 1f, 1.4f)));
                    return;
            }
        }

        private void DrawPoints(in Frame frame, in Happening down, float age, float x, float y)
        {
            if (age < 0.06f) return;
            var ink = DialInk.Light.Fade(1f - Curve.Seg(age, 0.65f, 0.9f));
            var rise = 34f + 16f * Curve.Out(age / 0.8f);
            frame.Painter.Text(narrow, "+" + down.Points, x, y - rise, 24f, ink);
            if (down.Head) Headline(frame, frame.Words.Head, x, y - rise - 24f, 17f, DialInk.Now.Fade(ink.A / 255f));
        }

        // A hit closes in from the side it came from.
        private static void DrawPain(in Frame frame)
        {
            foreach (var effect in frame.Stage.Effects)
            {
                if (effect.What.What != What.PlayerHit && effect.What.What != What.PlayerDown || effect.Age > 1f) continue;
                var ink = DialInk.Then.Fade(0.9f * (1f - Curve.Smooth(effect.Age)));
                var middle = Up + frame.Bearing(effect.What.At);
                var reach = Mathf.Min(frame.View.Right - frame.View.Left, frame.View.Bottom - frame.View.Top) / 2f - 22f;
                frame.Shapes.Arc(frame.MiddleX, frame.MiddleY, reach + 14f * Curve.Out(effect.Age), middle - 0.5f, middle + 0.5f, 15f * (1f - effect.Age * 0.6f), ink);
            }
        }

        /// <summary>The score on its dial. Amber turns through the hour, and purple marks on the rim say where they are.</summary>
        private void DrawDial(in Frame frame)
        {
            var (shapes, night, x) = (frame.Shapes, frame.Night, frame.MiddleX);
            var y = frame.View.Bottom - DialShows + DialRadius;
            // The part of the rim that is on the screen.
            var half = Mathf.Acos(1f - DialShows / DialRadius);

            shapes.Disc(x, y, DialRadius, DialInk.Disc);
            var edge = Up - half + night.HourShare * half * 2f;
            shapes.Pie(x, y, DialRadius, Up - half - 0.6f, edge, DialInk.Now);
            float normalX = Mathf.Sin(edge), normalY = -Mathf.Cos(edge), offset = -(normalX * x + normalY * y);
            shapes.Clip(-normalX, -normalY, -offset);
            DrawScore(frame, DialInk.Light);
            shapes.Unclip();
            shapes.Clip(normalX, normalY, offset);
            DrawScore(frame, DialInk.OnNow);
            shapes.Unclip();
            Dial.TickMark(shapes, x, y, edge, DialRadius - 90f, DialRadius + 5f, 2.5f, DialInk.Light);

            shapes.Ring(x, y, DialRadius + 7f, 1.5f, DialInk.Tick);
            for (var i = -12; i <= 12; i++) Dial.TickMark(shapes, x, y, Up + i * half / 12f, DialRadius + 7f, DialRadius + (i % 6 == 0 ? 17f : 12f), 1.5f, DialInk.Tick);
            foreach (var zombie in night.Zombies) DrawMark(frame, y, half, zombie.At, zombie.Breed == Breed.Brute ? 1.5f : 1f, DialInk.Then);
            if (night.Lamp is { } lamp) DrawMark(frame, y, half, lamp, 1.3f, DialInk.Now);
        }

        private void DrawScore(in Frame frame, Ink ink) =>
            Dial.Digits(frame.Painter, wide, frame.Stage.Digits, frame.MiddleX, frame.View.Bottom - DialShows * 0.45f, 34f, 190f, ink);

        /// <summary>The top of the rim is straight ahead, and both ends of it are behind the player.</summary>
        private static void DrawMark(in Frame frame, float y, float half, System.Numerics.Vector2 at, float size, Ink ink)
        {
            var angle = Up + frame.Bearing(at) / Mathf.PI * half;
            var near = 1f - Curve.Clamp01(System.Numerics.Vector2.Distance(at, frame.Night.Player.At) / 20f);
            var far = DialRadius + 22f;
            frame.Shapes.Disc(frame.MiddleX + Mathf.Cos(angle) * far, y + Mathf.Sin(angle) * far, (2.2f + 5f * near) * size, ink.Fade(0.45f + 0.55f * near));
        }

        private void DrawStatus(in Frame frame)
        {
            var (view, night) = (frame.View, frame.Night);
            // The moon can pass behind the time.
            Band(frame, view.Top - 9f, view.Top + 40f, 0.75f);
            Slope(frame, view.Top + 40f, view.Top + 90f, 0.75f, 0f);
            for (var i = 0; i < Player.MostHealth; i++)
            {
                var left = i < night.Player.Health;
                float x = view.Left + 27f + i * 23f, y = view.Top + 30f;
                frame.Shapes.Disc(x, y, 7.5f, left ? DialInk.Now : DialInk.ThenDark);
                if (left) frame.Shapes.Disc(x, y, 3f, DialInk.Light);
            }
            var now = frame.Words.HourName(night.Hour) + "  " + Words.Time(night.Survived);
            Body(frame, now, frame.MiddleX + (frame.Tall ? 14f : 0f), view.Top + 36f, 17f, DialInk.Light);
        }

        private void DrawPlay(in Frame frame, (float X, float Y, float ThumbX, float ThumbY)? stick)
        {
            DrawSight(frame);
            if (frame.Stage.Paused) return;
            if (stick is { } thumb) DrawStick(frame, thumb);
            var y = frame.HeadlineY;
            foreach (var effect in frame.Stage.Effects)
            {
                if (effect.What.What == What.HourStruck && effect.Age < 2.2f)
                    Title(frame, frame.Words.HourName(frame.Night.Hour), y, 54f, effect.Age, DialInk.Light.Fade(1f - Curve.Seg(effect.Age, 1.7f, 2.2f)));
                if (effect.What.What == What.LampLit && frame.Night.Lamp != null)
                    Body(frame, frame.Words.LampLit, frame.MiddleX, y + 34f, 17f, DialInk.Now.Fade(1f - Curve.Seg(effect.Age, 2.5f, 3f)));
            }
        }

        /// <summary>The sight wears the magazine as a ring, and a reload turns through it like a hand.</summary>
        private void DrawSight(in Frame frame)
        {
            var (shapes, gun, x, y) = (frame.Shapes, frame.Night.Gun, frame.MiddleX, frame.MiddleY);
            var on = frame.Night.InSights != null;
            shapes.Disc(x, y, on ? 3.4f : 2f, on ? DialInk.Now : DialInk.Light);
            for (var i = 0; i < 4; i++) Dial.TickMark(shapes, x, y, i * Turn / 4f, on ? 7f : 10f, on ? 15f : 17f, 2f, DialInk.Light.Fade(on ? 1f : 0.7f));
            const float part = Turn / Gun.Magazine, gap = 0.1f;
            for (var i = 0; i < Gun.Magazine; i++)
            {
                var from = Up + i * part;
                shapes.Arc(x, y, Sight, from + gap, from + part - gap, 3.5f, i < gun.Rounds ? DialInk.Light.Fade(0.85f) : DialInk.ThenDark.Fade(0.8f));
            }
            if (!gun.Reloading) return;
            shapes.Arc(x, y, Sight, Up, Up + Turn * gun.ReloadShare, 3.5f, DialInk.Now);
            Body(frame, frame.Words.Reload, x, y + Sight + 22f, 14f, DialInk.Now);
        }

        private static void DrawStick(in Frame frame, (float X, float Y, float ThumbX, float ThumbY) thumb)
        {
            frame.View.ToField(thumb.X, thumb.Y, out var x, out var y);
            frame.View.ToField(thumb.ThumbX, thumb.ThumbY, out var toX, out var toY);
            var reach = Thumbs.StickRadius * Mathf.Min(frame.View.Right - frame.View.Left, frame.View.Bottom - frame.View.Top);
            var way = Vector2.ClampMagnitude(new Vector2(toX - x, toY - y), reach);
            frame.Shapes.Ring(x, y, reach, 2f, DialInk.Tick);
            frame.Shapes.Disc(x + way.x, y + way.y, 20f, DialInk.Now.Fade(0.85f));
        }

        private void DrawTitle(in Frame frame)
        {
            var (words, view, x) = (frame.Words, frame.View, frame.MiddleX);
            var y = view.Bottom - (frame.Tall ? 286f : 220f);
            Shade(frame, y - (frame.Tall ? 74f : 58f), 0.88f);
            var size = frame.Tall ? 62f : 92f;
            float whole = frame.Painter.Measure(wide, Words.Name, size), name = whole - frame.Painter.Measure(wide, "R", size), left = x - whole / 2f;
            frame.Painter.Text(wide, Words.Name.Substring(0, Words.Name.Length - 1), left, y, size, DialInk.Light, 0f);
            frame.Painter.Text(wide, "R", left + name, y, size, DialInk.Now, 0f);
            Lines(frame, words.Subtitle, y + 34f, 16f, DialInk.Then);
            Headline(frame, words.Start, x, y + (frame.Tall ? 122f : 112f), 29f, DialInk.Now);
            Lines(frame, frame.Stage.HowTo, y + (frame.Tall ? 158f : 144f), 15.5f, DialInk.Light.Fade(0.85f));
            if (frame.Stage.Longest > 0) Body(frame, string.Format(words.Longest, Words.Time(frame.Stage.Longest)), x, y + (frame.Tall ? 224f : 198f), 15.5f, DialInk.Now);
        }

        private void DrawEnd(in Frame frame)
        {
            var (words, stage, x) = (frame.Words, frame.Stage, frame.MiddleX);
            var age = stage.Flow.Age;
            var y = frame.MiddleY - (frame.Tall ? 70f : 66f);
            Shade(frame, frame.View.Top, 0.62f * Curve.Smooth(Curve.Seg(age, 0.4f, 1.2f)));
            Title(frame, words.Survived, y - 58f, 30f, age - 0.5f, DialInk.Light);
            if (age < LevelFlow.EndRest) return;
            var share = stage.Calm ? 1f : Curve.Out((age - LevelFlow.EndRest) / 0.7f);
            frame.Painter.Text(wide, Words.Time(stage.Night.Survived * share), x, y + 28f, 92f, DialInk.Now);
            Body(frame, stage.IsRecord ? words.Record : string.Format(words.Longest, Words.Time(stage.Longest)), x, y + 62f, 18f, stage.IsRecord ? DialInk.Now : DialInk.Light.Fade(0.85f));
            Body(frame, string.Format(words.Kills, stage.Night.Kills) + "    " + string.Format(words.Score, stage.Night.Score), x, y + 90f, 18f, DialInk.Light.Fade(0.85f));
            Headline(frame, words.Again, x, y + 146f, 29f, DialInk.Now);
        }

        /// <summary>Darkens the view below <paramref name="top"/>, so words over it stay readable.</summary>
        private static void Shade(in Frame frame, float top, float strength)
        {
            var view = frame.View;
            Slope(frame, top - 110f, top, 0f, strength);
            Band(frame, top, view.Bottom + 9f, strength);
        }

        private static void Slope(in Frame frame, float top, float bottom, float from, float to)
        {
            const int steps = 12;
            var high = (bottom - top) / steps;
            for (var i = 0; i < steps; i++) Band(frame, top + i * high, top + (i + 1) * high, Mathf.Lerp(from, to, Curve.Smooth((i + 0.5f) / steps)));
        }

        private static void Band(in Frame frame, float top, float bottom, float strength)
        {
            float left = frame.View.Left - 9f, right = frame.View.Right + 9f;
            // A smooth edge would show as a line between two bands.
            var ink = DialInk.Night.Fade(strength);
            frame.Shapes.Quad(new Vertex(left, top, 0f, 0f), new Vertex(right, top, 0f, 0f), new Vertex(right, bottom, 0f, 0f), new Vertex(left, bottom, 0f, 0f), ink);
        }

        /// <summary>A headline that rises into place.</summary>
        private void Title(in Frame frame, string text, float baseline, float size, float age, Ink ink)
        {
            if (age <= 0f) return;
            var share = frame.Stage.Calm ? 1f : Curve.Out(age / 0.6f);
            Headline(frame, text, frame.MiddleX, baseline + (1f - share) * 26f, size, ink.Fade(share * ink.A / 255f));
        }

        private void Headline(in Frame frame, string text, float x, float baseline, float size, Ink ink) =>
            frame.Painter.Text(frame.Words.Chinese ? serif : wide, text, x, baseline, frame.Words.Chinese ? size : size * 0.7f, ink);

        private void Lines(in Frame frame, string text, float baseline, float size, Ink ink)
        {
            foreach (var line in text.Split('\n'))
            {
                Body(frame, line, frame.MiddleX, baseline, size, ink);
                baseline += size * 1.55f;
            }
        }

        private void Body(in Frame frame, string text, float x, float baseline, float size, Ink ink) =>
            frame.Painter.Text(sans, text, x, baseline, size, ink);

        private static void DrawIris(in Frame frame)
        {
            var flow = frame.Stage.Flow;
            if (!frame.Stage.Calm && flow.Step != FlowStep.Lost) Dial.Iris(frame.Painter, frame.MiddleX, frame.MiddleY, flow.Age / Dial.IrisFor);
        }

        private static void DrawMuteButton(in Frame frame)
        {
            var (shapes, view, ink) = (frame.Shapes, frame.View, DialInk.Light.Fade(0.75f));
            shapes.Push(MuteButton.X(view), MuteButton.Y(view));
            shapes.Poly(ink, -10f, -4f, -5f, -4f, 1f, -9f, 1f, 9f, -5f, 4f, -10f, 4f);
            if (frame.Stage.Muted) shapes.Line(-11f, 11f, 11f, -11f, 2f, ink);
            else
            {
                shapes.Arc(1f, 0f, 6f, -0.8f, 0.8f, 2f, ink);
                shapes.Arc(1f, 0f, 11f, -0.8f, 0.8f, 2f, ink);
            }
            shapes.Pop();
        }
    }
}
