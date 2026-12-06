namespace Gorge.Traps {

    public static class TrapPlacer
    {
        // Mine placement rules. distToPost and hasGround are computed by the Unity side
        // (distance and downward raycast in PlayerInteractor).
        public static bool TryPlace(float distToPost, bool hasGround, float minPostDist, bool insideFortress = false)
            => hasGround && distToPost >= minPostDist && !insideFortress;
    }
}
