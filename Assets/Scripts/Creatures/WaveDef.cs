using UnityEngine;

namespace Gorge.Creatures
{
    // ScriptableObject-контейнер расписания волны; в логику уходит Entries.
    [CreateAssetMenu(menuName = "Gorge/WaveDef")]
    public class WaveDef : ScriptableObject
    {
        [SerializeField] WaveEntry[] entries = { new(3, 10f) };

        public System.Collections.Generic.IReadOnlyList<WaveEntry> Entries => entries;
    }
}
