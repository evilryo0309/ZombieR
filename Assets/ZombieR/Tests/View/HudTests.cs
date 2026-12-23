using NUnit.Framework;
using UnityEngine;
using ZombieR;

/// <summary>What lies over the yard does not cover what the player has to read.</summary>
public class HudTests
{
    [TestCase(1280, 720)]
    [TestCase(1440, 900)]
    [TestCase(2560, 1080)]
    [TestCase(844, 390)]
    [TestCase(390, 844)]
    public void ThePauseWordsStandBetweenTheClockTowerAndTheSight(int width, int height)
    {
        var view = Hud.Fit(width, height);
        var eye = new GameObject("Eye").AddComponent<Camera>();
        try
        {
            eye.aspect = (float)width / height;
            eye.fieldOfView = YardView.FieldOfView(eye.aspect);
            eye.transform.position = new Vector3(Player.Start.X, Player.EyeHeight, Player.Start.Y);
            var lowest = eye.WorldToViewportPoint(Models.ClockFace + Vector3.down * Models.ClockRadius);
            view.ToField(0f, lowest.y * height, out _, out var clockEnds);
            var sightStarts = (view.Top + view.Bottom) / 2f - Hud.Sight;

            Assert.That(Hud.PausedY(view) - Hud.PausedSize, Is.GreaterThan(clockEnds), "The words cover the clock");
            Assert.That(Hud.PausedY(view), Is.LessThan(sightStarts - 6f), "The words cover the sight");
        }
        finally
        {
            Object.DestroyImmediate(eye.gameObject);
        }
    }
}
