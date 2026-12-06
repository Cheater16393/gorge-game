namespace Gorge.Core
{
    // Whether an input-blocking UI overlay is open (pause, game over).
    // Static — read by the player controller from its own assembly,
    // written by screens from Assembly-CSharp.
    public static class UiGate
    {
        public static bool InputBlocked { get; set; }
    }
}
