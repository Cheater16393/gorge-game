using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using Gorge.Combat;
using Gorge.Core;
using Gorge.Traps;

namespace Gorge.Player
{
    // E — pick up supplies; Q — place a mine.
    // Placement rules are the pure TrapPlacer (covered by tests);
    // here only the ground raycast and distance to the post.
    // Net: mine placement and crate pickup are ServerRpc to the host;
    // mines left — a NetworkVariable.
    public class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] Camera cam = null;
        [SerializeField] WeaponShooter weapon = null;
        [SerializeField] Trap trapPrefab = null;
        [SerializeField] Transform post = null;
        [SerializeField] float interactRange = 3f;
        [SerializeField] float placeRange = 5f;
        [SerializeField] float minPostDist = 2f;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] int minesPerDay = 2;
        [SerializeField] GameLoopRunner runner = null;

        readonly NetworkVariable<int> _minesNet = new();
        int _mines;

        public int MinesLeft => NetGuard.HostLike ? _mines : _minesNet.Value;
        bool InputAllowed => NetworkManager.Singleton == null || !IsSpawned || IsOwner;

        void Awake()
        {
            if (cam == null) cam = Camera.main;
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
            _mines = minesPerDay;
        }

        public override void OnNetworkSpawn()
        {
            // The client sees minesNet — without initialization it has 0 mines.
            if (IsServer) _minesNet.Value = _mines;
        }

        void Start()
        {
            runner.Events.PhaseChanged += p =>
            {
                if (p == GamePhase.Prep && NetGuard.HostLike)
                {
                    _mines = minesPerDay;
                    if (NetworkManager.Singleton != null) _minesNet.Value = _mines;
                }
            };
        }

        void Update()
        {
            if (!InputAllowed || UiGate.InputBlocked) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.eKey.wasPressedThisFrame) TryPickup();
            if (kb.qKey.wasPressedThisFrame) TryPlaceTrap();
        }

        // E: the door first (it outranks the crate and works with a full magazine),
        // otherwise crate pickup.
        void TryPickup()
        {
            if (cam == null) return;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward,
                    out RaycastHit hit, interactRange)) return;

            var door = hit.collider.GetComponentInParent<FortDoor>();
            if (door != null)
            {
                door.Interact();
                return;
            }

            int want = weapon.FreeSpace;
            if (want <= 0) return; // magazine full — leave the crate alone
            if (hit.collider.TryGetComponent<SupplyPickup>(out var supply))
            {
                if (NetGuard.HostLike) DoPickup(supply);
                else if (hit.collider.TryGetComponent<NetworkObject>(out var netObj))
                    PickupServerRpc(netObj.NetworkObjectId);
            }
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void PickupServerRpc(ulong crateNetId)
        {
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(crateNetId, out var obj) ||
                !obj.TryGetComponent<SupplyPickup>(out var supply)) return;
            DoPickup(supply);
        }

        void DoPickup(SupplyPickup supply)
        {
            int want = weapon.Weapon.FreeSpace;
            weapon.Reload(supply.TakeAmmo(want));
            if (supply.AmmoLeft == 0)
            {
                var netObj = supply.GetComponent<NetworkObject>();
                if (netObj != null && netObj.IsSpawned) netObj.Despawn();
                else Destroy(supply.gameObject);
            }
        }

        void TryPlaceTrap()
        {
            if (cam == null || trapPrefab == null || MinesLeft <= 0) return;
            ResolvePost(); // the prefab is shared — find own side's post by SideMarker
            if (post == null) return;
            if (!Physics.Raycast(cam.transform.position, cam.transform.forward,
                    out RaycastHit hit, placeRange)) return;

            if (NetGuard.HostLike) TryPlaceAt(hit.point);
            else PlaceTrapServerRpc(hit.point);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void PlaceTrapServerRpc(Vector3 point)
        {
            ResolvePost();
            if (post != null) TryPlaceAt(point);
        }

        // Own side's post: offline — the serialized reference; in network —
        // the SideMarker with role=Post and side=OwnerClientId.
        void ResolvePost()
        {
            if (post != null) return;
            var no = GetComponentInParent<NetworkObject>();
            int side = no != null ? (int)no.OwnerClientId : 0;
            foreach (var m in FindObjectsByType<SideMarker>(FindObjectsSortMode.None))
                if (m.Side == side && m.Role == SideRole.Post) { post = m.transform; return; }
        }

        void TryPlaceAt(Vector3 point)
        {
            if (MinesLeft <= 0) return;
            bool hasGround = Physics.Raycast(point + Vector3.up, Vector3.down,
                3f, groundMask);
            float distToPost = HitZones.DistanceTo(post, point, out _);
            var fort = post.GetComponent<Fortress>();
            bool inside = fort != null && fort.IsInside(point);

            if (!TrapPlacer.TryPlace(distToPost, hasGround, minPostDist, inside)) return;

            var trap = Instantiate(trapPrefab, point, Quaternion.identity);
            var netObj = trap.GetComponent<NetworkObject>();
            if (netObj != null && NetworkManager.Singleton != null) netObj.Spawn();
            _mines--;
            if (NetworkManager.Singleton != null) _minesNet.Value = _mines;
        }
    }
}
