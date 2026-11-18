using System.Linq;
using MistIsle.Creatures;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        public CreatureInstance FollowingCompanion => Party.Members.FirstOrDefault(creature => creature.instanceId == Progress.followingCompanionId)
            ?? Party.Members.FirstOrDefault(creature => creature.isStarter) ?? Party.Members.FirstOrDefault();

        public void SelectFollowingCompanion(string instanceId)
        {
            if (Panel != GamePanel.Party || !Party.Members.Any(creature => creature.instanceId == instanceId)) return;
            if (FollowingCompanion?.instanceId == instanceId) return;
            Progress.followingCompanionId = instanceId;
            opening.RefreshCompanion();
            Notify(FollowingCompanion.nickname + "会在路上跟随你。");
            Save(false);
        }
    }
}
