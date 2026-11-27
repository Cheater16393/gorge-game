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

        public GameEvents Events { get; private set; } = null!;
        public GameLoop Loop { get; private set; } = null!;

        void Awake()
        {
            Events = new GameEvents();
            Loop = new GameLoop(Events, new UnityClock(), prepSeconds);
        }

        void Update() => Loop.Tick();
    }
}
