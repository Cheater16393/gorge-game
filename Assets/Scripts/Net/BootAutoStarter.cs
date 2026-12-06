using UnityEngine;
using Gorge.UI.Menu;

namespace Gorge.Net
{
    // In Slice: if the main menu set BootMode — starts the network itself.
    // The scene menu (panel and its camera) is removed by MenuController; no
    // inspector references needed. Without BootMode the scene behaves as before.
    // On error the scene menu stays — one can start manually from it.
    public class BootAutoStarter : MonoBehaviour
    {
        async void Start()
        {
            // BootMode is not cleared: Restart expects the same mode, and every
            // entry from the main menu sets it anew.
            var mode = BootMode.Next;
            if (mode == BootMode.Mode.None) return;

            var bootstrap = FindAnyObjectByType<NetworkBootstrap>();
            var menu = FindAnyObjectByType<MenuController>();
            if (menu != null) menu.ShowConnecting("Connecting...");
            try
            {
                string hostCode = null;
                switch (mode)
                {
                    case BootMode.Mode.Solo:
                        bootstrap.Solo();
                        break;
                    case BootMode.Mode.Host:
                        hostCode = await bootstrap.HostRelay();
                        break;
                    case BootMode.Mode.Join:
                        await bootstrap.JoinRelay(BootMode.JoinCode);
                        break;
                }
                if (menu != null) menu.EnterGameStartedOutside(hostCode);
            }
            catch (System.Exception e)
            {
                if (menu != null) menu.ShowFailure("Network error: " + e.Message);
                Debug.LogError("[BootAutoStarter] " + e);
            }
        }
    }
}
