using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Чистый уход из игровой сцены («Заново» и «В меню»).
    // NetworkManager живёт в DontDestroyOnLoad: одного Shutdown мало — он
    // отрабатывает не сразу и объект не удаляет, новая сцена получала бы
    // второй менеджер и не могла поднять хост.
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
            // После ожидания: остановка сети успевает объявить конец игры,
            // а он замораживает время.
            Time.timeScale = 1f;
            UiGate.InputBlocked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(scene);
        }
    }
}
