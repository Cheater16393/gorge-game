namespace Gorge.Creatures
{
    public enum CreatureRole { Wall, Heart, Hunter }
    public enum CreatureGoal { Walls, Door, Heart, Player }

    public struct Situation
    {
        public bool creatureInside, passable, hasPlayer, playerInside;
        public float toWalls, toDoor, toHeart, toPlayer;
    }

    // Роли и выбор цели — чистая функция, покрыта тестами.
    public static class CreatureTactics
    {
        // В пятёрке волны: 2-я — к сердцу, 4-я — охотник, остальные — стены.
        public static CreatureRole RoleFor(int spawnIndex)
        {
            switch (spawnIndex % 5)
            {
                case 1: return CreatureRole.Heart;
                case 3: return CreatureRole.Hunter;
                default: return CreatureRole.Wall;
            }
        }

        // Игрок достижим, если он есть и (по ту же сторону, что тварь, или проход открыт).
        static bool Reachable(Situation s)
            => s.hasPlayer && (s.creatureInside == s.playerInside || s.passable);

        public static CreatureGoal Choose(CreatureRole role, Situation s)
        {
            bool reach = Reachable(s);
            if (s.creatureInside)
            {
                if (role == CreatureRole.Hunter)
                    return reach ? CreatureGoal.Player : CreatureGoal.Heart;
                if (reach && s.toPlayer < s.toHeart) return CreatureGoal.Player;
                return CreatureGoal.Heart;
            }
            // Снаружи.
            CreatureGoal own;
            if (role == CreatureRole.Wall) own = CreatureGoal.Walls;
            else own = s.passable ? CreatureGoal.Heart : CreatureGoal.Door;
            if (reach)
            {
                float ownDist = own == CreatureGoal.Walls ? s.toWalls
                    : own == CreatureGoal.Door ? s.toDoor : s.toHeart;
                if (s.toPlayer < ownDist) return CreatureGoal.Player;
            }
            return own;
        }
    }
}
