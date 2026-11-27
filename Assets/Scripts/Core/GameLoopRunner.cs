using UnityEngine;

namespace Gorge.Core
{
    public class UnityClock : IClock
    {
        public float Now => Time.time;
    }

    // Вешается на сцену один раз. Создаёт GameLoop и GameEvents,
    // гоняет Tick из Update. Ссылку дают через инспектор или FindAnyObjectByType.
    public class GameLoopRunner : MonoBehaviour
    {
        [SerializeField] float prepSeconds = 60f;
        // Пауза на экране «утро» перед авто-стартом следующего дня;
        // 0 = цикл не крутится сам, BeginNextDay зовут извне.
        [SerializeField] float dayEndSeconds = 5f;

        public GameEvents Events { get; private set; } = null;
        public GameLoop Loop { get; private set; } = null;

        void Awake()
        {
            Time.timeScale = 1f; // после GameOver+перезагрузки сцены время заморожено
            Events = new GameEvents();
            Loop = new GameLoop(Events, new UnityClock(), prepSeconds);
            Events.PhaseChanged += p =>
            {
                if (p != GamePhase.GameOver) return;
                Time.timeScale = 0f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true; // иначе кнопку рестарта не нажать
            };
        }

        void Update()
        {
            Loop.Tick();
            if (dayEndSeconds > 0f && Loop.Phase == GamePhase.DayEnd
                && Loop.SecondsInPhase >= dayEndSeconds)
                Loop.BeginNextDay();
        }
    }
}
