using System;
using System.IO;
using UnityEngine;

namespace Gorge.Core
{
    // Настройки игры: чистый класс, персистентность JSON. Без MonoBehaviour —
    // применение к Unity делает SettingsApplier в Assembly-CSharp.
    [Serializable]
    public class GameSettings
    {
        public float volume = 0.8f;
        public float mouseSensitivity = 1f;
        public bool fullscreen = true;
        public int shadowQuality = 1; // 0 выкл/низко, 1 высоко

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
            catch (Exception) { /* битый файл — играем на дефолтах */ }
            return new GameSettings();
        }
    }
}
