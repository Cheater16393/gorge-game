using UnityEngine;
using UnityEngine.InputSystem;

namespace Gorge.Combat
{
    // Делает рейкаст от камеры и наносит Damage по IDamageable.
    // Расход патронов — в чистом HitscanWeapon. Ввод — Input System
    // напрямую (без .inputactions: Claude заменит на свой ассет в Task 7).
    public class WeaponShooter : MonoBehaviour
    {
        [SerializeField] float damage = 25f;
        [SerializeField] int magazine = 5;
        [SerializeField] float range = 500f;
        [SerializeField] Camera cam = null;

        public HitscanWeapon Weapon { get; private set; } = null;

        // Для эффектов: Fired — выстрел (true = попал в IDamageable),
        // EmptyFire — клик при пустом магазине.
        public event System.Action<bool> Fired;
        public event System.Action EmptyFire;

        void Awake()
        {
            Weapon = new HitscanWeapon(damage, magazine);
            Weapon.Reload(magazine); // старт с полным магазином
            if (cam == null) cam = Camera.main;
        }

        void Update()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (!Weapon.TryFire())
            {
                EmptyFire?.Invoke();
                return;
            }

            bool hitTarget = false;
            if (cam != null &&
                Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, range) &&
                hit.collider.TryGetComponent<IDamageable>(out var target))
            {
                target.Damage(Weapon.Damage);
                hitTarget = true;
            }
            Fired?.Invoke(hitTarget);
        }
    }
}
