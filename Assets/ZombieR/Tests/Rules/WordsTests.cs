using System;
using System.Linq;
using Kit;
using NUnit.Framework;
using ZombieR;

public class WordsTests
{
    [TestCase(0f, ExpectedResult = "0:00")]
    [TestCase(9.9f, ExpectedResult = "0:09")]
    [TestCase(75f, ExpectedResult = "1:15")]
    [TestCase(754f, ExpectedResult = "12:34")]
    public string ATimeIsMinutesAndSeconds(float seconds) => Words.Time(seconds);

    [Test]
    public void TheClockGoesRound([Values] bool chinese)
    {
        var words = chinese ? Words.Zh : Words.En;

        Assert.That(Enumerable.Range(0, 12).Select(words.HourName).Distinct().Count(), Is.EqualTo(12));
        Assert.That(words.HourName(13), Is.EqualTo(words.HourName(1)));
        Assert.That(words.HourName(0), Is.EqualTo(chinese ? "午夜" : "Midnight"));
    }

    [Test]
    public void TheTitleTellsWhereTheGameComesFromAndIsNotSureOfTheYear()
    {
        foreach (var part in new[] { "2014 年左右", "檔案遺失", "2026 年", "因為喜歡" }) Assert.That(Words.Zh.Subtitle, Does.Contain(part));
        foreach (var part in new[] { "around 2014", "files lost", "2026", "for the love of it" }) Assert.That(Words.En.Subtitle, Does.Contain(part));
    }

    [Test]
    public void BothLanguagesSayEverything()
    {
        foreach (var field in typeof(Words).GetFields().Where(f => f.FieldType == typeof(string) && !f.IsStatic))
        foreach (var words in new[] { Words.Zh, Words.En })
            Assert.That(field.GetValue(words), Is.Not.Null.And.Not.Empty, field.Name);
    }

    [Test]
    public void ThePauseSpeaksOfANightInTheLanguageOfThePage()
    {
        foreach (var words in new[] { Words.Zh, Words.En })
        {
            Assert.That(words.Pause.Chinese, Is.EqualTo(words.Chinese));
            foreach (PauseChoice choice in Enum.GetValues(typeof(PauseChoice))) Assert.That(words.Pause.For(choice, false), Is.Not.Null.And.Not.Empty);
            // The words of the kit speak of a level, and this game has nights.
            Assert.That(words.Pause.StartAgain, Does.Not.Contain("關").And.Not.Contain("level"));
        }
    }
}
