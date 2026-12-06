using UnityEngine;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Combat
{
    // Component wrapper over the pure Health: exposes IDamageable on colliders.
    // Net: damage applies only on the host (direct call or ServerRpc from a
    // client raycast); Current/Dead are NetworkVariables, on the client
    // Damaged/Died rise from replication — flashes/sounds work by themselves.
    public class HealthBehaviour : NetworkBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 100f;

        readonly NetworkVariable<float> _hpNet = new();
        readonly NetworkVariable<bool> _deadNet = new();

        public Health Inner { get; private set; } = null;
        public float Max => Inner.Max;
        public float Current => NetGuard.HostLike ? Inner.Current : _hpNet.Value;
        public bool Dead => NetGuard.HostLike ? Inner.Dead : _deadNet.Value;
        public event System.Action Died;
        // For effects: the argument is the damage amount (0 does not fire).
        // On the client invoked from hpNet replication (old-new).
        public event System.Action<float> Damaged;

        void Awake()
        {
            Inner = new Health(maxHealth);
            Inner.Died += () => Died?.Invoke();
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                _hpNet.Value = Inner.Current;
                _deadNet.Value = Inner.Dead;
                return;
            }
            _hpNet.OnValueChanged += (oldV, newV) =>
            {
                if (newV < oldV) Damaged?.Invoke(oldV - newV);
            };
            _deadNet.OnValueChanged += (_, dead) =>
            {
                if (dead) Died?.Invoke();
            };
        }

        // New day: fully healed and vulnerable again. Host only — clients
        // receive it through the NetworkVariable.
        public void Restore()
        {
            if (!NetGuard.HostLike) return;
            Inner.Restore();
            if (NetworkManager.Singleton != null)
            {
                _hpNet.Value = Inner.Current;
                _deadNet.Value = Inner.Dead;
            }
        }

        public void Damage(float amount)
        {
            if (NetGuard.HostLike) ApplyDamage(amount);
            else DamageServerRpc(amount);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        void DamageServerRpc(float amount) => ApplyDamage(amount);

        void ApplyDamage(float amount)
        {
            if (Inner.Dead || amount <= 0f) return;
            Inner.Damage(amount);
            Damaged?.Invoke(amount);
            if (NetworkManager.Singleton != null)
            {
                _hpNet.Value = Inner.Current;
                _deadNet.Value = Inner.Dead;
            }
        }
    }
}
