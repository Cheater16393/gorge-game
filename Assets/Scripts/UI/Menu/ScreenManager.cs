using UnityEngine;

namespace Gorge.UI.Menu
{
    // Один активный экран-панель за раз. Панели — прямые дети этого объекта,
    // регистрируются по имени GameObject. Стека нет — возвраты явные кнопками «назад».
    public class ScreenManager : MonoBehaviour
    {
        [SerializeField] string initialScreen = "MainMenu";

        void Start() => Show(initialScreen);

        public void Show(string screenName)
        {
            foreach (Transform child in transform)
                child.gameObject.SetActive(child.name == screenName);
        }
    }
}
