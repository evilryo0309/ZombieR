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
        private const float Sight = HudLayout.Sight;

        [Tooltip("Anybody, 118% wide: the score and English titles.")]
        [SerializeField] private Font wide;
        [Tooltip("Anybody, 100% wide: the points at a hit.")]
        [SerializeField] private Font narrow;
        [SerializeField] private Font serif;
        [SerializeField] private Font sans;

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
            DrawPanel(frame);
        }

        /// <summary>What every part of one frame needs.</summary>
        private readonly struct Frame
        {
            public readonly Painter Painter;
            public readonly Stage Stage;
            public readonly HudLayout At;
            private readonly Camera camera;

            public Frame(Painter painter, Stage stage, Camera camera)
            {
                Painter = painter;
                Stage = stage;
                this.camera = camera;
                At = new HudLayout(painter.View);
            }

            public Shapes Shapes => Painter.Shapes;
            public View View => Painter.View;
            public Night Night => Stage.Night;
            public Words Words => Stage.Words;
            public float Unit => View.Unit;
            public float MiddleX => At.MiddleX;
            public float MiddleY => At.MiddleY;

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
                    var line = frame.At.Healed;
                    var size = line.Size * (what.Points > 0 ? 28f / 19f : 1f);
                    frame.Painter.Text(font, text, line.X, line.Y - 12f * frame.Unit * Curve.Out(age / 0.8f), size, DialInk.Now.Fade(1f - Curve.Seg(age, 1f, 1.4f)));
                    return;
            }
        }

        private void DrawPoints(in Frame frame, in Happening down, float age, float x, float y)
        {
            if (age < 0.06f) return;
            var ink = DialInk.Light.Fade(1f - Curve.Seg(age, 0.65f, 0.9f));
            var rise = (34f + 16f * Curve.Out(age / 0.8f)) * frame.Unit;
            frame.Painter.Text(narrow, "+" + down.Points, x, y - rise, 24f * frame.Unit, ink);
            if (down.Head) Headline(frame, frame.Words.Head, x, y - rise - 24f * frame.Unit, 17f * frame.Unit, DialInk.Now.Fade(ink.A / 255f));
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
            var (radius, unit) = (frame.At.DialRadius, frame.Unit);
            var y = frame.View.Bottom - frame.At.DialShows + radius;
            // The part of the rim that is on the screen.
            var half = Mathf.Acos(1f - frame.At.DialShows / radius);

            shapes.Disc(x, y, radius, DialInk.Disc);
            var edge = Up - half + night.HourShare * half * 2f;
            shapes.Pie(x, y, radius, Up - half - 0.6f, edge, DialInk.Now);
            float normalX = Mathf.Sin(edge), normalY = -Mathf.Cos(edge), offset = -(normalX * x + normalY * y);
            shapes.Clip(-normalX, -normalY, -offset);
            DrawScore(frame, DialInk.Light);
            shapes.Unclip();
            shapes.Clip(normalX, normalY, offset);
            DrawScore(frame, DialInk.OnNow);
            shapes.Unclip();
            Dial.TickMark(shapes, x, y, edge, radius - 90f * unit, radius + 5f * unit, 2.5f, DialInk.Light);

            shapes.Ring(x, y, radius + 7f * unit, 1.5f, DialInk.Tick);
            for (var i = -12; i <= 12; i++) Dial.TickMark(shapes, x, y, Up + i * half / 12f, radius + 7f * unit, radius + (i % 6 == 0 ? 17f : 12f) * unit, 1.5f, DialInk.Tick);
            foreach (var zombie in night.Zombies) DrawMark(frame, y, half, zombie.At, zombie.Breed == Breed.Brute ? 1.5f : 1f, DialInk.Then);
            if (night.Lamp is { } lamp) DrawMark(frame, y, half, lamp, 1.3f, DialInk.Now);
        }

        private void DrawScore(in Frame frame, Ink ink) =>
            Dial.Digits(frame.Painter, wide, frame.Stage.Digits, frame.At.Score.X, frame.At.Score.Y, frame.At.Score.Size, frame.At.ScoreRoom, ink);

        /// <summary>The top of the rim is straight ahead, and both ends of it are behind the player.</summary>
        private static void DrawMark(in Frame frame, float y, float half, System.Numerics.Vector2 at, float size, Ink ink)
        {
            var angle = Up + frame.Bearing(at) / Mathf.PI * half;
            var near = 1f - Curve.Clamp01(System.Numerics.Vector2.Distance(at, frame.Night.Player.At) / 20f);
            var far = frame.At.DialRadius + 22f * frame.Unit;
            frame.Shapes.Disc(frame.MiddleX + Mathf.Cos(angle) * far, y + Mathf.Sin(angle) * far, (2.2f + 5f * near) * size * frame.Unit, ink.Fade(0.45f + 0.55f * near));
        }

        private void DrawStatus(in Frame frame)
        {
            var (view, night) = (frame.View, frame.Night);
            // The moon can pass behind the time.
            var unit = frame.Unit;
            Band(frame, view.Top - 9f, view.Top + 40f * unit, 0.75f);
            Slope(frame, view.Top + 40f * unit, view.Top + 90f * unit, 0.75f, 0f);
            for (var i = 0; i < Player.MostHealth; i++)
            {
                var left = i < night.Player.Health;
                float x = frame.At.LightX(i), y = frame.At.LightY;
                frame.Shapes.Disc(x, y, frame.At.LightRadius, left ? DialInk.Now : DialInk.ThenDark);
                if (left) frame.Shapes.Disc(x, y, 3f * unit, DialInk.Light);
            }
            var now = frame.Words.HourName(night.Hour) + "  " + Words.Time(night.Survived);
            var line = frame.At.Status;
            Body(frame, now, new Line(line.X, line.Y, Fitted(frame, sans, now, line.Size, frame.At.StatusRoom)), DialInk.Light);
        }

        private void DrawPlay(in Frame frame, (float X, float Y, float ThumbX, float ThumbY)? stick)
        {
            DrawSight(frame);
            if (frame.Stage.Pause.IsOn) return;
            if (stick is { } thumb) DrawStick(frame, thumb);
            foreach (var effect in frame.Stage.Effects)
            {
                if (effect.What.What == What.HourStruck && effect.Age < 2.2f)
                    Title(frame, frame.Words.HourName(frame.Night.Hour), frame.At.Hour, effect.Age, DialInk.Light.Fade(1f - Curve.Seg(effect.Age, 1.7f, 2.2f)));
                if (effect.What.What == What.LampLit && frame.Night.Lamp != null) DrawLampLine(frame, effect.Age);
            }
        }

        // The clock tower stands right behind it, and the yard is empty, so a band from side to side hides nobody.
        private void DrawLampLine(in Frame frame, float age)
        {
            // On a low screen the points of the last zombie stand in the same place, and they go first.
            var share = (frame.At.Low ? Curve.Seg(age, 0.8f, 0.95f) : 1f) * (1f - Curve.Seg(age, 2.5f, 3f));
            var line = frame.At.Lamp;
            Band(frame, line.Y - line.Size * 1.3f, line.Y + line.Size * 0.6f, 0.9f * share);
            Body(frame, frame.Words.LampLit, line, DialInk.Now.Fade(share));
        }

        // Zombies come on while the gun is empty, so the dark behind this line is only as wide as its words.
        private void DrawReloadLine(in Frame frame)
        {
            var line = frame.At.Reload;
            float half = frame.Painter.Measure(sans, frame.Words.Reload, line.Size) / 2f, y = line.Y - line.Size * 0.33f;
            frame.Shapes.Pill(line.X - half, y, line.X + half, y, line.Size * 1.5f, DialInk.Night.Fade(0.85f));
            Body(frame, frame.Words.Reload, line, DialInk.Now);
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
            DrawReloadLine(frame);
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
            var (words, at) = (frame.Words, frame.At);
            Shade(frame, at.ShadeTop, 0.88f);
            var room = at.TitleRoom;
            var size = Fitted(frame, wide, Words.Name, at.Name.Size, room);
            float whole = frame.Painter.Measure(wide, Words.Name, size), name = whole - frame.Painter.Measure(wide, "R", size), left = at.Name.X - whole / 2f;
            frame.Painter.Text(wide, Words.Name.Substring(0, Words.Name.Length - 1), left, at.Name.Y, size, DialInk.Light, 0f);
            frame.Painter.Text(wide, "R", left + name, at.Name.Y, size, DialInk.Now, 0f);
            Lines(frame, words.Subtitle, at.Story, DialInk.Then);
            Headline(frame, words.Start, at.Start.X, at.Start.Y, at.Start.Size, DialInk.Now, room);
            Lines(frame, frame.Stage.HowTo, at.HowTo, DialInk.Light.Fade(0.85f));
            if (frame.Stage.Longest > 0) Body(frame, string.Format(words.Longest, Words.Time(frame.Stage.Longest)), at.Longest, DialInk.Now);
        }

        private void DrawEnd(in Frame frame)
        {
            var (words, stage, at) = (frame.Words, frame.Stage, frame.At);
            var age = stage.Flow.Age;
            // On a phone the moon and the zombies stand right behind the words.
            Shade(frame, frame.View.Top, (at.Low || at.Tall ? 0.8f : 0.62f) * Curve.Smooth(Curve.Seg(age, 0.4f, 1.2f)));
            Title(frame, words.Survived, at.Survived, age - 0.5f, DialInk.Light);
            if (age < LevelFlow.EndRest) return;
            var share = stage.Calm ? 1f : Curve.Out((age - LevelFlow.EndRest) / 0.7f);
            frame.Painter.Text(wide, Words.Time(stage.Night.Survived * share), at.Time.X, at.Time.Y, at.Time.Size, DialInk.Now);
            Body(frame, stage.IsRecord ? words.Record : string.Format(words.Longest, Words.Time(stage.Longest)), at.Record, stage.IsRecord ? DialInk.Now : DialInk.Light.Fade(0.85f));
            Body(frame, string.Format(words.Kills, stage.Night.Kills) + "    " + string.Format(words.Score, stage.Night.Score), at.Counts, DialInk.Light.Fade(0.85f));
            Headline(frame, words.Again, at.Again.X, at.Again.Y, at.Again.Size, DialInk.Now);
        }

        /// <summary>Darkens the view below <paramref name="top"/>, so words over it stay readable.</summary>
        private static void Shade(in Frame frame, float top, float strength)
        {
            var view = frame.View;
            Slope(frame, top - frame.At.ShadeSlope, top, 0f, strength);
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
        private void Title(in Frame frame, string text, in Line line, float age, Ink ink)
        {
            if (age <= 0f) return;
            var share = frame.Stage.Calm ? 1f : Curve.Out(age / 0.6f);
            Headline(frame, text, line.X, line.Y + (1f - share) * 26f, line.Size, ink.Fade(share * ink.A / 255f));
        }

        private Font HeadlineFont(Words words) => words.Chinese ? serif : wide;

        private void Headline(in Frame frame, string text, float x, float baseline, float size, Ink ink, float room = float.MaxValue)
        {
            var font = HeadlineFont(frame.Words);
            if (!frame.Words.Chinese) size *= 0.7f;
            frame.Painter.Text(font, text, x, baseline, Fitted(frame, font, text, size, room), ink);
        }

        /// <summary>The size, or less where the words are wider than their room.</summary>
        private static float Fitted(in Frame frame, Font font, string text, float size, float room) =>
            size * Mathf.Min(1f, room / frame.Painter.Measure(font, text, size));

        private void Lines(in Frame frame, string text, in Line first, Ink ink)
        {
            var y = first.Y;
            foreach (var line in text.Split('\n'))
            {
                Body(frame, line, new Line(first.X, y, Fitted(frame, sans, line, first.Size, frame.At.TitleRoom)), ink);
                y += first.Size * HudLayout.LineStep;
            }
        }

        private void Body(in Frame frame, string text, in Line line, Ink ink) =>
            frame.Painter.Text(sans, text, line.X, line.Y, line.Size, ink);

        private static void DrawIris(in Frame frame)
        {
            var flow = frame.Stage.Flow;
            if (!frame.Stage.Calm && flow.Step != FlowStep.Lost) Dial.Iris(frame.Painter, frame.MiddleX, frame.MiddleY, flow.Age / Dial.IrisFor);
        }

        /// <summary>The buttons in the corner, and the pause screen over everything.</summary>
        private void DrawPanel(in Frame frame)
        {
            var (stage, words) = (frame.Stage, frame.Words);
            var panel = new PausePanel(frame.Painter, HeadlineFont(words), sans, words.Chinese);
            if (stage.Pause.IsOn) panel.Screen(PauseScreen.Lay(stage.Pause, words.Pause, frame.View), stage.PauseDown);
            else if (stage.CanPause) panel.PauseButton();
            panel.SoundButton(stage.Muted);
        }
    }
}
