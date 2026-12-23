using System.Globalization;
using System.Threading;
using NUnit.Framework;
using ZombieR;

public class ProbeTests
{
    [Test]
    public void ItWritesTheGameAsJson()
    {
        var before = Thread.CurrentThread.CurrentCulture;
        try
        {
            // A culture with a decimal comma would break the JSON.
            Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");
            var stage = new Stage(Words.En, seed: 1, best: 0, calm: false) { Touch = true };
            stage.Advance(1f / 60f, default, press: true);

            var text = Probe.Describe(stage);

            Assert.That(text, Does.StartWith("{\"step\":\"Playing\",\"howTo\":\"" + Words.En.HowToTouch.Replace("\n", "\\n") + "\",\"hour\":0,\"survived\":0.0,\"score\":0,\"kills\":0,\"health\":4,\"rounds\":8,\"x\":0.00,\"y\":-3.00,\"yaw\":0.00,\"pitch\":0.00,"));
            Assert.That(text, Does.Match(@"""lamp"":null,""zombies"":\[\[-?\d+\.\d\d,-?\d+\.\d\d,0\.0\d,1\.50,1\.78\]\]\}$"));
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = before;
        }
    }

    [Test]
    public void ItSaysWhenTheNightWaits()
    {
        var stage = new Stage(Words.En, seed: 1, best: 0, calm: false);
        stage.Advance(1f / 60f, default, press: true);
        Assert.That(Probe.Describe(stage), Does.Contain("\"paused\":false"));

        stage.Pause();

        Assert.That(Probe.Describe(stage), Does.Contain("\"paused\":true"));
    }
}
