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

        float _flashUntil;

        void Start()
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
            // unscaledTime: на GameOver timeScale=0, вспышка должна гаснуть.
            if (flashObject != null && flashObject.activeSelf && Time.unscaledTime >= _flashUntil)
                flashObject.SetActive(false);
        }

        void OnFired(bool hit)
        {
            Play(shotClip);
            if (hit) Play(hitClip);
        }

        void OnEmpty() => Play(emptyClip);

        void OnDamaged(float dmg)
        {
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
