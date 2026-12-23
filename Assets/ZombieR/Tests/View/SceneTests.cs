using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ZombieR;

/// <summary>Nothing in the scene waits for an asset that was never assigned.</summary>
public class SceneTests
{
    [Test]
    public void TheSceneInTheBuildHasAllItsAssets()
    {
        var path = EditorBuildSettings.scenes.Single(scene => scene.enabled).path;
        var scene = EditorSceneManager.OpenScene(path);
        var game = scene.GetRootGameObjects().Select(root => root.GetComponent<Game>()).Single();

        var missing = new List<string>();
        var property = new SerializedObject(game).GetIterator();
        while (property.NextVisible(true))
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null) missing.Add(property.propertyPath);

        Assert.That(missing, Is.Empty);
    }
}
