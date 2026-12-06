namespace Gorge.Creatures
{
    public enum CreatureRole { Wall, Heart, Hunter }
    public enum CreatureGoal { Walls, Door, Heart, Player }

    public struct Situation
    {
        public bool creatureInside, passable, hasPlayer, playerInside;
        public bool brokeIn; // the creature has already been inside
        public bool hadGoal; // goal assigned (not the first frame)
        public CreatureGoal goal; // previous frame's goal — for hysteresis
        public float toWalls, toDoor, toHeart, toPlayer;
    }

    // Roles and target selection — a pure function, covered by tests.
    public static class CreatureTactics
    {
        // Within a wave five: 2nd goes for the heart, 4th is the hunter, the rest take walls.
        public static CreatureRole RoleFor(int spawnIndex)
        {
            switch (spawnIndex % 5)
            {
                case 1: return CreatureRole.Heart;
                case 3: return CreatureRole.Hunter;
                default: return CreatureRole.Wall;
            }
        }

        // The player is reachable if he exists and (is on the same side as the creature, or the passage is open).
        static bool Reachable(Situation s)
            => s.hasPlayer && (s.creatureInside == s.playerInside || s.passable);

        public static CreatureGoal Choose(CreatureRole role, Situation s)
        {
            bool reach = Reachable(s);
            // A hunter that has been inside chases a reachable player however far,
            // even beyond the threshold. Otherwise it walks out the door, picks the
            // nearer heart there, comes back — and dithers in the doorway.
            bool onTheHunt = role == CreatureRole.Hunter && (s.creatureInside || s.brokeIn);
            if (onTheHunt && reach) return CreatureGoal.Player;
            if (s.creatureInside)
            {
                if (role != CreatureRole.Hunter && reach && s.toPlayer < s.toHeart)
                    return CreatureGoal.Player;
                return CreatureGoal.Heart;
            }
            // Outside.
            CreatureGoal own;
            if (role == CreatureRole.Wall) own = CreatureGoal.Walls;
            else own = s.passable ? CreatureGoal.Heart : CreatureGoal.Door;
            if (reach)
            {
                float ownDist = own == CreatureGoal.Walls ? s.toWalls
                    : own == CreatureGoal.Door ? s.toDoor : s.toHeart;
                // Hysteresis: switch to the player only when he is clearly closer (x0.7),
                // drop him only when the creature's own target is clearly closer (x0.7).
                // Without the dead zone a creature at the wall flips target every frame —
                // the player behind the wall is 'close', but the path to him through the door
                // is long, the goals swap — run/freeze oscillation.
                if (s.hadGoal && s.goal == CreatureGoal.Player)
                {
                    if (s.toPlayer <= ownDist / 0.7f) return CreatureGoal.Player;
                }
                else if (s.toPlayer < ownDist * 0.7f) return CreatureGoal.Player;
            }
            return own;
        }

        // Stopping to strike — with distance hysteresis and a mandatory clear
        // line. Without the shot check the creature stood at a solid wall forever:
        // could not hit (blocked), could not walk (isStopped).
        public static bool Engaged(bool was, float dist, float range, bool hasTarget, bool clearShot)
        {
            if (!hasTarget) return false;
            if (!was) return dist <= range && clearShot;
            if (dist > range + 0.4f || !clearShot) return false;
            return true;
        }
    }
}
