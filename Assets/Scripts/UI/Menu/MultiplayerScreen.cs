using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gorge.UI.Menu
{
    // Дуо: создать игру или подключиться по коду. Сама сеть стартует
    // в игровой сцене автостартером — здесь только выбор и переход.
    public class MultiplayerScreen : MonoBehaviour
    {
        [SerializeField] ScreenManager screens = null;
        [SerializeField] MenuLoader loader = null;
        [SerializeField] TMP_InputField joinCodeInput = null;
        [SerializeField] TMP_Text statusText = null;
        [SerializeField] string gameSceneName = "Slice";

        public void OnHost()
        {
            BootMode.Next = BootMode.Mode.Host;
            loader.LoadScene(gameSceneName);
        }

        public void OnJoin()
        {
            string code = joinCodeInput != null ? joinCodeInput.text.Trim() : "";
            if (code.Length == 0)
            {
                if (statusText != null) statusText.text = "Введи код комнаты";
                return;
            }
            BootMode.Next = BootMode.Mode.Join;
            BootMode.JoinCode = code;
            loader.LoadScene(gameSceneName);
        }

        public void OnBack() => screens.Show("MainMenu");
    }
}
