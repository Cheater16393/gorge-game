namespace Gorge.Creatures
{
    public enum CreatureRole { Wall, Heart, Hunter }
    public enum CreatureGoal { Walls, Door, Heart, Player }

    public struct Situation
    {
        public bool creatureInside, passable, hasPlayer, playerInside;
        public bool brokeIn; // тварь уже побывала внутри
        public bool hadGoal; // goal задан (не первый кадр)
        public CreatureGoal goal; // цель прошлого кадра — для гистерезиса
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
            // Охотник, побывавший внутри, идёт за достижимым игроком, как бы
            // далеко тот ни был, и за порогом тоже. Иначе он выходит за дверь,
            // выбирает там ближнее сердце, возвращается — и мечется в проёме.
            bool onTheHunt = role == CreatureRole.Hunter && (s.creatureInside || s.brokeIn);
            if (onTheHunt && reach) return CreatureGoal.Player;
            if (s.creatureInside)
            {
                if (role != CreatureRole.Hunter && reach && s.toPlayer < s.toHeart)
                    return CreatureGoal.Player;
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
                // Гистерезис: переключаемся на игрока, только когда он явно
                // ближе (×0.7), и бросаем его, только когда своя цель явно
                // ближе (×0.7). Без мёртвой зоны тварь у стены флипает цель
                // каждый кадр — игрок за стеной «близко», но путь к нему
                // через дверь длинный, цели меняются местами — бежит-замирает.
                if (s.hadGoal && s.goal == CreatureGoal.Player)
                {
                    if (s.toPlayer <= ownDist / 0.7f) return CreatureGoal.Player;
                }
                else if (s.toPlayer < ownDist * 0.7f) return CreatureGoal.Player;
            }
            return own;
        }

        // Остановка для удара — с гистерезисом дистанции и обязательной
        // чистой прямой. Без проверки выстрела тварь вставала у сплошной
        // стены вечно: бить не могла (преграда), идти не могла (isStopped).
        public static bool Engaged(bool was, float dist, float range, bool hasTarget, bool clearShot)
        {
            if (!hasTarget) return false;
            if (!was) return dist <= range && clearShot;
            if (dist > range + 0.4f || !clearShot) return false;
            return true;
        }
    }
}
