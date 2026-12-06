using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Combat
{
    // Fortress door: a child object of the post, without its own NetworkObject.
    // The host decides state; the client asks via RPC. Visuals: leaf hidden
    // when broken, in open pose when open; navmesh obstacle = impassable.
    [RequireComponent(typeof(HealthBehaviour))]
    public sealed class FortDoor : NetworkBehaviour
    {
        [SerializeField] Transform leaf = null;
        [SerializeField] Vector3 openLocalPosition;
        [SerializeField] Vector3 openLocalEuler;
        [SerializeField] NavMeshObstacle obstacle = null;
        [SerializeField] Vector3 doorwayCenter;
        [SerializeField] Vector3 doorwaySize = new Vector3(2f, 3f, 1f);
        [SerializeField] Transform outsidePoint = null;

        readonly NetworkVariable<bool> _openNet = new();

        HealthBehaviour _health;
        Vector3 _closedLocalPos;
        Vector3 _closedLocalEuler;

        public HealthBehaviour Health => _health;
        public Transform OutsidePoint => outsidePoint;
        public bool IsOpen => NetGuard.HostLike ? _openHost : _openNet.Value;
        public bool IsBroken => _health != null && _health.Dead;
        public bool Passable => IsOpen || IsBroken;

        bool _openHost;

        void Awake()
        {
            _health = GetComponent<HealthBehaviour>();
            // Breaking changes visuals and navmesh at once, on the host too: the Update
            // below serves only the client.
            _health.Died += ApplyVisual;
            if (leaf != null)
            {
                _closedLocalPos = leaf.localPosition;
                _closedLocalEuler = leaf.localEulerAngles;
            }
        }

        // New day = an intact closed door. Subscribed in Start: Events
        // is created in GameLoopRunner.Awake and Awake order is not guaranteed.
        void Start()
        {
            var runner = FindAnyObjectByType<GameLoopRunner>();
            if (runner != null)
            {
                runner.Events.PhaseChanged += OnPhase;
                _runner = runner;
            }
        }

        void OnDisable()
        {
            if (_runner != null) _runner.Events.PhaseChanged -= OnPhase;
        }

        void OnPhase(GamePhase phase)
        {
            if (phase == GamePhase.Prep) ResetForNewDay();
        }

        GameLoopRunner _runner = null;

        public override void OnNetworkSpawn()
        {
            if (IsServer) _openNet.Value = _openHost;
            ApplyVisual();
        }

        // A broken door cannot be toggled; an open one cannot close while the doorway is occupied.
        public static bool CanToggle(bool broken, bool open, bool occupied)
        {
            if (broken) return false;
            if (open && occupied) return false;
            return true;
        }

        public void Interact()
        {
            if (NetGuard.HostLike) ToggleHost();
            else InteractServerRpc();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void InteractServerRpc() => ToggleHost();

        void ToggleHost()
        {
            if (!CanToggle(IsBroken, _openHost, DoorwayOccupied())) return;
            _openHost = !_openHost;
            if (NetworkManager.Singleton != null) _openNet.Value = _openHost;
            ApplyVisual();
        }

        // Doorway occupied by the living: a player (CharacterController) or a creature (NavMeshAgent).
        bool DoorwayOccupied()
        {
            Vector3 center = transform.TransformPoint(doorwayCenter);
            Vector3 half = doorwaySize * 0.5f;
            foreach (var c in Physics.OverlapBox(center, half, transform.rotation,
                         Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (c.GetComponentInParent<CharacterController>() != null) return true;
                if (c.GetComponentInParent<NavMeshAgent>() != null) return true;
            }
            return false;
        }

        // New day: door intact and closed — unless the doorway is occupied.
        public void ResetForNewDay()
        {
            if (!NetGuard.HostLike) return;
            _health.Restore();
            _openHost = DoorwayOccupied();
            if (NetworkManager.Singleton != null) _openNet.Value = _openHost;
            ApplyVisual();
        }

        void Update()
        {
            // The client visual follows replication; on the host — instant.
            if (!NetGuard.HostLike) ApplyVisual();
        }

        void ApplyVisual()
        {
            bool passable = Passable;
            if (leaf != null)
            {
                leaf.gameObject.SetActive(!IsBroken);
                bool open = IsOpen;
                leaf.localPosition = open ? openLocalPosition : _closedLocalPos;
                leaf.localEulerAngles = open ? openLocalEuler : _closedLocalEuler;
            }
            if (obstacle != null) obstacle.enabled = !passable;
        }

        public static string Label(bool broken, bool open, float current, float max)
        {
            if (broken) return "Door broken";
            if (open) return $"Door open {current:0}/{max:0}";
            return $"Door {current:0}/{max:0}";
        }
    }
}
