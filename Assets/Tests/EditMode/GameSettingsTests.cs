using NUnit.Framework;
using Gorge.Core;
using System.IO;

namespace Gorge.Tests
{
    public class GameSettingsTests
    {
        string _dir;

        [SetUp] public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "gorge_settings_test");
            Directory.CreateDirectory(_dir);
            var f = GameSettings.PathOf(_dir);
            if (File.Exists(f)) File.Delete(f);
        }

        [Test] public void SaveLoad_RoundTrip_KeepsAllFields()
        {
            var s = new GameSettings { volume = 0.3f, mouseSensitivity = 2.5f, fullscreen = false, shadowQuality = 0 };
            s.SaveTo(_dir);
            var back = GameSettings.LoadFrom(_dir);
            Assert.AreEqual(0.3f, back.volume, 0.001f);
            Assert.AreEqual(2.5f, back.mouseSensitivity, 0.001f);
            Assert.IsFalse(back.fullscreen);
            Assert.AreEqual(0, back.shadowQuality);
        }

        [Test] public void Load_NoFile_GivesDefaults()
        {
            var s = GameSettings.LoadFrom(_dir);
            Assert.AreEqual(0.8f, s.volume, 0.001f);
            Assert.AreEqual(1f, s.mouseSensitivity, 0.001f);
            Assert.IsTrue(s.fullscreen);
            Assert.AreEqual(1, s.shadowQuality);
        }

        [Test] public void Load_CorruptFile_GivesDefaults()
        {
            File.WriteAllText(GameSettings.PathOf(_dir), "{not json");
            var s = GameSettings.LoadFrom(_dir);
            Assert.AreEqual(0.8f, s.volume, 0.001f);
        }
    }
}
