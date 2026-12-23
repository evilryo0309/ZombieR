using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using ZombieR;

/// <summary>What the player sees has the size that the rules count with.</summary>
public class ModelTests
{
    private static readonly Breed[] Breeds = { Breed.Walker, Breed.Runner, Breed.Brute };

    [TestCaseSource(nameof(Breeds))]
    public void AZombieIsAsTallAndAsWideAsTheRulesSay(Breed breed)
    {
        var bounds = Models.Zombie(breed, out _).bounds;

        Assert.That(bounds.min.y, Is.EqualTo(0f).Within(0.08f), "Its feet are not on the ground");
        Assert.That(bounds.max.y, Is.EqualTo(breed.HeadHeight + breed.HeadRadius).Within(0.2f));
        Assert.That(bounds.extents.x, Is.EqualTo(breed.Radius).Within(breed.Radius * 0.45f));
    }

    [Test]
    public void EveryStoneOfTheRulesStandsInTheYard()
    {
        var mesh = Models.Stones();
        var corners = mesh.vertices;

        foreach (var stone in Yard.Clock.Stones)
        {
            var near = corners.Where(corner => new Vector2(corner.x - stone.At.X, corner.z - stone.At.Y).magnitude < stone.Radius + 0.35f).ToList();
            Assert.That(near.Max(corner => corner.y), Is.GreaterThan(stone.Height * 0.35f), $"{stone.Kind} at {stone.At}");
        }
    }

    [Test]
    public void EveryFaceKnowsWhichWayItLooks()
    {
        foreach (var mesh in new[] { Models.Ground(), Models.Stones(), Models.Fence(), Models.Gun(), Models.Zombie(Breed.Brute, out _) })
            Assert.That(mesh.normals.Min(normal => normal.magnitude), Is.EqualTo(1f).Within(0.01f), mesh.name + " has a face without light");
    }

    [Test]
    public void AHurtZombieLosesHalfItsFace()
    {
        var log = new List<Happening>();
        var night = new Night(Yard.Clock, new Kit.Dice(1), _ => new Wave { Walkers = 1, Gap = 1f, Lasts = 100f, Pace = 1f });
        night.Step(0.01f, default, log);
        var zombie = night.Zombies.Single();
        var limbs = new Vector4[Limbs.Count];

        Limbs.Of(zombie, 0f, limbs);
        Assert.That(limbs[Limbs.HalfFace].w, Is.Zero);

        zombie.Hurt(1);
        Limbs.Of(zombie, 0f, limbs);
        Assert.That(limbs[Limbs.HalfFace].w, Is.EqualTo(1f));
    }
}
