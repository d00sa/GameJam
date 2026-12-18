using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;

public class ProjectConfigurationTests
{
    [Test]
    public void TitleOpensBeforeTheFirstStage()
    {
        var enabled = System.Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled);
        Assert.AreEqual("Assets/Scenes/Title.unity", enabled[0].path);
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(enabled[0].path));
        Assert.IsTrue(System.Array.Exists(enabled, scene => scene.path == "Assets/Scenes/Stages/Stage01.unity"));
    }

    [TestCase("Ending")]
    [TestCase("GameOver")]
    public void ResultSceneIsEnabled(string name)
    {
        string path = $"Assets/Scenes/{name}.unity";
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(path));
        Assert.IsTrue(System.Array.Exists(EditorBuildSettings.scenes, scene => scene.enabled && scene.path == path));
    }

    [Test]
    public void RenderPipelineConfigured()
    {
        Assert.IsNotNull(
            GraphicsSettings.defaultRenderPipeline,
            "Default Render Pipeline is not configured."
        );
    }

    [Test]
    public void SmokeTest2DExists()
    {
        var scenes = AssetDatabase.FindAssets(
            "SmokeTest2D t:Scene"
        );

        Assert.IsNotEmpty(
            scenes,
            "SmokeTest2D scene is missing."
        );
    }

    [Test]
    public void SmokeTest3DExists()
    {
        var scenes = AssetDatabase.FindAssets(
            "SmokeTest3D t:Scene"
        );

        Assert.IsNotEmpty(
            scenes,
            "SmokeTest3D scene is missing."
        );
    }
}
