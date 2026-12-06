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
    // Network entry point. Three paths (the UI calls the public methods):
    //   Solo()       — StartHost without Relay, a one-man session;
    //   HostRelay()  — allocation + join code, returns the code for the UI;
    //   JoinRelay()  — by a friend's code, StartClient.
    // A client disconnect = a failed run (one life — the session
    // does not survive the loss).
    public class NetworkBootstrap : MonoBehaviour
    {
        [SerializeField] GameLoopRunner runner = null;

        // Fog/menu may react to session type: false = solo, true = co-op.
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

        // Anonymous sign-in is needed for the Relay API.
        static async Task InitServices()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        static UnityTransport Transport() =>
            NetworkManager.Singleton.GetComponent<UnityTransport>();

        // Losing the partner ends the run (one life per session).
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
