namespace Gorge.Core
{
    // Множитель чувствительности из настроек игрока. Static, как UiGate:
    // пишет SettingsApplier (Assembly-CSharp), читает контроллер игрока.
    public static class LookTuning
    {
        public static float Sensitivity { get; set; } = 1f;
    }
}
