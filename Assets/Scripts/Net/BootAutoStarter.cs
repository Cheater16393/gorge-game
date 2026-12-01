using UnityEngine;
using Gorge.UI.Menu;

namespace Gorge.Net
{
    // В Slice: если главное меню выставило BootMode — стартует сеть сам.
    // Меню сцены (панель и его камеру) убирает MenuController, ссылок в
    // инспекторе не нужно. Без BootMode сцена ведёт себя как раньше.
    // При ошибке меню сцены остаётся — из него можно начать вручную.
    public class BootAutoStarter : MonoBehaviour
    {
        async void Start()
        {
            // BootMode не очищаем: «Заново» ждёт тот же режим, а каждый
            // вход из главного меню выставляет его заново.
            var mode = BootMode.Next;
            if (mode == BootMode.Mode.None) return;

            var bootstrap = FindAnyObjectByType<NetworkBootstrap>();
            var menu = FindAnyObjectByType<MenuController>();
            if (menu != null) menu.ShowConnecting("Подключаюсь…");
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
                if (menu != null) menu.ShowFailure("Ошибка сети: " + e.Message);
                Debug.LogError("[BootAutoStarter] " + e);
            }
        }
    }
}
