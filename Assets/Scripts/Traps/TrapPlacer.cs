namespace Gorge.Traps {

    public static class TrapPlacer
    {
        // Правила установки мины. distToPost и hasGround считает Unity-сторона
        // (расстояние и raycast вниз из PlayerInteractor).
        public static bool TryPlace(float distToPost, bool hasGround, float minPostDist, bool insideFortress = false)
            => hasGround && distToPost >= minPostDist && !insideFortress;
    }
}
