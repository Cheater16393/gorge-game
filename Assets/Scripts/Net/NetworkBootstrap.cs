using System.Threading.Tasks;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Gorge.Core;

namespace Gorge.Net
{
    // Точка входа сети. Три пути (UI зовёт публичные методы):
    //   Solo()       — StartHost без Relay, сессия из одного;
    //   HostRelay()  — аллокация + join code, вернуть код для UI;
    //   JoinRelay()  — по коду друга, StartClient.
    // Дисконнект клиента = провал забега (одна жизнь — сессия
    // не переживает потерю).
    public class NetworkBootstrap : MonoBehaviour
    {
        [SerializeField] GameLoopRunner runner = null;

        // Туман/меню могут реагировать на тип сессии: false = соло, true = кооп.
        public static bool IsCoopSession { get; private set; }
        public static event System.Action<bool> SessionTypeKnown;

        void Awake()
        {
            if (runner == null) runner = FindAnyObjectByType<GameLoopRunner>();
        }

        public void Solo()
        {
            NetworkManager.Singleton.StartHost();
            HookDisconnect();
            IsCoopSession = false;
            SessionTypeKnown?.Invoke(false);
        }

        public async Task<string> HostRelay()
        {
            await InitServices();
            var alloc = await RelayService.Instance.CreateAllocationAsync(1);
            string code = await RelayService.Instance.GetJoinCodeAsync(alloc.AllocationId);
            Transport().SetRelayServerData(new RelayServerData(alloc, "dtls"));
            NetworkManager.Singleton.StartHost();
            HookDisconnect();
            IsCoopSession = true;
            SessionTypeKnown?.Invoke(true);
            return code;
        }

        public async Task JoinRelay(string joinCode)
        {
            await InitServices();
            var join = await RelayService.Instance.JoinAllocationAsync(joinCode.Trim());
            Transport().SetRelayServerData(new RelayServerData(join, "dtls"));
            NetworkManager.Singleton.StartClient();
            IsCoopSession = true;
            SessionTypeKnown?.Invoke(true);
        }

        // Анонимный sign-in нужен для Relay API.
        static async Task InitServices()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        static UnityTransport Transport() =>
            NetworkManager.Singleton.GetComponent<UnityTransport>();

        // Потеря напарника = конец забега (одна жизнь на сессию).
        void HookDisconnect()
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += _ =>
            {
                if (NetGuard.HostLike && runner.Phase != GamePhase.GameOver)
                    runner.NotifyPlayerDied();
            };
        }
    }
}
