using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gorge.Tests
{
    // Модель башни должна носить материалы проекта: свои материалы внутри
    // FBX приезжают белыми и без текстур.
    public class FilmTowerAssetsTests
    {
        const string Fbx = "Assets/Models/WatchtowerFilm.fbx";
        const string Folder = "Assets/Settings/Materials/Env/FilmTower/";
        const string Manifest = "Assets/Models/Tex/props/wiring_manifest.json";

        static Material[] Materials() => AssetDatabase.LoadAssetAtPath<GameObject>(Fbx)
            .GetComponentsInChildren<Renderer>(true)
            .SelectMany(r => r.sharedMaterials)
            .Distinct()
            .ToArray();

        [Test]
        public void Tower_UsesProjectMaterials()
        {
            var materials = Materials();
            Assert.IsFalse(materials.Any(m => m == null), "у части модели нет материала");
            var foreign = materials.Select(AssetDatabase.GetAssetPath)
                .Where(p => !p.StartsWith(Folder)).ToArray();
            Assert.IsEmpty(foreign, "материалы не из " + Folder);
        }

        [Test]
        public void Props_HaveTheirManifestTextures()
        {
            var textures = Regex.Matches(File.ReadAllText(Manifest), "\"([^\"]+)\":\\s*\\{\\s*\"diff\":\\s*\"([^\"]+)\"")
                .Cast<Match>()
                .ToDictionary(m => m.Groups[1].Value, m => Path.GetFileNameWithoutExtension(m.Groups[2].Value));
            var used = Materials().Where(m => textures.ContainsKey(m.name)).ToArray();
            Assert.Greater(used.Length, 10, "в модели не нашлись материалы из манифеста");

            var wrong = used.Where(m => m.GetTexture("_BaseMap") == null || m.GetTexture("_BaseMap").name != textures[m.name])
                .Select(m => m.name).ToArray();
            Assert.IsEmpty(wrong, "нет текстуры из манифеста");
        }

        // Палитра из журнала (3 декабря): в FBX эти материалы приезжают белыми.
        [TestCase("MAT_Concrete_stylized", "C2B79F")]
        [TestCase("MAT_MetalPaintDark_stylized", "204A50")]
        [TestCase("MAT_CheckerPlate_stylized", "2C3B50")]
        [TestCase("MAT_GalvPipe_stylized", "A9BBC2")]
        [TestCase("MAT_MilitaryPaint_stylized", "697D3C")]
        [TestCase("MAT_SheetMetal_stylized", "668095")]
        public void Architecture_UsesTheAgreedPalette(string name, string hex)
        {
            var material = Materials().Single(m => m.name == name);
            Assert.AreEqual(hex, ColorUtility.ToHtmlStringRGB(material.GetColor("_BaseColor")));
        }

        // «Material» и «material» — разные материалы модели, а для Windows это
        // один файл: один из предметов молча получает чужой вид.
        [Test]
        public void EveryModelMaterial_HasItsOwnAsset()
        {
            var map = ((ModelImporter)AssetImporter.GetAtPath(Fbx)).GetExternalObjectMap();
            var shared = map.GroupBy(p => AssetDatabase.GetAssetPath(p.Value))
                .Where(g => g.Count() > 1)
                .Select(g => string.Join(" и ", g.Select(p => p.Key.name)) + " -> " + g.Key)
                .ToArray();
            Assert.IsEmpty(shared, "разные материалы модели делят один файл");
        }

        [Test]
        public void Glass_IsTransparent()
        {
            var glass = Materials().Single(m => m.name == "MAT_Glass_stylized");
            Assert.GreaterOrEqual(glass.renderQueue, 3000, "стекло непрозрачное");
            Assert.Less(glass.GetColor("_BaseColor").a, 0.5f);
        }
    }
}
