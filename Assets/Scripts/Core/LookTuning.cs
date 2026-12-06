namespace Gorge.Core
{
    // Sensitivity multiplier from player settings. Static, like UiGate:
    // written by SettingsApplier (Assembly-CSharp), read by the player controller.
    public static class LookTuning
    {
        public static float Sensitivity { get; set; } = 1f;
    }
}
