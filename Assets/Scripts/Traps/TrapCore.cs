namespace Gorge.Traps {

    // Состояние мины: ставится → Arm → срабатывает один раз.
    // Коллайдер-триггер и урон по области — на стороне Unity (Trap).
    public class TrapCore
    {
        public bool Armed { get; private set; }
        public bool Triggered { get; private set; }

        public void Arm() => Armed = true;

        public bool TryTrigger()
        {
            if (!Armed || Triggered) return false;
            Triggered = true;
            return true;
        }
    }
}
