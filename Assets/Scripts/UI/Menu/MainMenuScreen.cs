using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gorge.UI.Menu
{
    // Main menu: PLAY/MULTIPLAYER/SETTINGS/QUIT. Text buttons
    // in TLOU style; the description line changes on hover (EventTrigger
    // attached by the builder, ready-made events arrive here).
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] ScreenManager screens = null;
        [SerializeField] MenuLoader loader = null;
        [SerializeField] TMP_Text descriptionText = null;
        [SerializeField] string gameSceneName = "Slice";

        public void OnPlay()
        {
            BootMode.Next = BootMode.Mode.Solo;
            loader.LoadScene(gameSceneName);
        }

        public void OnMultiplayer() => screens.Show("Multiplayer");
        public void OnSettings() => screens.Show("Settings");
        public void OnQuit() => Application.Quit();

        // Descriptions under the item — invoked by hover EventTriggers.
        public void DescribePlay() => SetDesc("Solo outing");
        public void DescribeMultiplayer() => SetDesc("Duo: create or join a game");
        public void DescribeSettings() => SetDesc("Sound, mouse, screen");
        public void DescribeQuit() => SetDesc("Leave the gorge");
        public void DescribeClear() => SetDesc("");

        void SetDesc(string s)
        {
            if (descriptionText != null) descriptionText.text = s;
        }
    }
}
