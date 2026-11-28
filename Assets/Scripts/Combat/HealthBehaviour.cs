using UnityEngine;
using Unity.Netcode;
using Gorge.Core;

namespace Gorge.Combat
{
    // Компонент-обёртка над чистым Health: даёт IDamageable на коллайдерах.
    // Сеть: урон применяет только хост (прямой вызов или ServerRpc с
    // клиентского рейкаста); Current/Dead — NetworkVariable, у клиента
    // Damaged/Died поднимаются из репликации — вспышки/звуки работают сами.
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
        // Для эффектов: аргумент — величина урона (0 не вызывает).
        // На клиенте вызывается из репликации hpNet (old-new).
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

        // Новый день: целиком и снова уязвимо. Только хост — клиенты
        // получат через NetworkVariable.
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
