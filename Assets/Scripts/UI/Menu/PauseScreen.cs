using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gorge.UI.Menu
{
    // Пауза — оверлей: игра НЕ останавливается (кооп). Esc открывает/закрывает.
    // Пока открыта: курсор свободен, ввод игрока гасится скриптами,
    // которые проверяют PauseScreen.IsOpen.
    public class PauseScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [SerializeField] GameObject panel = null;
        [SerializeField] GameObject settingsPanel = null;

        void Start() => SetOpen(false);

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                SetOpen(!IsOpen);
        }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            if (panel != null) panel.SetActive(open);
            if (!open && settingsPanel != null) settingsPanel.SetActive(false);
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        public void OnResume() => SetOpen(false);

        public void OnSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnQuitToMenu()
        {
            SetOpen(false);
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
            SceneManager.LoadScene("MenuScene");
        }
    }
}
