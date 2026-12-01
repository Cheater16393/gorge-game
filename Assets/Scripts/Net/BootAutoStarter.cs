using UnityEngine;
using Gorge.UI.Menu;

namespace Gorge.Net
{
    // В Slice: если меню выставило BootMode — стартует сеть сам и прячет
    // старое внутрисценовое меню. Без BootMode сцена ведёт себя как раньше
    // (запуск напрямую из редактора — меню на месте).
    public class BootAutoStarter : MonoBehaviour
    {
        [SerializeField] NetworkBootstrap bootstrap = null;
        [SerializeField] GameObject legacyMenuPanel = null;
        [SerializeField] TMPro.TMP_Text statusText = null;

        async void Start()
        {
            if (BootMode.Next == BootMode.Mode.None) return;
            var mode = BootMode.Next;
            string code = BootMode.JoinCode;
            // Не очищаем: «Заново» перезагружает сцену и ждёт тот же режим.
            // Протечки нет — каждый вход из меню выставляет режим заново.
            if (legacyMenuPanel != null) legacyMenuPanel.SetActive(false);
            if (bootstrap == null) bootstrap = FindAnyObjectByType<NetworkBootstrap>();
            try
            {
                switch (mode)
                {
                    case BootMode.Mode.Solo:
                        bootstrap.Solo();
                        break;
                    case BootMode.Mode.Host:
                        string joinCode = await bootstrap.HostRelay();
                        if (statusText != null) statusText.text = $"Код: {joinCode}";
                        break;
                    case BootMode.Mode.Join:
                        await bootstrap.JoinRelay(code);
                        break;
                }
            }
            catch (System.Exception e)
            {
                if (statusText != null) statusText.text = "Ошибка сети: " + e.Message;
                Debug.LogError("[BootAutoStarter] " + e);
            }
        }
    }
}
