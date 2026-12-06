using UnityEngine;

namespace Gorge.UI.Menu
{
    // One active screen-panel at a time. Panels are direct children of this
    // object, registered by GameObject name. No stack — returns are explicit back buttons.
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
