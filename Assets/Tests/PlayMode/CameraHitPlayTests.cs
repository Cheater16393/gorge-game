using System.Collections;
using System.Reflection;
using Gorge.Combat;
using Gorge.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gorge.Tests
{
    // The creature hit must read clearly: the camera visibly rocks and shifts,
    // then returns by itself to where the player looks.
    public class CameraHitPlayTests
    {
        GameObject _rig;
        Transform _cam;
        FirstPersonController _fpc;
        HealthBehaviour _health;
        Vector3 _camBase;

        [SetUp]
        public void SetUp()
        {
            _rig = new GameObject("Rig");
            _rig.SetActive(false);
            _rig.AddComponent<CharacterController>();
            _health = _rig.AddComponent<HealthBehaviour>();
            _fpc = _rig.AddComponent<FirstPersonController>();
            _cam = new GameObject("CamHolder").transform;
            _cam.SetParent(_rig.transform, false);
            _cam.localPosition = _camBase = new Vector3(0f, 1.6f, 0f);
            Field("camHolder").SetValue(_fpc, _cam);
            _rig.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Object.Destroy(_rig);
        }

        static FieldInfo Field(string name) =>
            typeof(FirstPersonController).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);

        // How far the camera currently deviates from the player's own view.
        float Punch() => Quaternion.Angle(_cam.localRotation,
            Quaternion.Euler((float)Field("_pitch").GetValue(_fpc), 0f, 0f));

        [UnityTest]
        public IEnumerator Hit_shakes_camera_hard_then_returns()
        {
            yield return null;
            _health.Damage(12f);

            float angle = 0f, shift = 0f;
            var until = Time.time + 0.4f;
            while (Time.time < until)
            {
                yield return null;
                angle = Mathf.Max(angle, Punch());
                shift = Mathf.Max(shift, Vector3.Distance(_cam.localPosition, _camBase));
            }
            Assert.Greater(angle, 5f, "camera barely rocked");
            Assert.Greater(shift, 0.07f, "camera barely shifted");

            yield return new WaitForSeconds(0.5f);
            Assert.Less(Punch(), 0.1f, "hit pitch did not return");
            Assert.Less(Vector3.Distance(_cam.localPosition, _camBase), 0.001f, "camera did not return to place");
        }

        [UnityTest]
        public IEnumerator Camera_holds_still_while_the_game_is_stopped()
        {
            yield return null;
            _health.Damage(12f);
            yield return null;
            Time.timeScale = 0f; // pause and death screen
            yield return null;
            var position = _cam.localPosition;
            // Comparing only the hit pitch: the view itself is turned by the real
            // mouse if someone is at the computer during the run.
            var punch = Punch();

            for (var i = 0; i < 5; i++)
            {
                yield return null;
                Assert.Less(Vector3.Distance(_cam.localPosition, position), 0.001f, "camera jitters on pause");
                Assert.Less(Mathf.Abs(Punch() - punch), 0.1f, "camera turns on pause");
            }
        }
    }
}
