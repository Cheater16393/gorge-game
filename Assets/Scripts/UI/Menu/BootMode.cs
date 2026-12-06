namespace Gorge.UI.Menu
{
    // How to start the network when the game scene loads. Set by the menu,
    // read by the auto-starter in Slice. Static — survives scene change on purpose.
    public static class BootMode
    {
        public enum Mode { None, Solo, Host, Join }
        public static Mode Next { get; set; } = Mode.None;
        public static string JoinCode { get; set; } = "";
    }
}
