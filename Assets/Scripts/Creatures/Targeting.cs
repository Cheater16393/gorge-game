namespace Gorge.Creatures {

    public enum CreatureTarget
    {
        Post,
        Player
    }

    public static class Targeting
    {
        // Тварь идёт к ближайшему из двух целей: пост или игрок.
        public static CreatureTarget Nearest(float distToPost, float distToPlayer)
            => distToPlayer < distToPost ? CreatureTarget.Player : CreatureTarget.Post;
    }
}
