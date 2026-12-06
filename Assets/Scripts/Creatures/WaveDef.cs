using UnityEngine;

namespace Gorge.Creatures
{
    // ScriptableObject container of the wave schedule; Entries go into the logic.
    [CreateAssetMenu(menuName = "Gorge/WaveDef")]
    public class WaveDef : ScriptableObject
    {
        [SerializeField] WaveEntry[] entries = { new(3, 10f) };

        public System.Collections.Generic.IReadOnlyList<WaveEntry> Entries => entries;
    }
}
