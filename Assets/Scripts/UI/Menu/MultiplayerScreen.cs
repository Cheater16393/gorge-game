using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gorge.UI.Menu
{
    // Duo: create a game or join by code. The network itself starts
    // in the game scene via the auto-starter — here only the choice and transition.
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
                if (statusText != null) statusText.text = "Enter the room code";
                return;
            }
            BootMode.Next = BootMode.Mode.Join;
            BootMode.JoinCode = code;
            loader.LoadScene(gameSceneName);
        }

        public void OnBack() => screens.Show("MainMenu");
    }
}
