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
    // Binds the HUD (Canvas assembled by Claude) to game state.
    // Any field may be left unbound — the binder simply skips it.
    // Texts are TMP_Text (TMP is built into uGUI in Unity 6).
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
        // Co-op: partner HP — his rig is the one with IsPlayerObject && !IsOwner.
        // HP replicates via netvar, no sync needed. In solo there is no rig —
        // the panel hides.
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
            ResolveLocalRig(); // the rig spawns at runtime — scene references do not hold
            if (phaseText != null) phaseText.text = PhaseName(runner.Phase);
            if (dayText != null) dayText.text = $"Day {runner.Day}";
            if (timerText != null)
                timerText.text = runner.Phase == GamePhase.Prep
                    ? $"Night in {runner.PrepTimeLeft:0}s"
                    : $"{runner.SecondsInPhase:0}s";
            if (postHpText != null && postHealth != null)
                postHpText.text = $"Fortress {postHealth.Current:0}/{postHealth.Max:0}";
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
                ammoText.text = $"Ammo {weapon.Ammo}";
            if (minesText != null && player != null)
                minesText.text = $"Mines {player.MinesLeft}";
            if (partnerHpText != null)
                partnerHpText.text = _partnerHealth != null
                    ? $"Partner HP {_partnerHealth.Current:0}" : "";
            if (gameOverPanel != null)
                gameOverPanel.SetActive(runner.Phase == GamePhase.GameOver);
        }

        // The rig is a network prefab spawning at runtime: scene fields do not
        // reference it. Find the LOCAL player (IsOwner) and pull the references.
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

        // The post of one's own side: SideMarker(Role=Post, Side=clientId).
        // In solo the scene binds postHealth manually — we never get here.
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
            GamePhase.Prep => "Preparation",
            GamePhase.Night => "Night",
            GamePhase.DayEnd => "Dawn",
            GamePhase.GameOver => "Game over",
            _ => p.ToString()
        };

        // The restart button on the GameOver panel. In a network session —
        // shut down the NetworkManager so the restart is clean (reconnect).
        public void Restart() => StartCoroutine(RestartRoutine());

        System.Collections.IEnumerator RestartRoutine()
        {
            Time.timeScale = 1f;
            // The old NM lives in DontDestroyOnLoad — Shutdown does not
            // destroy it; without Destroy the new scene gets a second NM
            // (the new one self-destructs on the duplicate Singleton).
            var nm = Unity.Netcode.NetworkManager.Singleton;
            if (nm != null)
            {
                nm.Shutdown();
                Destroy(nm.gameObject);
                yield return null; // let Destroy finish before the load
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
