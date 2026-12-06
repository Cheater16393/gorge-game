namespace Gorge.Creatures {

    public enum CreatureTarget
    {
        Post,
        Player
    }

    public static class Targeting
    {
        // The creature walks to the nearest of two targets: post or player.
        public static CreatureTarget Nearest(float distToPost, float distToPlayer)
            => distToPlayer < distToPost ? CreatureTarget.Player : CreatureTarget.Post;
    }
}
