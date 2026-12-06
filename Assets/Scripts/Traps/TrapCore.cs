namespace Gorge.Traps {

    // Mine state: placed -> Arm -> triggers once.
    // Trigger collider and area damage — on the Unity side (Trap).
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
