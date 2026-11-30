using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Gorge.UI.Menu
{
    // Главное меню: ИГРАТЬ/МУЛЬТИПЛЕЕР/НАСТРОЙКИ/ВЫХОД. Текстовые кнопки
    // в стиле TLOU; строка описания меняется при наведении (EventTrigger
    // навешан билдером, сюда приходят готовые события).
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

        // Описания под пунктом — вызываются EventTrigger'ами наведения.
        public void DescribePlay() => SetDesc("Соло-вылазка");
        public void DescribeMultiplayer() => SetDesc("Дуо: создать или принять игру");
        public void DescribeSettings() => SetDesc("Звук, мышь, экран");
        public void DescribeQuit() => SetDesc("Покинуть ущелье");
        public void DescribeClear() => SetDesc("");

        void SetDesc(string s)
        {
            if (descriptionText != null) descriptionText.text = s;
        }
    }
}
