using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Combat
{
    // Дверь крепости: дочерний объект поста, без своего NetworkObject.
    // Состояние решает хост; клиент просит через RPC. Вид: створка скрыта
    // при взломе, в позе open при открытой; препятствие навмеша = непроходима.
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
            // Взлом меняет вид и навмеш сразу, на хосте тоже: Update ниже
            // обслуживает только клиента.
            _health.Died += ApplyVisual;
            if (leaf != null)
            {
                _closedLocalPos = leaf.localPosition;
                _closedLocalEuler = leaf.localEulerAngles;
            }
        }

        // Новый день = целая закрытая дверь. Подписка в Start: Events
        // создаётся в GameLoopRunner.Awake, порядок Awake не гарантирован.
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

        // Сломанную нельзя; открытую с занятым проёмом закрыть нельзя.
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

        // Проём занят живым: игроком (CharacterController) или тварью (NavMeshAgent).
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

        // Новый день: дверь цела, закрыта — если только проём не занят.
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
            // Визуал клиента следует за репликацией; на хосте — мгновенно.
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
            if (broken) return "Дверь выломана";
            if (open) return $"Дверь открыта {current:0}/{max:0}";
            return $"Дверь {current:0}/{max:0}";
        }
    }
}
