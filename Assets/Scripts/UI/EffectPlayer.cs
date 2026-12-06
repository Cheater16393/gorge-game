using UnityEngine;
using Gorge.Combat;

namespace Gorge.UI
{
    // Subscriber to effect events: plays clips and blinks flashObject.
    // All references optional — attach to whichever source is needed:
    // the player (weapon + playerHealth -> shot/empty/damage sound + red flash),
    // the post (postHealth -> post damage sound and flash).
    public class EffectPlayer : MonoBehaviour
    {
        [SerializeField] WeaponShooter weapon = null;
        [SerializeField] HealthBehaviour damagedSource = null;
        [SerializeField] AudioSource audioSource = null;
        [SerializeField] AudioClip shotClip = null;
        [SerializeField] AudioClip hitClip = null;
        [SerializeField] AudioClip emptyClip = null;
        [SerializeField] AudioClip damagedClip = null;
        [SerializeField] GameObject flashObject = null;
        [SerializeField] float flashSeconds = 0.12f;
        // The rig is a network prefab spawning at runtime: serialized references
        // to it do not survive. When enabled the component finds the local
        // player (IsOwner) itself and subscribes to his weapon/health.
        [SerializeField] bool bindLocalPlayer = false;

        float _flashUntil;
        Unity.Netcode.NetworkObject _netObj;

        // The gate applies only to PLAYERS: on someone else's rig replica no
        // flashes play — otherwise their damage would redden your screen. World
        // objects (the post etc.) — non-player NetworkObjects — are heard by all.
        bool Mine => _netObj == null || !_netObj.IsSpawned
                     || !_netObj.IsPlayerObject || _netObj.IsOwner;

        void Awake()
        {
            _netObj = GetComponentInParent<Unity.Netcode.NetworkObject>();
        }

        void Start()
        {
            Bind();
        }

        void Bind()
        {
            if (weapon != null)
            {
                weapon.Fired += OnFired;
                weapon.EmptyFire += OnEmpty;
            }
            if (damagedSource != null) damagedSource.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (weapon != null)
            {
                weapon.Fired -= OnFired;
                weapon.EmptyFire -= OnEmpty;
            }
            if (damagedSource != null) damagedSource.Damaged -= OnDamaged;
        }

        void Update()
        {
            ResolveLocalPlayer();
            // unscaledTime: on GameOver timeScale=0, the flash must still fade.
            if (flashObject != null && flashObject.activeSelf && Time.unscaledTime >= _flashUntil)
                flashObject.SetActive(false);
        }

        void ResolveLocalPlayer()
        {
            if (!bindLocalPlayer || (weapon != null && damagedSource != null)) return;
            foreach (var no in FindObjectsByType<Unity.Netcode.NetworkObject>(
                         FindObjectsSortMode.None))
                if (no.IsPlayerObject && no.IsOwner)
                {
                    if (weapon == null) weapon = no.GetComponentInChildren<WeaponShooter>();
                    if (damagedSource == null)
                        damagedSource = no.GetComponentInChildren<HealthBehaviour>();
                    Bind();
                    return;
                }
        }

        void OnFired(bool hit)
        {
            if (!Mine) return;
            Play(shotClip);
            if (hit) Play(hitClip);
        }

        void OnEmpty() { if (Mine) Play(emptyClip); }

        void OnDamaged(float dmg)
        {
            if (!Mine) return;
            Play(damagedClip);
            if (flashObject != null)
            {
                flashObject.SetActive(true);
                _flashUntil = Time.unscaledTime + flashSeconds;
            }
        }

        void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }
    }
}
