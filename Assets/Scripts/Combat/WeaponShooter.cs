using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Combat
{
    // Raycasts from the camera and applies Damage to IDamageable.
    // Host/offline: damage directly. Client: raycast is local, damage goes
    // by ServerRpc with NetworkObjectId (co-op trust; validation is phase 5).
    // Input only on the rig owner (IsOwner).
    public class WeaponShooter : NetworkBehaviour
    {
        [SerializeField] float damage = 25f;
        [SerializeField] int magazine = 5;
        [SerializeField] float range = 500f;
        // What the damage applies to: the creature layer in the scene — otherwise
        // one's own shot wounds the post and the player. Walls stop the raycast anyway.
        [SerializeField] LayerMask damageMask = ~0;
        [SerializeField] Camera cam = null;

        readonly NetworkVariable<int> _ammoNet = new();

        public HitscanWeapon Weapon { get; private set; } = null;
        public int Ammo => NetGuard.HostLike ? Weapon.Ammo : _ammoNet.Value;
        public int FreeSpace => NetGuard.HostLike ? Weapon.FreeSpace : magazine - _ammoNet.Value;

        // For effects: Fired — a shot (true = hit an IDamageable),
        // EmptyFire — a click on an empty magazine. Local on the shooter.
        public event System.Action<bool> Fired;
        public event System.Action EmptyFire;

        // Input allowed offline/unspawned and on the rig owner.
        bool InputAllowed => NetworkManager.Singleton == null || !IsSpawned || IsOwner;

        void Awake()
        {
            Weapon = new HitscanWeapon(damage, magazine);
            Weapon.Reload(magazine); // start with a full magazine
            if (cam == null) cam = Camera.main;
        }

        public override void OnNetworkSpawn()
        {
            // The client sees ammoNet — without initialization it has 0 rounds.
            if (IsServer) _ammoNet.Value = Weapon.Ammo;
        }

        void Update()
        {
            if (!InputAllowed || UiGate.InputBlocked) return;
            if (Time.timeScale <= 0f) return; // GameOver — simulation halted
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return; // a UI click (the Restart button) — not a shot

            // The round is spent BEFORE the hit is resolved — misses cost too.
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
                    // a damageable without NetworkObject is invisible to the net — count as a miss
                    FireMissServerRpc();
            }
            else if (!NetGuard.HostLike)
            {
                FireMissServerRpc();
            }
            Fired?.Invoke(hitTarget);
        }

        // The server spends the round and applies damage with its own damage value.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void FireHitServerRpc(ulong targetNetId)
        {
            if (!Weapon.TryFire()) return;
            _ammoNet.Value = Weapon.Ammo;
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(targetNetId, out var obj) &&
                obj.TryGetComponent<IDamageable>(out var target))
                target.Damage(Weapon.Damage);
        }

        // Miss: the round is spent without damage.
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void FireMissServerRpc()
        {
            if (Weapon.TryFire()) _ammoNet.Value = Weapon.Ammo;
        }

        // For SupplyPickup restock: rounds arrive from the server (the crate
        // is handled by PlayerInteractor); the client only reads ammoNet.
        public void Reload(int amount)
        {
            if (!NetGuard.HostLike) return;
            Weapon.Reload(amount);
            if (NetworkManager.Singleton != null) _ammoNet.Value = Weapon.Ammo;
        }
    }
}
