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
        [SerializeField] TMP_Text doorHpText = null;
        [SerializeField] TMP_Text playerHpText = null;
        [SerializeField] TMP_Text ammoText = null;
        [SerializeField] TMP_Text minesText = null;
        // Кооп: HP напарника — его риг тот, где IsPlayerObject && !IsOwner.
        // HP реплицируется нетваром, синк не нужен. В соло рига нет —
        // панель прячется.
        [SerializeField] TMP_Text partnerHpText = null;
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
            ResolveLocalRig(); // риг спавнится в рантайме — ссылки сцены не держатся
            if (phaseText != null) phaseText.text = PhaseName(runner.Phase);
            if (dayText != null) dayText.text = $"День {runner.Day}";
            if (timerText != null)
                timerText.text = runner.Phase == GamePhase.Prep
                    ? $"Ночь через {runner.PrepTimeLeft:0}с"
                    : $"{runner.SecondsInPhase:0}с";
            if (postHpText != null && postHealth != null)
                postHpText.text = $"Крепость {postHealth.Current:0}/{postHealth.Max:0}";
            if (doorHpText != null)
            {
                var fort = postHealth != null ? postHealth.GetComponent<Gorge.Combat.Fortress>() : null;
                var door = fort != null ? fort.Door : null;
                doorHpText.text = door != null
                    ? Gorge.Combat.FortDoor.Label(door.IsBroken, door.IsOpen, door.Health.Current, door.Health.Max)
                    : "";
            }
            if (playerHpText != null && playerHealth != null)
                playerHpText.text = $"HP {playerHealth.Current:0}/{playerHealth.Max:0}";
            if (ammoText != null && weapon != null)
                ammoText.text = $"Патроны {weapon.Ammo}";
            if (minesText != null && player != null)
                minesText.text = $"Мины {player.MinesLeft}";
            if (partnerHpText != null)
                partnerHpText.text = _partnerHealth != null
                    ? $"Напарник HP {_partnerHealth.Current:0}" : "";
            if (gameOverPanel != null)
                gameOverPanel.SetActive(runner.Phase == GamePhase.GameOver);
        }

        // Риг — network-префаб, спавнится в рантайме: поля сцены на него
        // не ссылаются. Ищем ЛОКАЛЬНОГО игрока (IsOwner) и вынимаем ссылки.
        HealthBehaviour _partnerHealth = null;

        void ResolveLocalRig()
        {
            foreach (var no in Object.FindObjectsByType<Unity.Netcode.NetworkObject>(
                         FindObjectsSortMode.None))
            {
                if (!no.IsPlayerObject) continue;
                if (no.IsOwner)
                {
                    if (playerHealth == null)
                        playerHealth = no.GetComponentInChildren<HealthBehaviour>();
                    if (weapon == null)
                        weapon = no.GetComponentInChildren<WeaponShooter>();
                    if (player == null)
                        player = no.GetComponentInChildren<Player.PlayerInteractor>();
                    if (postHealth == null)
                        postHealth = FindPost((int)no.OwnerClientId);
                }
                else if (_partnerHealth == null)
                {
                    _partnerHealth = no.GetComponentInChildren<HealthBehaviour>();
                }
            }
        }

        // Пост своей стороны: SideMarker(Role=Post, Side=clientId).
        // В соло сцена связывает postHealth вручную — сюда не доходим.
        static HealthBehaviour FindPost(int side)
        {
            foreach (var m in Object.FindObjectsByType<SideMarker>(
                         FindObjectsSortMode.None))
                if (m.Role == SideRole.Post && m.Side == side)
                    return m.GetComponentInParent<HealthBehaviour>();
            return null;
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
        public void Restart() => StartCoroutine(RestartRoutine());

        System.Collections.IEnumerator RestartRoutine()
        {
            Time.timeScale = 1f;
            // Старый NM живёт в DontDestroyOnLoad — Shutdown его не
            // уничтожает; без Destroy новая сцена получит второй NM
            // (новый самоуничтожится при дублирующемся Singleton).
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null)
            {
                nm.Shutdown();
                Destroy(nm.gameObject);
                yield return null; // даём Destroy отработать до загрузки
            }
#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
#endif
        }
    }
}
