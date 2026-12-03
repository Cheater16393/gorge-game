using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Тварь двигает NavMeshAgent, поэтому анимация обязана играть «на месте».
// Если тело в клипе уезжает от корня, игрок видит рывки назад (телепорт)
// и стреляет мимо коллайдера.
public class CreatureAnimAssetsTests
{
    const string PrefabPath = "Assets/Prefabs/Creature.prefab";
    const float MaxBodyOffset = 0.25f; // коллайдер твари — радиус 0.45

    [TestCase("Idle")]
    [TestCase("Walk")]
    [TestCase("Run")]
    [TestCase("Scream")]
    [TestCase("Attack")]
    public void Body_stays_over_the_collider(string state)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            var animator = go.GetComponentInChildren<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Assert.IsNotNull(hips, "у модели нет кости таза");

            animator.Rebind();
            var farthest = 0f;
            for (var i = 0; i <= 20; i++)
            {
                animator.Play(state, 0, Mathf.Min(i / 20f, 0.999f));
                animator.Update(0f);
                var local = go.transform.InverseTransformPoint(hips.position);
                farthest = Mathf.Max(farthest, new Vector2(local.x, local.z).magnitude);
            }

            Assert.Less(farthest, MaxBodyOffset,
                $"{state}: тело уезжает от коллайдера на {farthest:0.00} м");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
