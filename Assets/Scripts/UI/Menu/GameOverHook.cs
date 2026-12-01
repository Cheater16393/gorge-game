using UnityEngine;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Самодостаточный крюк: следит за фазой цикла и показывает экран конца.
    // Без ручного связывания — runner ищет сам.
    public class GameOverHook : MonoBehaviour
    {
        [SerializeField] GameOverScreen screen = null;
        bool _shown;

        void Update()
        {
            if (_shown) return;
            var runner = FindAnyObjectByType<GameLoopRunner>();
            if (runner == null || runner.Phase != GamePhase.GameOver) return;
            _shown = true;
            UiGate.InputBlocked = true;
            screen.Show("ИГРА ОКОНЧЕНА");
        }

        // UiGate статический: без сброса управление осталось бы выключенным
        // в следующей сцене.
        void OnDestroy()
        {
            if (_shown) UiGate.InputBlocked = false;
        }
    }
}
