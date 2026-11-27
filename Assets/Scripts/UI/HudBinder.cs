using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Gorge.Combat;
using Gorge.Core;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Gorge.UI
{
    // Связывает HUD (Canvas собирает Claude) с состоянием игры.
    // Любое поле можно не связывать — биндер его просто пропустит.
    // Тексты — TMP_Text (TMP встроен в uGUI в Unity 6).
    public class HudBinder : MonoBehaviour
    {
        [SerializeField] TMP_Text phaseText = null;
        [SerializeField] TMP_Text dayText = null;
        [SerializeField] TMP_Text timerText = null;
        [SerializeField] TMP_Text postHpText = null;
        [SerializeField] TMP_Text playerHpText = null;
        [SerializeField] TMP_Text ammoText = null;
        [SerializeField] GameObject gameOverPanel = null;
        [SerializeField] GameLoopRunner runner = null;
        [SerializeField] HealthBehaviour postHealth = null;
        [SerializeField] HealthBehaviour playerHealth = null;
        [SerializeField] WeaponShooter weapon = null;

        void Awake()
        {
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
        }

        void Update()
        {
            var loop = runner.Loop;
            if (phaseText != null) phaseText.text = loop.Phase.ToString();
            if (dayText != null) dayText.text = $"День {loop.Day}";
            if (timerText != null)
                timerText.text = loop.Phase == GamePhase.Prep
                    ? $"Ночь через {loop.PrepTimeLeft:0}с"
                    : $"{loop.SecondsInPhase:0}с";
            if (postHpText != null && postHealth != null)
                postHpText.text = $"Пост {postHealth.Inner.Current:0}/{postHealth.Inner.Max:0}";
            if (playerHpText != null && playerHealth != null)
                playerHpText.text = $"HP {playerHealth.Inner.Current:0}/{playerHealth.Inner.Max:0}";
            if (ammoText != null && weapon != null)
                ammoText.text = $"Патроны {weapon.Weapon.Ammo}";
            if (gameOverPanel != null)
                gameOverPanel.SetActive(loop.Phase == GamePhase.GameOver);
        }

        // Кнопка «заново» на панели GameOver.
        public void Restart()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
        }
    }
}
