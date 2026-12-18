using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;

public class ProjectConfigurationTests
{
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