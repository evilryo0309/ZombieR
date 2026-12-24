using System;
using System.Linq;
using Kit;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ZombieR;
using Stage = ZombieR.Stage;

/// <summary>The yard does not show through the words that stand over it.</summary>
public class HudTests
{
    private const float Frame = 1f / 60f;
    /// <summary>Darker than anything else that is Night on the glass.</summary>
    private const float Dark = 0.8f;

    private Game game;
    private Painter painter;

    [SetUp]
    public void Open()
    {
        var path = EditorBuildSettings.scenes.Single(scene => scene.enabled).path;
        game = EditorSceneManager.OpenScene(path).GetRootGameObjects().Select(root => root.GetComponent<Game>()).Single();
        painter = new Painter((Shader)new SerializedObject(game).FindProperty("paint").objectReferenceValue);
    }

    [TearDown]
    public void Close() => painter.Dispose();

    /// <summary>A night with a gun that turns to the first zombie, until something happens.</summary>
    private static Stage Until(Words words, Func<Stage, bool> happened)
    {
        var stage = new Stage(words, seed: 1, best: 0, calm: true);
        stage.Advance(Frame, default, press: true);
        for (var i = 0; i < 60 * 60; i++)
        {
            var first = stage.Night.Zombies.FirstOrDefault();
            var gap = first == null ? System.Numerics.Vector2.UnitY : first.At - stage.Night.Player.At;
            stage.Advance(Frame, new Controls(turn: (float)Math.Atan2(gap.X, gap.Y) - stage.Night.Player.Yaw, auto: true), press: false);
            if (happened(stage)) return stage;
        }
        throw new InvalidOperationException("It did not happen within a minute");
    }

    /// <summary>The box round everything dark that the overlay draws in one frame.</summary>
    private Rect DarkOf(Stage stage, View view)
    {
        var hud = (Hud)new SerializedObject(game).FindProperty("hud").boxedValue;
        painter.Paint(view, () => hud.Draw(painter, stage, game.GetComponent<Camera>(), null));
        var night = DialInk.Night;
        var dark = painter.Shapes.Vertices.Where(v => v.Ink.R == night.R && v.Ink.G == night.G && v.Ink.B == night.B && v.Ink.A >= Dark * 255f).ToArray();
        Assert.That(dark, Is.Not.Empty, "Nothing dark lies behind the words");
        return Rect.MinMaxRect(dark.Min(v => v.X), dark.Min(v => v.Y), dark.Max(v => v.X), dark.Max(v => v.Y));
    }

    private void Covers(Rect dark, Line line, string text, Font font)
    {
        var half = painter.Measure(font, text, line.Size) / 2f;
        Assert.That(half, Is.GreaterThan(line.Size), "The words have no width");
        Assert.That(dark.xMin, Is.LessThan(line.X - half));
        Assert.That(dark.xMax, Is.GreaterThan(line.X + half));
        Assert.That(dark.yMin, Is.LessThan(line.Y - line.Size * 0.9f));
        Assert.That(dark.yMax, Is.GreaterThan(line.Y + line.Size * 0.25f));
    }

    private Font Sans => (Font)new SerializedObject(game).FindProperty("hud.sans").objectReferenceValue;

    [Test]
    public void ABandLiesBehindTheLineThatSendsThePlayerToTheLamp([Values] bool chinese, [Values(390, 844, 1440)] int width)
    {
        var words = chinese ? Words.Zh : Words.En;
        var view = HudLayout.Fit(width, width == 390 ? 844 : width == 844 ? 390 : 900);
        var stage = Until(words, now => now.Happenings.Any(h => h.What == What.LampLit));
        for (var i = 0; i < 60; i++) stage.Advance(Frame, default, press: false);

        var dark = DarkOf(stage, view);

        Covers(dark, new HudLayout(view).Lamp, words.LampLit, Sans);
        Assert.That(dark.xMin, Is.LessThanOrEqualTo(view.Left));
        Assert.That(dark.xMax, Is.GreaterThanOrEqualTo(view.Right));
        Assert.That(dark.yMax, Is.LessThan(new HudLayout(view).MiddleY - HudLayout.Sight), "The band covers the sight");
    }

    [Test]
    public void ADarkPlateLiesBehindTheReloadLine([Values] bool chinese, [Values(390, 844, 1440)] int width)
    {
        var words = chinese ? Words.Zh : Words.En;
        var view = HudLayout.Fit(width, width == 390 ? 844 : width == 844 ? 390 : 900);
        var stage = Until(words, now => now.Flow.Age > 1f);
        stage.Advance(Frame, new Controls(reload: true), press: false);
        while (!stage.Night.Gun.Reloading) stage.Advance(Frame, new Controls(fire: stage.Clock % 0.5f < 0.25f, reload: true), press: false);

        var dark = DarkOf(stage, view);

        Covers(dark, new HudLayout(view).Reload, words.Reload, Sans);
        Assert.That(dark.width, Is.LessThan(view.Right - view.Left), "It hides the zombies on both sides of the sight");
        Assert.That(dark.yMin, Is.GreaterThan(new HudLayout(view).MiddleY + HudLayout.Sight), "The plate covers the sight");
    }
}
