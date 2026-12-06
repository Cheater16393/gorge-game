using UnityEngine;
using TMPro;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Game over screen: outcome + run stats + restart/to-menu.
    // Shown from outside (whoever watches for game over calls Show).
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
                statsText.text = $"Days survived: {r.DaysSurvived}\nCreatures killed: {r.CreaturesKilled}";
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        bool _leaving;

        public void OnRestart() => Leave(gameSceneName);

        public void OnQuitToMenu() => Leave("MenuScene");

        void Leave(string scene)
        {
            if (_leaving) return;
            _leaving = true;
            RunStatsTracker.Current.Reset();
            StartCoroutine(SessionExit.Load(scene));
        }
    }
}
