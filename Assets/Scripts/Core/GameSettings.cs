using System;
using System.IO;
using UnityEngine;

namespace Gorge.Core
{
    // Game settings: pure class, JSON persistence. No MonoBehaviour —
    // application to Unity is done by SettingsApplier in Assembly-CSharp.
    [Serializable]
    public class GameSettings
    {
        public float volume = 0.8f;
        public float mouseSensitivity = 1f;
        public bool fullscreen = true;
        public int shadowQuality = 1; // 0 off/low, 1 high

        public static string PathOf(string dir) => Path.Combine(dir, "settings.json");

        public void SaveTo(string dir)
        {
            File.WriteAllText(PathOf(dir), JsonUtility.ToJson(this));
        }

        public static GameSettings LoadFrom(string dir)
        {
            try
            {
                string p = PathOf(dir);
                if (File.Exists(p))
                {
                    var s = JsonUtility.FromJson<GameSettings>(File.ReadAllText(p));
                    if (s != null) return s;
                }
            }
            catch (Exception) { /* corrupt file — play on defaults */ }
            return new GameSettings();
        }
    }
}
