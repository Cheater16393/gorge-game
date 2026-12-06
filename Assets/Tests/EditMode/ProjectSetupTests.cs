using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gorge.Tests
{
    public class ProjectSetupTests
    {
        [Test]
        public void RenderPipeline_IsUrp()
        {
            // By type name: the test assembly needs no URP reference.
            var pipeline = GraphicsSettings.defaultRenderPipeline;
            Assert.IsNotNull(pipeline);
            Assert.AreEqual("UniversalRenderPipelineAsset", pipeline.GetType().Name);
        }

        [Test]
        public void ColorSpace_IsLinear()
        {
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace);
        }
    }
}
