using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Combat
{
    // Делает рейкаст от камеры и наносит Damage по IDamageable.
    // Хост/оффлайн: урон напрямую. Клиент: рейкаст локальный, урон —
    // ServerRpc по NetworkObjectId (кооп-доверие, валидация — фаза 5).
    // Ввод — только у владельца рига (IsOwner).
    public class WeaponShooter : NetworkBehaviour
    {
        [SerializeField] float damage = 25f;
        [SerializeField] int magazine = 5;
        [SerializeField] float range = 500f;
        // По кому урон наносится: слой тварей в сцене — иначе свой выстрел
        // ранит пост и игрока. Стены рейкаст всё равно останавливает.
        [SerializeField] LayerMask damageMask = ~0;
        [SerializeField] Camera cam = null;

        readonly NetworkVariable<int> _ammoNet = new();

        public HitscanWeapon Weapon { get; private set; } = null;
        public int Ammo => NetGuard.HostLike ? Weapon.Ammo : _ammoNet.Value;
        public int FreeSpace => NetGuard.HostLike ? Weapon.FreeSpace : magazine - _ammoNet.Value;

        // Для эффектов: Fired — выстрел (true = попал в IDamageable),
        // EmptyFire — клик при пустом магазине. Локальные на стреляющем.
        public event System.Action<bool> Fired;
        public event System.Action EmptyFire;

        // Ввод разрешён оффлайне/незаспавненному и у владельца рига.
        bool InputAllowed => NetworkManager.Singleton == null || !IsSpawned || IsOwner;

        void Awake()
        {
            Weapon = new HitscanWeapon(damage, magazine);
            Weapon.Reload(magazine); // старт с полным магазином
            if (cam == null) cam = Camera.main;
        }

        public override void OnNetworkSpawn()
        {
            // Клиент видит ammoNet — без инициализации у него 0 патронов.
            if (IsServer) _ammoNet.Value = Weapon.Ammo;
        }

        void Update()
        {
            if (!InputAllowed || UiGate.InputBlocked) return;
            if (Time.timeScale <= 0f) return; // GameOver — симуляция стоит
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return; // клик по UI (кнопка «Заново») — не выстрел

            // Патрон списывается ПЕРЕД выяснением попадания — промахи тоже стоят.
            if (Ammo <= 0)
            {
                EmptyFire?.Invoke();
                return;
            }
            if (NetGuard.HostLike)
            {
                Weapon.TryFire();
                if (NetworkManager.Singleton != null) _ammoNet.Value = Weapon.Ammo;
            }

            bool hitTarget = false;
            if (cam != null &&
                Physics.Raycast(cam.transform.position, cam.transform.forward, out RaycastHit hit, range) &&
                ((1 << hit.collider.gameObject.layer) & damageMask.value) != 0 &&
                hit.collider.TryGetComponent<IDamageable>(out var target))
            {
                hitTarget = true;
                if (NetGuard.HostLike) target.Damage(Weapon.Damage);
                else if (hit.collider.TryGetComponent<NetworkObject>(out var netObj))
                    FireHitServerRpc(netObj.NetworkObjectId);
                else
                    // damageable без NetworkObject — сети не виден, считаем промахом
                    FireMissServerRpc();
            }
            else if (!NetGuard.HostLike)
            {
                FireMissServerRpc();
            }
            Fired?.Invoke(hitTarget);
        }

        // Сервер списывает патрон и наносит урон своим значением damage.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void FireHitServerRpc(ulong targetNetId)
        {
            if (!Weapon.TryFire()) return;
            _ammoNet.Value = Weapon.Ammo;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetNetId, out var obj) &&
                obj.TryGetComponent<IDamageable>(out var target))
                target.Damage(Weapon.Damage);
        }

        // Промах: патрон тратится без урона.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void FireMissServerRpc()
        {
            if (Weapon.TryFire()) _ammoNet.Value = Weapon.Ammo;
        }

        // Для SupplyPickup-рестока: патроны приходят с сервера (ящик
        // обрабатывает PlayerInteractor), клиент только читает ammoNet.
        public void Reload(int amount)
        {
            if (!NetGuard.HostLike) return;
            Weapon.Reload(amount);
            if (NetworkManager.Singleton != null) _ammoNet.Value = Weapon.Ammo;
        }
    }
}
