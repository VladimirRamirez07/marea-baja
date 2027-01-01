using System.IO;
using System.Linq;
using MareaBaja.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MareaBaja.Tests
{
    public class ProjectSetupTests
    {
        [Test]
        public void UniversalRenderPipelineIsActive()
        {
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.currentRenderPipeline);
        }

        [Test]
        public void ProjectUsesLinearColorSpace()
        {
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace);
        }

        [Test]
        public void SandboxIsTheFirstEnabledScene()
        {
            var first = EditorBuildSettings.scenes.First(scene => scene.enabled);
            Assert.AreEqual(SceneNames.Sandbox, Path.GetFileNameWithoutExtension(first.path));
            Assert.IsTrue(File.Exists(first.path));
        }
    }
}
