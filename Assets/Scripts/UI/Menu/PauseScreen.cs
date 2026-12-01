using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Пауза — оверлей: игра НЕ останавливается (кооп). Esc открывает/закрывает.
    // Пока открыта: курсор свободен, ввод игрока гасится через UiGate.
    public class PauseScreen : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        [SerializeField] GameObject panel = null;
        [SerializeField] GameObject settingsPanel = null;

        GameLoopRunner _runner;
        bool _leaving;

        void Start()
        {
            SettingsApplier.Ensure(); // запуск прямо из Slice: меню не было
            // Только прячем: курсор не трогаем — до старта сессии он нужен
            // старому внутрисценовому меню.
            Hide();
        }

        void Update()
        {
            // Конец игры забирает экран; курсор и ввод теперь его.
            if (IsOpen && IsGameOver()) { Hide(); return; }

            // Настройки занимают экран: список паузы под ними не рисуем.
            if (IsOpen && panel != null && settingsPanel != null)
                panel.SetActive(!settingsPanel.activeSelf);

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame
                && !_leaving && InSession() && !IsGameOver())
                SetOpen(!IsOpen);
        }

        public void SetOpen(bool open)
        {
            if (!open) SaveShownSettings();
            IsOpen = open;
            if (panel != null) panel.SetActive(open);
            if (!open && settingsPanel != null) settingsPanel.SetActive(false);
            UiGate.InputBlocked = open;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }

        public void OnResume() => SetOpen(false);

        public void OnSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void OnQuitToMenu()
        {
            if (_leaving) return;
            _leaving = true;
            SetOpen(false);
            StartCoroutine(SessionExit.Load("MenuScene"));
        }

        void OnDestroy()
        {
            if (!IsOpen) return;
            IsOpen = false;
            UiGate.InputBlocked = false;
        }

        void Hide()
        {
            SaveShownSettings();
            IsOpen = false;
            if (panel != null) panel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        // Esc поверх настроек не должен терять изменения.
        void SaveShownSettings()
        {
            if (settingsPanel != null && settingsPanel.activeSelf && SettingsApplier.Instance != null)
                SettingsApplier.Instance.Save();
        }

        static bool InSession()
        {
            var nm = NetworkManager.Singleton;
            return nm == null || nm.IsListening;
        }

        bool IsGameOver()
        {
            if (_runner == null) _runner = FindAnyObjectByType<GameLoopRunner>();
            return _runner != null && _runner.Loop != null && _runner.Phase == GamePhase.GameOver;
        }
    }
}
