using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The creature is moved by the NavMeshAgent, so the animation must play in place.
// If the body travels away from the root in the clip, the player sees backward
// jerks (teleport) and shoots wide of the collider.
public class CreatureAnimAssetsTests
{
    const string PrefabPath = "Assets/Prefabs/Creature.prefab";
    const float MaxBodyOffset = 0.25f; // creature collider radius is 0.45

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
            Assert.IsNotNull(hips, "the model has no hip bone");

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
                $"{state}: body travels {farthest:0.00} m from the collider");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
