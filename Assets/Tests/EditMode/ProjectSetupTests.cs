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
            // По имени типа: тестовой сборке не нужна ссылка на URP.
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
