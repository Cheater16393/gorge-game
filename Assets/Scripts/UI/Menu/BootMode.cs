namespace Gorge.UI.Menu
{
    // Как стартовать сеть при загрузке игровой сцены. Выставляет меню,
    // читает автостартер в Slice. Static — переживает смену сцен нарочно.
    public static class BootMode
    {
        public enum Mode { None, Solo, Host, Join }
        public static Mode Next { get; set; } = Mode.None;
        public static string JoinCode { get; set; } = "";
        public static void Clear()
        {
            Next = Mode.None;
            JoinCode = "";
        }
    }
}
