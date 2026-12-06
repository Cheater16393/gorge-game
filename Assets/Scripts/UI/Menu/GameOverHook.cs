using UnityEngine;
using Gorge.Core;

namespace Gorge.UI.Menu
{
    // Self-sufficient hook: watches the loop phase and shows the end screen.
    // No manual binding — finds the runner itself.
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
            screen.Show("GAME OVER");
        }

        // UiGate is static: without a reset control would stay disabled
        // in the next scene.
        void OnDestroy()
        {
            if (_shown) UiGate.InputBlocked = false;
        }
    }
}
