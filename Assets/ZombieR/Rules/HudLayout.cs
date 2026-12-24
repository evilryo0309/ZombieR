using Kit;

namespace ZombieR
{
    /// <summary>One line of words on the glass: its middle, the height it stands on, and its size.</summary>
    public readonly struct Line
    {
        public readonly float X, Y, Size;

        public Line(float x, float y, float size)
        {
            X = x;
            Y = y;
            Size = size;
        }
    }

    /// <summary>
    /// Where the words and the dial stand on the glass: on a computer, on a phone held upright, and on a phone held
    /// sideways, which is wide and has little height. Y points down.
    /// </summary>
    public readonly struct HudLayout
    {
        /// <summary>The size of the ring round the sight.</summary>
        public const float Sight = 25f;
        /// <summary>From one line to the next, as a share of its size.</summary>
        public const float LineStep = 1.55f;

        private const float TallWidth = 390f, TallHeight = 660f, WideWidth = 900f, WideHeight = 540f;
        // A unit of the low field is about one pixel. A window of less height than LowUnder gets it.
        private const float LowUnder = 480f, LowWidth = 620f, LowestLow = 290f, HighestLow = 400f;
        /// <summary>The marks on the rim of the dial reach this far past it.</summary>
        private const float Marks = 29f;

        public readonly View View;

        public HudLayout(View view) => View = view;

        /// <summary>The part of the drawing that every screen shows, whatever its shape.</summary>
        /// <param name="pixelRatio">Screen pixels in one pixel of the page.</param>
        public static View Fit(float pixelWidth, float pixelHeight, float pixelRatio = 1f)
        {
            if (pixelWidth < pixelHeight) return View.Fit(pixelWidth, pixelHeight, TallWidth, TallHeight, pixelRatio);
            var height = pixelHeight / pixelRatio;
            return height < LowUnder
                ? View.Fit(pixelWidth, pixelHeight, LowWidth, System.Math.Clamp(height, LowestLow, HighestLow), pixelRatio)
                : View.Fit(pixelWidth, pixelHeight, WideWidth, WideHeight, pixelRatio);
        }

        public float Unit => View.Unit;
        private float Width => View.Right - View.Left;
        private float Height => View.Bottom - View.Top;
        public bool Tall => Height > Width;
        /// <summary>True for a phone held sideways.</summary>
        public bool Low => !Tall && Height < WideHeight - 1f;
        public float MiddleX => (View.Left + View.Right) / 2f;
        public float MiddleY => (View.Top + View.Bottom) / 2f;

        private Line Middle(float y, float size) => new Line(MiddleX, y, size * Unit);

        public float DialRadius => (Low ? 130f : 168f) * Unit;
        /// <summary>How much of the dial is on the screen.</summary>
        public float DialShows => (Low ? 52f : 86f) * Unit;
        /// <summary>Where the dial begins, with the marks over its rim.</summary>
        public float DialTop => View.Bottom - DialShows - Marks * Unit;
        public Line Score => Middle(View.Bottom - DialShows * 0.45f, Low ? 22f : 34f);
        public float ScoreRoom => (Low ? 124f : 190f) * Unit;

        /// <summary>One of the lights that count the player's health.</summary>
        public float LightX(int number) => View.Left + (27f + number * 23f) * Unit;
        public float LightY => View.Top + 30f * Unit;
        public float LightRadius => 7.5f * Unit;
        private float LightsEnd => LightX(Player.MostHealth - 1) + LightRadius;
        private float PauseBegins => Corner.X(View, CornerButton.Pause) - 9f * Unit;
        /// <summary>The hour and the time. On a phone held upright they stand halfway between the lights and the pause button.</summary>
        public Line Status => new Line(Tall ? (LightsEnd + PauseBegins) / 2f : MiddleX, View.Top + 36f * Unit, 17f * Unit);
        /// <summary>How wide those words can be.</summary>
        public float StatusRoom => 2f * System.Math.Min(Status.X - LightsEnd, PauseBegins - Status.X) - 16f * Unit;

        /// <summary>On a low screen it stands on the left, because the points of a hit rise over the sight.</summary>
        public Line Hour => Low
            ? new Line(View.Left + Width * 0.24f, (View.Top + 40f * Unit + MiddleY - Sight) / 2f, 34f * Unit)
            : Middle(View.Top + Height * 0.27f, 54f);
        /// <summary>The line that sends the player to the lamp.</summary>
        public Line Lamp => Middle(Hour.Y + (Low ? 25f : 34f) * Unit, Low ? 16f : 17f);
        public Line Reload => Middle(MiddleY + Sight + (Low ? 20f : 22f) * Unit, 14f);
        public Line Healed => Middle(MiddleY + (Low ? 66f : 78f) * Unit, 19f);

        // On a low screen the name and its story stand on the left, and how to play stands on the right.
        private float FirstHalf => Low ? View.Left + Width * 0.27f : MiddleX;
        private float SecondHalf => Low ? View.Right - Width * 0.27f : MiddleX;
        private float NameY => View.Bottom - (Low ? 88f : Tall ? 286f : 220f) * Unit;
        /// <summary>How wide a line of the title can be.</summary>
        public float TitleRoom => Low ? Width * 0.44f : Width - 20f;
        public Line Name => new Line(FirstHalf, NameY, (Low ? 58f : Tall ? 62f : 92f) * Unit);
        public Line Story => new Line(FirstHalf, NameY + (Low ? 30f : 34f) * Unit, 16f * Unit);
        public Line Start => new Line(SecondHalf, NameY + (Low ? -26f : Tall ? 122f : 112f) * Unit, (Low ? 26f : 29f) * Unit);
        public Line HowTo => new Line(SecondHalf, NameY + (Low ? 6f : Tall ? 158f : 144f) * Unit, View.AtLeast(15.5f, 16f));
        public Line Longest => new Line(SecondHalf, NameY + (Low ? 62f : Tall ? 224f : 198f) * Unit, 15.5f * Unit);
        /// <summary>Where the dark behind the title is as dark as it gets, and how far over that it begins.</summary>
        public float ShadeTop => NameY - (Low ? 52f : Tall ? 74f : 58f) * Unit;
        public float ShadeSlope => (Low ? 56f : 110f) * Unit;

        // On a low screen the end fills the room between the top row and the dial.
        private float EndY => Low
            ? (View.Top + 44f * Unit + DialTop) / 2f
            : MiddleY - (Tall ? 70f : 66f) * Unit;
        public Line Survived => Middle(EndY - (Low ? 62f : 58f) * Unit, Low ? 22f : 30f);
        public Line Time => Middle(EndY + (Low ? -5f : 28f) * Unit, Low ? 60f : 92f);
        public Line Record => Middle(EndY + (Low ? 17f : 62f) * Unit, Low ? 16f : 18f);
        public Line Counts => Middle(EndY + (Low ? 38f : 90f) * Unit, Low ? 16f : 18f);
        public Line Again => Middle(EndY + (Low ? 71f : 146f) * Unit, Low ? 26f : 29f);
    }
}
