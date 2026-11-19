using MistIsle.Runtime;
using NUnit.Framework;

namespace MistIsle.Tests
{
    public sealed class BattleFlankSequenceTests
    {
        [TestCase(true, -1f)]
        [TestCase(false, 1f)]
        public void HoldingTheOpenDirectionMovesContinuouslyToEitherFlank(bool fromLeft, float axis)
        {
            var sequence = new BattleFlankSequence(fromLeft);
            Assert.That(sequence.Phase, Is.EqualTo(BattleFlankPhase.Stagger));
            Assert.That(sequence.Position, Is.Zero);

            sequence.Advance(.24f, 0f, false);
            sequence.Advance(.35f, axis, false);
            Assert.That(sequence.Phase, Is.EqualTo(BattleFlankPhase.Flank));
            Assert.That(sequence.Position * axis, Is.InRange(.1f, .7f));
            Assert.That(sequence.ReachedFlank, Is.False);

            sequence.Advance(.56f, axis, false);
            Assert.That(sequence.Position * axis, Is.InRange(.8f, 1f));
            Assert.That(sequence.ReachedFlank, Is.True);
            Assert.That(sequence.Hits, Is.EqualTo(1));
        }

        [Test]
        public void ReversingDirectionBeforeTheFlankKeepsOnlyNetMovement()
        {
            var sequence = new BattleFlankSequence(true);
            sequence.Advance(.24f, 0f, false);
            sequence.Advance(.36f, -1f, false);
            float leftward = sequence.Position;
            sequence.Advance(.49f, 1f, false);
            Assert.That(leftward, Is.LessThan(0f));
            Assert.That(sequence.Position, Is.GreaterThan(leftward));

            sequence.Advance(.73f, 1f, false);
            sequence.Advance(1.02f, 1f, false);
            Assert.That(sequence.Phase, Is.EqualTo(BattleFlankPhase.Bracing));
            Assert.That(sequence.ReachedFlank, Is.False);
            Assert.That(sequence.Hits, Is.Zero);
        }

        [Test]
        public void StrikingWhenTheWeakPointOpensAwardsOneBonusAndClosesWithoutRetries()
        {
            var sequence = new BattleFlankSequence(false);
            sequence.Advance(.24f, 0f, false);
            sequence.Advance(.59f, 1f, false);
            sequence.Advance(1.19f, 0f, true);
            Assert.That(sequence.Phase, Is.EqualTo(BattleFlankPhase.Exposed));
            Assert.That(sequence.StrikeAttempted, Is.True);
            Assert.That(sequence.HitWeakPoint, Is.True);
            Assert.That(sequence.Hits, Is.EqualTo(2));

            sequence.Advance(1.34f, 0f, true);
            sequence.Advance(1.61f, 0f, true);
            Assert.That(sequence.Phase, Is.EqualTo(BattleFlankPhase.Recovery));
            sequence.Advance(1.93f, 0f, true);
            Assert.That(sequence.Phase, Is.EqualTo(BattleFlankPhase.Complete));
            Assert.That(sequence.Hits, Is.EqualTo(2));
        }

        [Test]
        public void AStrikeBeforeExposureSpendsTheOnlyAttemptAndKeepsTheFlankBonus()
        {
            var sequence = new BattleFlankSequence(true);
            sequence.Advance(.24f, 0f, false);
            sequence.Advance(.59f, -1f, false);
            sequence.Advance(.98f, 0f, true);
            Assert.That(sequence.StrikeAttempted, Is.True);
            Assert.That(sequence.HitWeakPoint, Is.False);

            sequence.Advance(1.19f, 0f, true);
            sequence.Advance(1.93f, 0f, false);
            Assert.That(sequence.HitWeakPoint, Is.False);
            Assert.That(sequence.Hits, Is.EqualTo(1));
        }

        [Test]
        public void LateMovementAndStrikeCannotRescueAMissedOpening()
        {
            var sequence = new BattleFlankSequence(true);
            sequence.Advance(.99f, 0f, false);
            sequence.Advance(1.60f, -1f, true);
            sequence.Advance(1.94f, -1f, true);

            Assert.That(sequence.Phase, Is.EqualTo(BattleFlankPhase.Complete));
            Assert.That(sequence.ReachedFlank, Is.False);
            Assert.That(sequence.HitWeakPoint, Is.False);
            Assert.That(sequence.Hits, Is.Zero);
        }
    }
}
