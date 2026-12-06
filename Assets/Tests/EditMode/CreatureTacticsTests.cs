using NUnit.Framework;
using System.Linq;
using Gorge.Creatures;

namespace Gorge.Tests {

    public class CreatureTacticsTests
    {
        static Situation S(bool inside, bool passable, bool playerInside,
            float walls = 5, float door = 6, float heart = 12, float player = 30)
            => new Situation { creatureInside = inside, passable = passable, hasPlayer = true,
                playerInside = playerInside, toWalls = walls, toDoor = door, toHeart = heart, toPlayer = player };

        [Test] public void Roles_SecondAndFourthOfFive()
        {
            var got = string.Join(",", Enumerable.Range(0, 7).Select(CreatureTactics.RoleFor));
            Assert.AreEqual("Wall,Heart,Wall,Hunter,Wall,Wall,Heart", got);
        }
        [Test] public void ClosedDoor_PlayerInside_IsIgnoredFromOutside()
        {
            var s = S(false, false, true, player: 1);
            Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
            Assert.AreEqual(CreatureGoal.Door, CreatureTactics.Choose(CreatureRole.Heart, s));
            Assert.AreEqual(CreatureGoal.Door, CreatureTactics.Choose(CreatureRole.Hunter, s));
        }
        [Test] public void OpenPassage_DoorRolesGoForHeart_WallsKeepWalls()
        {
            var s = S(false, true, true);
            Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, s));
            Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
        }
        [Test] public void NearerPlayer_IsChased()
        {
            Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Wall, S(false, false, false, player: 3)));
            Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Heart, S(false, false, false, player: 4)));
        }
        [Test] public void Hunter_Inside_ChasesFarPlayer()
            => Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Hunter, S(true, false, true, heart: 3, player: 21)));
        [Test] public void Hunter_Inside_PlayerBehindClosedDoor_HitsHeart()
            => Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, S(true, false, false, player: 2)));
        [Test] public void Others_Inside_PickNearer()
        {
            Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Wall, S(true, true, true, heart: 3, player: 21)));
            Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Heart, S(true, true, true, heart: 8, player: 3)));
        }
        static Situation BrokeIn(bool passable, bool playerInside, float player = 28)
        {
            var s = S(false, passable, playerInside, heart: 8, player: player);
            s.brokeIn = true;
            return s;
        }
        [Test] public void Hunter_WhoBrokeIn_ChasesThePlayerOutside_EvenIfFar()
            => Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Hunter, BrokeIn(true, false)));
        [Test] public void Hunter_WhoBrokeIn_PlayerShutInside_BreaksTheDoorAgain()
            => Assert.AreEqual(CreatureGoal.Door, CreatureTactics.Choose(CreatureRole.Hunter, BrokeIn(false, true, player: 2)));
        [Test] public void Hunter_WhoBrokeIn_PlayerOutside_DoorClosedBehind_StillChases()
            => Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Hunter, BrokeIn(false, false)));
        [Test] public void OnlyTheHunterRemembersBreakingIn()
        {
            Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Heart, BrokeIn(true, false)));
            Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, BrokeIn(true, false)));
        }
        [Test] public void PlayerHysteresis_NoFlipFlopAtTheWall()
        {
            // Player clearly closer — switch to him
            var s = S(false, true, true, walls: 10, player: 5);
            Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Wall, s));
            // Distances evened out (player 'close' behind a wall, path through the door) —
            // hysteresis keeps the player, no flip
            s.hadGoal = true; s.goal = CreatureGoal.Player; s.toPlayer = 9;
            Assert.AreEqual(CreatureGoal.Player, CreatureTactics.Choose(CreatureRole.Wall, s));
            // Own target became clearly closer — drop the player
            s.toWalls = 5;
            Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
        }
        [Test] public void PlayerBarelyCloser_NoHistory_KeepsOwnGoal()
        {
            // Without history the player must be CLEARLY closer (x0.7), not marginally
            var s = S(false, true, true, walls: 10, player: 8);
            Assert.AreEqual(CreatureGoal.Walls, CreatureTactics.Choose(CreatureRole.Wall, s));
        }

        [Test] public void Engage_NoClearShot_NeverStops()
        {
            // The 'freezing behind a wall' bug: player within strike range but behind
            // a solid wall — the creature must NOT stop: it would stand forever, never
            // hitting and never flanking. Without a clear line engaged does not engage.
            Assert.IsFalse(CreatureTactics.Engaged(false, 1.5f, 2f, true, false));
        }
        [Test] public void Engage_ClearShot_InRange_Stops()
            => Assert.IsTrue(CreatureTactics.Engaged(false, 1.5f, 2f, true, true));
        [Test] public void Engaged_HysteresisZone_KeepsAttacking()
            => Assert.IsTrue(CreatureTactics.Engaged(true, 2.3f, 2f, true, true));
        [Test] public void Engaged_BeyondHysteresis_Disengages()
            => Assert.IsFalse(CreatureTactics.Engaged(true, 2.5f, 2f, true, true));
        [Test] public void Engaged_LosesTarget_Disengages()
            => Assert.IsFalse(CreatureTactics.Engaged(true, 1.5f, 2f, false, true));
        [Test] public void Engaged_LosesClearShot_Resumes()
        {
            // The player ducked behind a column mid-fight — the creature moves again
            // instead of standing like a post at the barrier
            Assert.IsFalse(CreatureTactics.Engaged(true, 1.5f, 2f, true, false));
        }

        [Test] public void NoPlayer_KeepsOwnGoal()
        {
            var s = S(true, true, true, player: 0); s.hasPlayer = false;
            Assert.AreEqual(CreatureGoal.Heart, CreatureTactics.Choose(CreatureRole.Hunter, s));
        }
    }
}
