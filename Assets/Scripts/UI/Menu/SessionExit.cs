using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Clean exit from the game scene (Restart and To-menu).
    // NetworkManager lives in DontDestroyOnLoad: Shutdown alone is not enough —
    // it completes asynchronously and does not remove the object; the new scene
    // would get a second manager and could not start a host.
    public static class SessionExit
    {
        public static IEnumerator Load(string scene)
        {
            var nm = NetworkManager.Singleton;
            if (nm != null)
            {
                nm.Shutdown();
                Object.Destroy(nm.gameObject);
                yield return null;
            }
            // After the wait: the network stop manages to declare game over,
            // and that freezes time.
            Time.timeScale = 1f;
            UiGate.InputBlocked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(scene);
        }
    }
}
