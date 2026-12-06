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

        // Замкнутый кусок сетки с вывернутыми гранями игра рисует изнанкой:
        // дверь без глазка, рама пустая, перила как жестянки.
        [Test]
        public void Tower_HasNoInsideOutPieces()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var outwardSign = Mathf.Sign(SignedVolumes(cube.GetComponent<MeshFilter>().sharedMesh, Matrix4x4.identity).Single());
            Object.DestroyImmediate(cube);

            var bad = new System.Collections.Generic.List<string>();
            foreach (var filter in AssetDatabase.LoadAssetAtPath<GameObject>(Fbx).GetComponentsInChildren<MeshFilter>(true))
                foreach (var volume in SignedVolumes(filter.sharedMesh, filter.transform.localToWorldMatrix))
                    if (Mathf.Sign(volume) != outwardSign) bad.Add(filter.name);
            Assert.IsEmpty(bad, "вывернутых кусков: " + bad.Count + ", в мешах " + string.Join(", ", bad.Distinct()));
        }

        // Объёмы замкнутых кусков сетки (вершины склеены по положению).
        static System.Collections.Generic.List<float> SignedVolumes(Mesh mesh, Matrix4x4 toWorld)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var ids = new System.Collections.Generic.Dictionary<Vector3Int, int>();
            var welded = new int[vertices.Length];
            for (var i = 0; i < vertices.Length; i++)
            {
                var p = toWorld.MultiplyPoint3x4(vertices[i]);
                var key = Vector3Int.RoundToInt(p * 2000f);
                if (!ids.TryGetValue(key, out var id)) ids[key] = id = ids.Count;
                welded[i] = id;
            }
            // куски связаны только общими рёбрами, на которых сходятся ровно две грани:
            // коробки, соприкасающиеся углами или плоскостью, остаются отдельными
            var count = triangles.Length / 3;
            var parent = Enumerable.Range(0, count).ToArray();
            int Find(int a) { while (parent[a] != a) a = parent[a] = parent[parent[a]]; return a; }
            var edges = new System.Collections.Generic.Dictionary<(int, int), System.Collections.Generic.List<int>>();
            for (var t = 0; t < count; t++)
                for (var k = 0; k < 3; k++)
                {
                    int a = welded[triangles[t * 3 + k]], b = welded[triangles[t * 3 + (k + 1) % 3]];
                    var edge = a < b ? (a, b) : (b, a);
                    if (!edges.TryGetValue(edge, out var list)) edges[edge] = list = new System.Collections.Generic.List<int>();
                    list.Add(t);
                }
            foreach (var list in edges.Values)
                if (list.Count == 2) parent[Find(list[0])] = Find(list[1]);
            var open = new System.Collections.Generic.HashSet<int>();
            foreach (var list in edges.Values)
                if (list.Count != 2) foreach (var t in list) open.Add(Find(t));
            var volume = new System.Collections.Generic.Dictionary<int, float>();
            for (var tri = 0; tri < count; tri++)
            {
                var t = tri * 3;
                var root = Find(tri);
                if (open.Contains(root)) continue;
                var a = toWorld.MultiplyPoint3x4(vertices[triangles[t]]);
                var b = toWorld.MultiplyPoint3x4(vertices[triangles[t + 1]]);
                var c = toWorld.MultiplyPoint3x4(vertices[triangles[t + 2]]);
                volume[root] = (volume.TryGetValue(root, out var v) ? v : 0f) + Vector3.Dot(a, Vector3.Cross(b, c)) / 6f;
            }
            // болты, линзы и заклёпки объёмом меньше 500 см³ не считаем: их не видно
            return volume.Values.Where(v => Mathf.Abs(v) > 5e-4f).ToList();
        }

        // Тарелка и антенна стоят на крыше, а не лежат на полу ствола.
        [Test]
        public void RoofKit_IsOnTheRoof()
        {
            var points = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx).GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.name.StartsWith("WT_"))
                .SelectMany(f => f.sharedMesh.vertices.Select(v => f.transform.TransformPoint(v)))
                .ToArray();
            Assert.IsTrue(points.Any(p => Vector3.Distance(p, new Vector3(4.6f, 28.21f, -4.9f)) < 0.3f), "тарелки нет на крыше");
            Assert.IsTrue(points.Any(p => Vector3.Distance(p, new Vector3(-3.78f, 31.79f, -5.4f)) < 0.3f), "антенны нет на крыше");
            var onFloor = points.Count(p => new Vector2(p.x, p.z).magnitude < 0.7f && p.y < 0.25f);
            // у пола в центре есть один законный узел сетки; тарелка давала сотни точек
            Assert.Less(onFloor, 5, "в центре пола лежит что-то лишнее");
        }

        [Test]
        public void Shadows_AreSoftAndCascaded()
        {
            var asset = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>("Assets/Settings/PC_RPAsset.asset"));
            Assert.GreaterOrEqual(asset.FindProperty("m_ShadowCascadeCount").intValue, 2, "тени в один каскад: ступенчатые края");
            Assert.IsTrue(asset.FindProperty("m_SoftShadowsSupported").boolValue, "мягкие тени выключены");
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
