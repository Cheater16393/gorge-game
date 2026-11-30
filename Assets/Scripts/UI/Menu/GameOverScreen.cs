using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Экран конца игры: исход + статистика забега + заново/в меню.
    // Показывается извне (кто следит за концом игры — тот и зовёт Show).
    public class GameOverScreen : MonoBehaviour
    {
        [SerializeField] GameObject panel = null;
        [SerializeField] TMP_Text outcomeText = null;
        [SerializeField] TMP_Text statsText = null;
        [SerializeField] string gameSceneName = "Slice";

        public void Show(string outcome)
        {
            if (panel != null) panel.SetActive(true);
            if (outcomeText != null) outcomeText.text = outcome;
            if (statsText != null)
            {
                var r = RunStatsTracker.Current;
                statsText.text = $"Продержались дней: {r.DaysSurvived}\nТварей уничтожено: {r.CreaturesKilled}";
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void OnRestart()
        {
            RunStatsTracker.Current.Reset();
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
            SceneManager.LoadScene(gameSceneName);
        }

        public void OnQuitToMenu()
        {
            RunStatsTracker.Current.Reset();
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null && nm.IsListening) nm.Shutdown();
            SceneManager.LoadScene("MenuScene");
        }
    }
}
