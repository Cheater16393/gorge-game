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
        [SerializeField] TMP_Text minesText = null;
        [SerializeField] GameObject gameOverPanel = null;
        [SerializeField] GameLoopRunner runner = null;
        [SerializeField] HealthBehaviour postHealth = null;
        [SerializeField] HealthBehaviour playerHealth = null;
        [SerializeField] WeaponShooter weapon = null;
        [SerializeField] Player.PlayerInteractor player = null;

        void Awake()
        {
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
        }

        void Update()
        {
            if (phaseText != null) phaseText.text = PhaseName(runner.Phase);
            if (dayText != null) dayText.text = $"День {runner.Day}";
            if (timerText != null)
                timerText.text = runner.Phase == GamePhase.Prep
                    ? $"Ночь через {runner.PrepTimeLeft:0}с"
                    : $"{runner.SecondsInPhase:0}с";
            if (postHpText != null && postHealth != null)
                postHpText.text = $"Пост {postHealth.Current:0}/{postHealth.Max:0}";
            if (playerHpText != null && playerHealth != null)
                playerHpText.text = $"HP {playerHealth.Current:0}/{playerHealth.Max:0}";
            if (ammoText != null && weapon != null)
                ammoText.text = $"Патроны {weapon.Ammo}";
            if (minesText != null && player != null)
                minesText.text = $"Мины {player.MinesLeft}";
            if (gameOverPanel != null)
                gameOverPanel.SetActive(runner.Phase == GamePhase.GameOver);
        }

        static string PhaseName(GamePhase p) => p switch
        {
            GamePhase.Prep => "Подготовка",
            GamePhase.Night => "Ночь",
            GamePhase.DayEnd => "Рассвет",
            GamePhase.GameOver => "Игра окончена",
            _ => p.ToString()
        };

        // Кнопка «заново» на панели GameOver. В сетевой сессии —
        // гасим NetworkManager, чтобы рестарт был чистым (реконнект).
        public void Restart()
        {
            Time.timeScale = 1f;
            if (Unity.Netcode.NetworkManager.Singleton != null)
                Unity.Netcode.NetworkManager.Singleton.Shutdown();
#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
        }
    }
}
