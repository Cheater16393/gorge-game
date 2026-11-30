using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Gorge.UI.Menu
{
    // Переход между сценами через затемнение. Живёт в MenuScene на полноэкранном
    // Image, при старте прозрачный. Load вызывает затемнение и грузит сцену.
    public class MenuLoader : MonoBehaviour
    {
        [SerializeField] Image fadeImage = null;
        [SerializeField] float fadeSeconds = 0.6f;

        public void LoadScene(string sceneName) => StartCoroutine(FadeAndLoad(sceneName));

        IEnumerator FadeAndLoad(string sceneName)
        {
            if (fadeImage != null)
            {
                fadeImage.gameObject.SetActive(true);
                for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
                {
                    var c = fadeImage.color;
                    c.a = t / fadeSeconds;
                    fadeImage.color = c;
                    yield return null;
                }
                var fin = fadeImage.color;
                fin.a = 1f;
                fadeImage.color = fin;
            }
            yield return SceneManager.LoadSceneAsync(sceneName);
        }
    }
}
