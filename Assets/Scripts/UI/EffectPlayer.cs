using UnityEngine;
using Gorge.Combat;

namespace Gorge.UI
{
    // Подписчик на события эффектов: играет клипы и мигает flashObject.
    // Все ссылки опциональны — вешай на источник, который нужен:
    // на игрока (weapon + playerHealth → звук выстрела/пустого/урон + красная вспышка),
    // на пост (postHealth → звук и вспышка урона посту).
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
        // Риг — network-префаб, спавнится в рантайме: сериализованные
        // ссылки на него не живут. Включаем — и компонент сам найдёт
        // локального игрока (IsOwner) и подпишется на его weapon/health.
        [SerializeField] bool bindLocalPlayer = false;

        float _flashUntil;
        Unity.Netcode.NetworkObject _netObj;

        // Гейт только для ИГРОКОВ: на реплике чужого рига вспышки не
        // играем — иначе чужой урон покрасит ваш экран. Объекты мира
        // (пост и пр.) — не-игроковые NetworkObject — слышны всем.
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
            // unscaledTime: на GameOver timeScale=0, вспышка должна гаснуть.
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
