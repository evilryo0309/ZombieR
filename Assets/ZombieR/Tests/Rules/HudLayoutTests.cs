using System.Collections.Generic;
using System.Linq;
using Kit;
using NUnit.Framework;
using ZombieR;

/// <summary>Everything on the glass has its own place, and is large enough to read and to press.</summary>
public class HudLayoutTests
{
    private const float Smallest = 12f, SmallestStory = 16f, SmallestButton = 44f;

    private static readonly (int Width, int Height)[] Upright = { (360, 640), (360, 740), (390, 844), (430, 932) };
    private static readonly (int Width, int Height)[] Sideways = { (640, 360), (740, 360), (844, 390), (844, 346), (844, 296), (932, 430) };
    private static readonly (int Width, int Height)[] Computers = { (900, 540), (1280, 720), (1440, 900), (2560, 1080) };
    private static IEnumerable<(int Width, int Height)> Pages => Upright.Concat(Sideways).Concat(Computers);

    private static HudLayout On((int Width, int Height) page, float pixelRatio = 1f) =>
        new HudLayout(HudLayout.Fit(page.Width * pixelRatio, page.Height * pixelRatio, pixelRatio));

    private static float Top(Line line) => line.Y - line.Size * 0.85f;
    private static float Bottom(Line line, int lines = 1) => line.Y + line.Size * (0.2f + (lines - 1) * HudLayout.LineStep);

    private static void StandUnderEachOther(params (string Name, float Top, float Bottom)[] parts)
    {
        for (var i = 1; i < parts.Length; i++)
            Assert.That(parts[i].Top, Is.GreaterThanOrEqualTo(parts[i - 1].Bottom), $"The {parts[i].Name} covers the {parts[i - 1].Name}");
    }

    [Test]
    public void EveryLineIsLargeEnoughToRead([ValueSource(nameof(Pages))] (int, int) page, [Values(1f, 2f, 3f)] float pixelRatio)
    {
        var layout = On(page, pixelRatio);
        float Pixels(Line line) => line.Size / layout.View.Pixel;

        foreach (var line in new[] { layout.Status, layout.Hour, layout.Lamp, layout.Reload, layout.Healed, layout.Name, layout.Start, layout.Longest })
            Assert.That(Pixels(line), Is.GreaterThanOrEqualTo(Smallest - 0.01f));
        foreach (var line in new[] { layout.Survived, layout.Time, layout.Record, layout.Counts, layout.Again })
            Assert.That(Pixels(line), Is.GreaterThanOrEqualTo(Smallest - 0.01f));
        foreach (var line in new[] { layout.Story, layout.HowTo })
            Assert.That(Pixels(line), Is.GreaterThanOrEqualTo(SmallestStory - 0.01f));
        Assert.That(Corner.Size(layout.View) / layout.View.Pixel, Is.GreaterThanOrEqualTo(SmallestButton));
    }

    [Test]
    public void APhoneHeldSidewaysGetsAUnitForEachPixel()
    {
        foreach (var page in Sideways.Where(page => page.Height <= 400))
        {
            var layout = On(page, 3f);
            Assert.That((layout.Low, layout.Tall), Is.EqualTo((true, false)), $"{page}");
            Assert.That(layout.View.Pixel, Is.EqualTo(1f).Within(0.001f), $"{page}");
        }
    }

    [Test]
    public void AComputerSeesWhatItSawBefore()
    {
        var layout = On((1440, 900));

        Assert.That(new[] { layout.View.Left, layout.View.Top, layout.View.Right, layout.View.Bottom, layout.View.Scale },
            Is.EqualTo(new[] { 0f, -11.25f, 900f, 551.25f, 1.6f }).Within(0.001f));
        Assert.That((layout.DialRadius, layout.DialShows), Is.EqualTo((168f, 86f)));
        void Stands(Line line, float x, float y, float size) => Assert.That(new[] { line.X, line.Y, line.Size }, Is.EqualTo(new[] { x, y, size }).Within(0.001f));
        Stands(layout.Status, 450f, 24.75f, 17f);
        Stands(layout.Reload, 450f, 317f, 14f);
        Stands(layout.Name, 450f, 331.25f, 92f);
        Stands(layout.Story, 450f, 365.25f, 16f);
        Stands(layout.Start, 450f, 443.25f, 29f);
        Stands(layout.HowTo, 450f, 475.25f, 15.5f);
        Stands(layout.Longest, 450f, 529.25f, 15.5f);
        Stands(layout.Survived, 450f, 146f, 30f);
        Stands(layout.Time, 450f, 232f, 92f);
        Stands(layout.Record, 450f, 266f, 18f);
        Stands(layout.Counts, 450f, 294f, 18f);
        Stands(layout.Again, 450f, 350f, 29f);
    }

    [Test]
    public void TheTitleHasItsLinesUnderEachOther([ValueSource(nameof(Pages))] (int, int) page)
    {
        var layout = On(page);
        var name = ("name", Top(layout.Name), Bottom(layout.Name));
        var story = ("story", Top(layout.Story), Bottom(layout.Story, 2));
        var start = ("start", Top(layout.Start), Bottom(layout.Start));
        var howTo = ("how to play", Top(layout.HowTo), Bottom(layout.HowTo, 2));
        var longest = ("longest", Top(layout.Longest), Bottom(layout.Longest));
        var end = ("end of the screen", layout.View.Bottom, 0f);
        if (layout.Low)
        {
            StandUnderEachOther(name, story, end);
            StandUnderEachOther(start, howTo, longest, end);
            Assert.That(layout.Start.X - layout.Name.X, Is.GreaterThanOrEqualTo(layout.TitleRoom), "The two halves of the title meet");
        }
        else StandUnderEachOther(name, story, start, howTo, longest, end);
    }

    [Test]
    public void TheEndStandsBetweenTheTopRowAndTheDial([ValueSource(nameof(Pages))] (int, int) page)
    {
        var layout = On(page);

        StandUnderEachOther(
            ("top row", 0f, Bottom(layout.Status)),
            ("headline", Top(layout.Survived), Bottom(layout.Survived)),
            // Digits have no part under the line.
            ("time", layout.Time.Y - layout.Time.Size * 0.72f, layout.Time.Y),
            ("record", Top(layout.Record), Bottom(layout.Record)),
            ("counts", Top(layout.Counts), Bottom(layout.Counts)),
            ("next press", Top(layout.Again), Bottom(layout.Again)),
            ("dial", layout.DialTop, 0f));
    }

    [Test]
    public void TheWordsOfTheNightLeaveTheSightFree([ValueSource(nameof(Pages))] (int, int) page)
    {
        var layout = On(page);

        StandUnderEachOther(
            ("top row", 0f, Bottom(layout.Status)),
            ("hour", Top(layout.Hour), Bottom(layout.Hour)),
            ("lamp line", Top(layout.Lamp), Bottom(layout.Lamp)),
            ("sight", layout.MiddleY - HudLayout.Sight, layout.MiddleY + HudLayout.Sight),
            ("reload line", Top(layout.Reload), Bottom(layout.Reload)),
            ("dial", layout.DialTop, 0f));
    }

    /// <summary>The points of a hit rise from the sight, and on a low screen they need the room over it.</summary>
    [Test]
    public void OnALowScreenTheHourLeavesTheRoomOverTheSightToThePoints([ValueSource(nameof(Sideways))] (int, int) page)
    {
        var layout = On(page);
        // Midnight, the longest one in English.
        var half = layout.Hour.Size * 2.3f;

        Assert.That(layout.Hour.X + half, Is.LessThan(layout.MiddleX - 45f * layout.Unit));
        Assert.That(layout.Hour.X - half, Is.GreaterThan(layout.View.Left + 20f * layout.Unit));
    }

    [Test]
    public void TheTopRowHasRoomForTheHealthTheTimeAndTheButtons([ValueSource(nameof(TopRows))] (int, int) page)
    {
        var layout = On(page);
        var (view, half) = (layout.View, layout.StatusRoom / 2f);
        // The longest time of a night is about this wide at its full size.
        var time = layout.Status.Size * 7.7f;

        Assert.That(layout.Status.X - half, Is.GreaterThan(layout.LightX(Player.MostHealth - 1) + layout.LightRadius));
        Assert.That(layout.Status.X + half, Is.LessThan(Corner.X(view, CornerButton.Pause) - 8f * layout.Unit));
        Assert.That(layout.Status.Size / view.Pixel * System.Math.Min(1f, layout.StatusRoom / time), Is.GreaterThanOrEqualTo(Smallest));
    }

    /// <summary>The last one is the narrowest phone still in use.</summary>
    private static IEnumerable<(int Width, int Height)> TopRows => Pages.Append((320, 568));
}
