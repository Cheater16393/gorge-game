namespace Gorge.Core
{
    // Открыт ли блокирующий ввод UI-оверлей (пауза, конец игры).
    // Static — читается контроллером игрока из своей сборки,
    // пишется экранами из Assembly-CSharp.
    public static class UiGate
    {
        public static bool InputBlocked { get; set; }
    }
}
