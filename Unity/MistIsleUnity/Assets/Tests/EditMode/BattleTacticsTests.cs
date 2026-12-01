using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MistIsle.Tests
{
    public sealed class BattleTacticsTests
    {
        private Dictionary<string, CreatureSpecies> catalog;

        [SetUp]
        public void SetUp() => catalog = GameCatalog.CreateSpecies();

        [TearDown]
        public void TearDown()
        {
            foreach (var species in catalog.Values) Object.DestroyImmediate(species);
        }

        private PartyRoster CreateParty(int count)
        {
            var party = new PartyRoster();
            for (int index = 0; index < count; index++)
                Assert.That(party.TryAdd(new CreatureInstance(catalog["moss-lumi"], 1, index == 0)), Is.True);
            return party;
        }

        private BattleSession CreateLongTrial(PartyRoster party)
        {
            // Survive repeated low-level skills so the test observes opponent turns instead of winning early.
            var species = catalog["glowglade-warden"];
            species.baseMaxHp = 5000;
            species.baseDefense = 100;
            species.baseAttack = 5;
            return new BattleSession(party, catalog, new Inventory(), new CreatureInstance(species, 1, false),
                () => 0f, BattleKind.Guardian);
        }

        [TestCase(0, .423f, BattleOutcome.Captured)]
        [TestCase(0, .425f, BattleOutcome.Ongoing)]
        [TestCase(1, .60f, BattleOutcome.Captured)]
        [TestCase(-1, .20f, BattleOutcome.Ongoing)]
        public void SporeTreatHasItsOwnNeutralAffinityButRespectsFoodPreferences(int preference, float roll, BattleOutcome outcome)
        {
            var species = NeutralWildFoodSpecies();
            if (preference > 0) species.preferredFoodIds.Add(GameCatalog.SporeTreatId);
            if (preference < 0) species.dislikedFoodIds.Add(GameCatalog.SporeTreatId);
            var inventory = new Inventory();
            inventory.Add(GameCatalog.SporeTreatId);
            var battle = new BattleSession(CreateParty(3), catalog, inventory, new CreatureInstance(species, 1, false), () => roll);

            Assert.That(battle.TryAct(BattleAction.Feed, GameCatalog.SporeTreatId).Outcome, Is.EqualTo(outcome));
            Assert.That(inventory.GetCount(GameCatalog.SporeTreatId), Is.Zero);
            Assert.That(battle.Log.Any(line => line.Contains("雾孢莓团")), Is.True);
        }

        [TestCase("berry-treat", BattleOutcome.Ongoing)]
        [TestCase(GameCatalog.SporeTreatId, BattleOutcome.Captured)]
        public void FailedSporeFeedingAddsMoreTrustForTheNextNormalBerry(string previousFood, BattleOutcome outcome)
        {
            var species = NeutralWildFoodSpecies();
            var inventory = new Inventory();
            inventory.Add(previousFood);
            inventory.Add("berry");
            var rolls = new Queue<float>(new[] { 1f, .415f });
            var battle = new BattleSession(CreateParty(3), catalog, inventory, new CreatureInstance(species, 1, false), rolls.Dequeue);

            Assert.That(battle.TryAct(BattleAction.Feed, previousFood).Outcome, Is.EqualTo(BattleOutcome.Ongoing));
            Assert.That(battle.TryAct(BattleAction.Feed, "berry").Outcome, Is.EqualTo(outcome));
            Assert.That(inventory.GetCount(previousFood), Is.Zero);
            Assert.That(inventory.GetCount("berry"), Is.Zero);
        }

        [Test]
        public void RepeatedSporeFailureRespectsTheExistingTrustCap()
        {
            var species = NeutralWildFoodSpecies();
            var inventory = new Inventory();
            inventory.Add(GameCatalog.SporeTreatId, 2);
            inventory.Add("berry");
            var rolls = new Queue<float>(new[] { 1f, 1f, .54f });
            var battle = new BattleSession(CreateParty(3), catalog, inventory, new CreatureInstance(species, 1, false),
                () => rolls.Count > 0 ? rolls.Dequeue() : 0f);
            battle.TryAct(BattleAction.Feed, GameCatalog.SporeTreatId);
            battle.TryAct(BattleAction.Feed, GameCatalog.SporeTreatId);

            Assert.That(battle.TryAct(BattleAction.Feed, "berry").Outcome, Is.EqualTo(BattleOutcome.Ongoing));
        }

        [TestCase(BattleKind.Wild, true, BattleAction.Feed)]
        [TestCase(BattleKind.Guardian, false, BattleAction.Feed)]
        [TestCase(BattleKind.Wild, false, BattleAction.Capture)]
        public void SporeTreatRemainsInTheBagInTutorialsTrialsAndCapsuleActions(BattleKind kind, bool lesson, BattleAction action)
        {
            var species = kind == BattleKind.Guardian ? catalog["glowglade-warden"] : NeutralWildFoodSpecies();
            var opponent = new CreatureInstance(species, 1, false) { currentHp = 1 };
            var inventory = new Inventory();
            inventory.Add(GameCatalog.SporeTreatId);
            var battle = new BattleSession(CreateParty(3), catalog, inventory, opponent, () => 0f, kind, captureLesson: lesson);
            var originalActor = battle.CurrentActor;

            Assert.That(battle.TryAct(action, GameCatalog.SporeTreatId).Success, Is.False);
            Assert.That(battle.CurrentActor, Is.SameAs(originalActor));
            Assert.That(inventory.GetCount(GameCatalog.SporeTreatId), Is.EqualTo(1));
        }

        private CreatureSpecies NeutralWildFoodSpecies()
        {
            var species = catalog["wild-03"];
            species.temperamentResistance = 0f;
            species.preferredFoodIds.Clear();
            species.dislikedFoodIds.Clear();
            return species;
        }

        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void AnyLivingReserveCanReplaceTheActorAndWaitsUntilNextRound(int reserveIndex)
        {
            var party = CreateParty(6);
            var outgoing = party.Members[0];
            var incoming = party.Members[reserveIndex];
            var battle = CreateLongTrial(party);
            Assert.That(battle.TrySwap(outgoing.instanceId, incoming.instanceId).Success, Is.True);
            Assert.That(party.Deployed.Contains(incoming), Is.True);
            Assert.That(party.Deployed.Contains(outgoing), Is.False);
            Assert.That(party.Deployed.Count, Is.EqualTo(3));
            Assert.That(battle.CurrentActor, Is.SameAs(party.Members[1]));
            Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True);
            Assert.That(battle.CurrentActor, Is.SameAs(party.Members[2]));
            Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True);
            Assert.That(battle.CurrentActor, Is.SameAs(incoming));
        }

        [Test]
        public void ReplacingAFaintedAllySpendsTheLivingActorsActionAndRetainsItsSlot()
        {
            var party = CreateParty(6);
            var actor = party.Members[0];
            var outgoing = party.Members[2];
            var incoming = party.Members[5];
            outgoing.currentHp = 0;
            var battle = CreateLongTrial(party);
            Assert.That(battle.TrySwap(outgoing.instanceId, incoming.instanceId).Success, Is.True);
            CollectionAssert.AreEqual(new[] { actor, party.Members[1], incoming }, party.Deployed);
            Assert.That(outgoing.currentHp, Is.Zero);
            Assert.That(battle.CurrentActor, Is.SameAs(party.Members[1]));
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.Log.Count(line => line.Contains("回应了攻击")), Is.EqualTo(1));
            Assert.That(battle.CurrentActor, Is.SameAs(actor));
            battle.TryAct(BattleAction.Defend);
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.CurrentActor, Is.SameAs(incoming));
        }

        [Test]
        public void RejectedSwapCannotDisplaceAnotherLivingActorOrConsumeAnAction()
        {
            var party = CreateParty(6);
            var battle = CreateLongTrial(party);
            var deployedBefore = party.Deployed.ToArray();
            Assert.That(battle.TrySwap(party.Members[1].instanceId, party.Members[5].instanceId).Success, Is.False);
            CollectionAssert.AreEqual(deployedBefore, party.Deployed);
            Assert.That(battle.CurrentActor, Is.SameAs(party.Members[0]));
            Assert.That(battle.Log.Count(line => line.Contains("回应了攻击")), Is.Zero);
        }

        [TestCase(2)]
        [TestCase(3)]
        public void RotatingVerdantSkillsStillAllowsAnOpponentResponseBetweenRoots(int deployedCount)
        {
            var party = CreateParty(deployedCount);
            var battle = CreateLongTrial(party);
            int enemyHits = 0;
            for (int round = 0; round < 6; round++)
            {
                for (int actorIndex = 0; actorIndex < deployedCount; actorIndex++)
                {
                    var action = actorIndex == round % 2 ? BattleAction.Skill : BattleAction.Defend;
                    Assert.That(battle.TryAct(action).Success, Is.True, "Scheduled skill did not respect its own cooldown.");
                    enemyHits += battle.LastEffects.Count(effect => effect.Kind == BattleEffectKind.Damage
                        && effect.SourceInstanceId == battle.Wild.instanceId);
                }
            }
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Ongoing));
            Assert.That(battle.Log.Count(line => line.Contains("没能行动")), Is.EqualTo(3));
            Assert.That(enemyHits, Is.EqualTo(3),
                "Multiple Verdant companions permanently suppressed the guardian.");
        }

        [Test]
        public void VerdantStillHealsAndDamagesDuringRecoveryAndCanRootAgainAfterIt()
        {
            var party = CreateParty(2);
            var battle = CreateLongTrial(party);
            battle.TryAct(BattleAction.Skill);
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.WildStatus, Does.Contain("挣脱"));
            battle.TryAct(BattleAction.Defend);
            var second = party.Members[1];
            second.currentHp -= 10;
            int hurtHp = second.currentHp, opponentHp = battle.Wild.currentHp;
            Assert.That(battle.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(second.currentHp, Is.GreaterThan(hurtHp));
            Assert.That(battle.Wild.currentHp, Is.LessThan(opponentHp));
            Assert.That(battle.LastEffects.Count(effect => effect.Kind == BattleEffectKind.Damage
                && effect.SourceInstanceId == battle.Wild.instanceId), Is.EqualTo(1));
            Assert.That(battle.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(battle.WildStatus, Is.EqualTo("缠绕"));
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.Log.Count(line => line.Contains("没能行动")), Is.EqualTo(2));
        }

        [Test]
        public void TidalSurgeWarnsThenHitsAllLivingAlliesAndBracingEarnsAnEbb()
        {
            var party = CreateParty(2);
            var battle = CreateRuinsTrial(party, "tidal-warden");
            Assert.That(battle.TideWaveIncoming, Is.False);
            int beforeNeutralHit = battle.Wild.currentHp;
            battle.TryAct(BattleAction.Attack);
            int normalHit = beforeNeutralHit - battle.Wild.currentHp;
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.TideWaveIncoming, Is.True);
            Assert.That(battle.Log.Last(), Does.Contain("所有出战伙伴"));

            var braced = party.Members[0];
            var unbraced = party.Members[1];
            int bracedHp = braced.currentHp, unbracedHp = unbraced.currentHp;
            battle.TryAct(BattleAction.Defend);
            battle.TryAct(BattleAction.Attack);
            Assert.That(bracedHp - braced.currentHp, Is.GreaterThan(0).And.LessThan(unbracedHp - unbraced.currentHp));
            Assert.That(battle.TideWaveIncoming, Is.False);
            Assert.That(battle.TideIsOpen, Is.True);

            int openingHp = battle.Wild.currentHp;
            battle.TryAct(BattleAction.Attack);
            Assert.That(openingHp - battle.Wild.currentHp, Is.GreaterThan(normalHit));
            int totalHealth = braced.currentHp + unbraced.currentHp;
            battle.TryAct(BattleAction.Defend);
            Assert.That(braced.currentHp + unbraced.currentHp, Is.EqualTo(totalHealth));
            Assert.That(battle.TideIsOpen, Is.False);
        }

        [Test]
        public void TideRootsDisperseTheIncomingWaveWithoutLeavingItStuck()
        {
            var party = CreateParty(1);
            var battle = CreateRuinsTrial(party, "tidal-warden");
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.TideWaveIncoming, Is.True);
            battle.TryAct(BattleAction.Skill);
            Assert.That(battle.TideWaveIncoming, Is.False);
            Assert.That(battle.TideIsOpen, Is.True);
            Assert.That(battle.Log.Any(line => line.Contains("蓄起的浪涌散了")), Is.True);
        }

        [Test]
        public void ACrystalSoloPartnerCanBreakAdaptationByDefending()
        {
            var party = CreateParty(1);
            var battle = CreateRuinsTrial(party, "crystal-warden");
            Assert.That(battle.CrystalAttunedElement, Is.Null);
            int hp = battle.Wild.currentHp;
            battle.TryAct(BattleAction.Attack);
            int baseline = hp - battle.Wild.currentHp;
            Assert.That(battle.CrystalAttunedElement, Is.EqualTo(ElementType.Verdant));
            hp = battle.Wild.currentHp;
            battle.TryAct(BattleAction.Attack);
            Assert.That(hp - battle.Wild.currentHp, Is.GreaterThan(0).And.LessThan(baseline));
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.CrystalAttunedElement, Is.Null);
            Assert.That(battle.CrystalIsOpen, Is.True);
            hp = battle.Wild.currentHp;
            battle.TryAct(BattleAction.Attack);
            Assert.That(hp - battle.Wild.currentHp, Is.GreaterThan(baseline));
            Assert.That(battle.CrystalIsOpen, Is.False);
            Assert.That(battle.CrystalAttunedElement, Is.EqualTo(ElementType.Verdant));
        }

        [Test]
        public void ASecondElementCanBreakTheCrystalFacetInTheSameRound()
        {
            var party = CreateParty(1);
            var tide = catalog["moatail"];
            Assert.That(party.TryAdd(new CreatureInstance(tide, 4, false)), Is.True);
            var battle = CreateRuinsTrial(party, "crystal-warden");
            battle.TryAct(BattleAction.Attack);
            int hp = battle.Wild.currentHp;
            var actor = battle.CurrentActor;
            int ordinary = Mathf.Max(1, Mathf.RoundToInt((actor.Attack(tide) - battle.Wild.Defense(battle.WildSpecies) * .35f)
                * ElementChart.Multiplier(tide.primaryElement, battle.WildSpecies.primaryElement)));
            battle.TryAct(BattleAction.Attack);
            Assert.That(hp - battle.Wild.currentHp, Is.GreaterThan(ordinary));
            Assert.That(battle.CrystalAttunedElement, Is.EqualTo(ElementType.Tide));
            Assert.That(battle.Log.Any(line => line.Contains("裸露的晶面")), Is.True);
        }

        [Test]
        public void GuardingAnAnnouncedWildStrikeProtectsTheTargetAndPowersTheirNextHit()
        {
            var party = CreateParty(2);
            var battle = CreateTargetingBattle(party);
            var target = party.Members[0];
            var ally = party.Members[1];
            battle.TryAct(BattleAction.Attack);
            int normalHit = battle.LastEffects.Single().Amount;
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.ThreatenedCompanion, Is.SameAs(target));

            int targetHp = target.currentHp, allyHp = ally.currentHp;
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.LastEffects.Single().Kind, Is.EqualTo(BattleEffectKind.Guard));
            battle.TryAct(BattleAction.Defend);
            var response = battle.LastEffects.Single(effect => effect.Kind == BattleEffectKind.Damage);
            Assert.That(response.SourceInstanceId, Is.EqualTo(battle.Wild.instanceId));
            Assert.That(response.TargetInstanceId, Is.EqualTo(target.instanceId));
            Assert.That(response.Amount, Is.EqualTo(targetHp - target.currentHp));
            Assert.That(response.Amount, Is.InRange(1, 8));
            Assert.That(ally.currentHp, Is.EqualTo(allyHp));
            Assert.That(battle.CounterReadyCompanion, Is.SameAs(target));

            battle.TryAct(BattleAction.Attack);
            Assert.That(battle.LastEffects.Single().Amount, Is.GreaterThan(normalHit));
            Assert.That(battle.CounterReadyCompanion, Is.Null);
            Assert.That(battle.ActionSequence, Is.EqualTo(5));
        }

        [Test]
        public void SwappingAnAnnouncedTargetLetsAResistantReserveInterceptTheStrike()
        {
            var party = CreateParty(3);
            var outgoing = party.Members[0];
            var incoming = new CreatureInstance(catalog["crystal-gecko"], 1, false);
            Assert.That(party.TryAdd(incoming), Is.True);
            var battle = CreateTargetingBattle(party);
            for (int i = 0; i < 3; i++) battle.TryAct(BattleAction.Defend);
            Assert.That(battle.ThreatenedCompanion, Is.SameAs(outgoing));

            int outgoingHp = outgoing.currentHp, incomingHp = incoming.currentHp;
            Assert.That(battle.TrySwap(outgoing.instanceId, incoming.instanceId).Success, Is.True);
            Assert.That(battle.ThreatenedCompanion, Is.SameAs(incoming));
            battle.TryAct(BattleAction.Defend);
            battle.TryAct(BattleAction.Defend);
            var response = battle.LastEffects.Single(effect => effect.Kind == BattleEffectKind.Damage);
            int mitigatedDamage = Mathf.RoundToInt((battle.Wild.Attack(battle.WildSpecies) - incoming.Defense(catalog[incoming.speciesId]) * .35f)
                * ElementChart.Multiplier(ElementType.Tide, ElementType.Crystal) * .75f);
            Assert.That(outgoing.currentHp, Is.EqualTo(outgoingHp));
            Assert.That(response.TargetInstanceId, Is.EqualTo(incoming.instanceId));
            Assert.That(response.Amount, Is.EqualTo(mitigatedDamage));
            Assert.That(incoming.currentHp, Is.EqualTo(incomingHp - mitigatedDamage));
            Assert.That(battle.CounterReadyCompanion, Is.Null);
        }

        [Test]
        public void TheObserverTelegraphsAHitOnTheCompanionWhoNeedsProtection()
        {
            var party = CreateParty(2);
            var exposed = party.Members[1];
            exposed.currentHp = 6;
            var battle = CreateTargetingBattle(party, "lighthouse-warden", BattleKind.Guardian);
            battle.TryAct(BattleAction.Defend);
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.IsObserverTrial, Is.True);
            Assert.That(battle.ThreatenedCompanion, Is.SameAs(exposed));
            Assert.That(battle.Log.Last(), Does.Contain("定向回响"));
        }

        [Test]
        public void BattleEffectsKeepHealingAndTheFollowingEnemyHitSeparate()
        {
            var party = new PartyRoster();
            var companion = new CreatureInstance(catalog["moatail"], 1, true) { currentHp = 20 };
            Assert.That(party.TryAdd(companion), Is.True);
            var battle = CreateTargetingBattle(party);
            battle.TryAct(BattleAction.Skill);
            CollectionAssert.AreEqual(new[] { BattleEffectKind.Heal, BattleEffectKind.Weaken, BattleEffectKind.Damage, BattleEffectKind.Damage },
                battle.LastEffects.Select(effect => effect.Kind));
            Assert.That(battle.LastEffects[0].Amount, Is.EqualTo(8));
            Assert.That(battle.LastEffects[3].TargetInstanceId, Is.EqualTo(companion.instanceId));
            Assert.That(companion.currentHp, Is.EqualTo(28 - battle.LastEffects[3].Amount));
            Assert.That(battle.ActionSequence, Is.EqualTo(1));
            Assert.That(battle.TryAct(BattleAction.Skill).Success, Is.False);
            Assert.That(battle.LastEffects, Is.Empty);
            Assert.That(battle.ActionSequence, Is.EqualTo(1));
        }

        [Test]
        public void TimedDodgeAndParryResolveSeparatelyDuringTheSameTideWave()
        {
            var party = CreateParty(2);
            var battle = CreateRuinsTrial(party, "tidal-warden");
            battle.TryAct(BattleAction.Defend);
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.TideWaveIncoming, Is.True);
            Assert.That(battle.CanTimeReaction, Is.True);
            int dodgingHp = party.Members[0].currentHp, parryingHp = party.Members[1].currentHp;

            Assert.That(battle.TryAct(BattleAction.Dodge, timed: true).Success, Is.True);
            Assert.That(battle.CanTimeReaction, Is.True);
            Assert.That(battle.TryAct(BattleAction.Parry, timed: true).Success, Is.True);
            CollectionAssert.AreEqual(new[] { BattleEffectKind.Dodge, BattleEffectKind.Parry, BattleEffectKind.Damage },
                battle.LastEffects.Select(effect => effect.Kind));
            Assert.That(party.Members[0].currentHp, Is.EqualTo(dodgingHp));
            Assert.That(parryingHp - party.Members[1].currentHp, Is.InRange(1, 4));
            Assert.That(battle.BossGuard, Is.EqualTo(62));
            Assert.That(battle.TideIsOpen, Is.True);
        }

        [Test]
        public void AReactionOutsideTheWarningIsRejectedAndAMistimedParryLeavesTheActorExposed()
        {
            var party = CreateParty(1);
            var battle = CreateRuinsTrial(party, "tidal-warden");
            Assert.That(battle.CanTimeReaction, Is.False);
            Assert.That(battle.TryAct(BattleAction.Dodge, timed: true).Success, Is.False);
            Assert.That(battle.ActionSequence, Is.Zero);
            battle.TryAct(BattleAction.Defend);
            Assert.That(battle.CanTimeReaction, Is.True);
            int health = party.Members[0].currentHp;
            var miss = battle.TryAct(BattleAction.Parry, timed: false);
            Assert.That(miss.Success, Is.True);
            Assert.That(miss.Message, Does.Contain("错过了时机"));
            Assert.That(health - party.Members[0].currentHp, Is.GreaterThan(4));
            Assert.That(battle.LastEffects.All(effect => effect.Kind != BattleEffectKind.Parry), Is.True);
            Assert.That(battle.BossGuard, Is.EqualTo(battle.BossGuardMax));
            Assert.That(battle.TideIsOpen, Is.False);
        }

        [Test]
        public void WeaknessAndSkillsBreakBossGuardForTheFollowingRound()
        {
            var battle = CreateRuinsTrial(CreateParty(1), "crystal-warden");
            Assert.That(battle.BossGuard, Is.EqualTo(100));
            battle.TryAct(BattleAction.Attack);
            Assert.That(battle.BossGuard, Is.EqualTo(80));
            battle.TryAct(BattleAction.Skill);
            Assert.That(battle.BossGuard, Is.EqualTo(51));
            int health = battle.Wild.currentHp;
            battle.TryAct(BattleAction.Attack);
            int repeatedHit = health - battle.Wild.currentHp;
            battle.TryAct(BattleAction.Skill);
            battle.TryAct(BattleAction.Attack);
            Assert.That(battle.BossGuardBroken, Is.True);
            Assert.That(battle.LastEffects.Any(effect => effect.Kind == BattleEffectKind.GuardBreak), Is.True);

            health = battle.Wild.currentHp;
            battle.TryAct(BattleAction.Attack);
            Assert.That(health - battle.Wild.currentHp, Is.GreaterThan(repeatedHit));
            Assert.That(battle.BossGuard, Is.EqualTo(battle.BossGuardMax));
            Assert.That(battle.BossGuardBroken, Is.False);
        }

        [Test]
        public void TheForestGuardChangesWindupTimingAndCrystalStartsWithThreeHits()
        {
            var forest = CreateLongTrial(CreateParty(1));
            forest.TryAct(BattleAction.Defend);
            var quick = forest.ReactionPlan;
            Assert.That(quick.Hits, Has.Count.EqualTo(2));
            float quickParry = (quick.Hits[0].ParryOpen + quick.Hits[0].ParryClose) * .5f;
            Assert.That(quick.Hits[0].IsInside(BattleAction.Parry, quickParry), Is.True);

            for (int round = 0; round < 3; round++) forest.TryAct(BattleAction.Defend);
            var delayed = forest.ReactionPlan;
            Assert.That(delayed.Hits, Has.Count.EqualTo(2));
            Assert.That(delayed.Hits[0].WindupSeconds, Is.GreaterThan(quick.Hits[0].WindupSeconds));
            Assert.That(delayed.Hits[0].IsInside(BattleAction.Parry, quickParry), Is.False);

            for (int round = 0; round < 3; round++) forest.TryAct(BattleAction.Defend);
            Assert.That(forest.ReactionPlan.Hits, Has.Count.EqualTo(3));

            var crystal = CreateRuinsTrial(CreateParty(1), "crystal-warden");
            crystal.TryAct(BattleAction.Defend);
            var prism = crystal.ReactionPlan;
            Assert.That(prism.Hits, Has.Count.EqualTo(3));
            Assert.That(prism.Hits.Select(hit => hit.ImpactTime),
                Is.Not.EqualTo(forest.ReactionPlan.Hits.Select(hit => hit.ImpactTime)));
            Assert.That(prism.Hits[0].ParryClose - prism.Hits[0].ParryOpen,
                Is.LessThan(prism.Hits[0].DodgeClose - prism.Hits[0].DodgeOpen));
        }

        [Test]
        public void APartialDodgeTakesOnlyTheMissedTideHitAndRejectsTheWrongHitCount()
        {
            var missed = BeginTidalCombo(CreateParty(1));
            Assert.That(missed.TryAct(BattleAction.Dodge, reactionHits: new[] { false, false, false }).Success, Is.True);
            int[] unprotectedSwings = missed.LastEffects.Where(effect => effect.Kind == BattleEffectKind.Damage)
                .Select(effect => effect.Amount).ToArray();
            Assert.That(unprotectedSwings, Has.Length.EqualTo(3));

            var partial = BeginTidalCombo(CreateParty(1));
            var target = partial.CurrentActor;
            int sequence = partial.ActionSequence;
            int health = target.currentHp;
            Assert.That(partial.TryAct(BattleAction.Dodge, reactionHits: new[] { true, false }).Success, Is.False);
            Assert.That(partial.ActionSequence, Is.EqualTo(sequence));
            Assert.That(partial.CurrentActor, Is.SameAs(target));
            Assert.That(partial.TryAct(BattleAction.Dodge, reactionHits: new[] { true, false, true }).Success, Is.True);
            CollectionAssert.AreEqual(new[] { BattleEffectKind.Dodge, BattleEffectKind.Damage, BattleEffectKind.Dodge },
                partial.LastEffects.Select(effect => effect.Kind));
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, partial.LastEffects.Select(effect => effect.ReactionHitIndex));
            Assert.That(health - target.currentHp, Is.EqualTo(unprotectedSwings[1]));

            var clean = BeginTidalCombo(CreateParty(1));
            target = clean.CurrentActor;
            health = target.currentHp;
            Assert.That(clean.TryAct(BattleAction.Dodge, reactionHits: new[] { true, true, true }).Success, Is.True);
            Assert.That(clean.LastEffects.Count(effect => effect.Kind == BattleEffectKind.Dodge), Is.EqualTo(3));
            Assert.That(target.currentHp, Is.EqualTo(health));
        }

        [Test]
        public void ParryingIndividualHitsChipsGuardAndOneTideWaveHasATeamWideCap()
        {
            var partial = BeginTidalCombo(CreateParty(1));
            Assert.That(partial.TryAct(BattleAction.Parry, reactionHits: new[] { false, true, false }).Success, Is.True);
            Assert.That(partial.LastEffects.Single(effect => effect.Kind == BattleEffectKind.Parry).ReactionHitIndex, Is.EqualTo(1));
            Assert.That(partial.BossGuardMax - partial.BossGuard, Is.GreaterThan(0).And.LessThan(38));
            Assert.That(partial.TideIsOpen, Is.False, "A partial parry did not control the full surge.");

            var party = CreateParty(3);
            var full = BeginTidalCombo(party);
            foreach (var member in party.Deployed)
                Assert.That(full.TryAct(BattleAction.Parry, reactionHits: new[] { true, true, true }).Success, Is.True, member.nickname);
            Assert.That(full.LastEffects.Count(effect => effect.Kind == BattleEffectKind.Parry), Is.EqualTo(9));
            Assert.That(full.BossGuardMax - full.BossGuard, Is.EqualTo(48));
            Assert.That(full.BossGuardBroken, Is.False);
            Assert.That(full.TideIsOpen, Is.True);
        }

        [Test]
        public void AComboCanDodgeParryAndTakeDamageOnDifferentHits()
        {
            var missed = BeginTidalCombo(CreateParty(1));
            Assert.That(missed.TryAct(BattleAction.Dodge, reactionHits: new[] { false, false, false }).Success, Is.True);
            var missedDamage = missed.LastEffects.Where(effect => effect.Kind == BattleEffectKind.Damage)
                .ToDictionary(effect => effect.ReactionHitIndex, effect => effect.Amount);

            var mixed = BeginTidalCombo(CreateParty(1));
            var actor = mixed.CurrentActor;
            int hp = actor.currentHp;
            int guard = mixed.BossGuard;
            int sequence = mixed.ActionSequence;
            var responses = new[] { BattleReactionResponse.Dodge, BattleReactionResponse.Parry, BattleReactionResponse.Miss };
            CollectionAssert.AreEqual(new[] { false, true, false }, mixed.ReactionPlan.Hits.Select(hit => hit.SweepsLane));

            Assert.That(mixed.TryAct(BattleAction.Dodge, reactionHits: new[] { true, true, false },
                reactionResponses: responses).Success, Is.False);
            Assert.That(mixed.TryAct(BattleAction.Dodge, reactionResponses: new[] { responses[0], responses[1] }).Success, Is.False);
            Assert.That(mixed.TryAct(BattleAction.Dodge,
                reactionResponses: new[] { responses[0], (BattleReactionResponse)99, responses[2] }).Success, Is.False);
            Assert.That(mixed.ActionSequence, Is.EqualTo(sequence));
            Assert.That(mixed.CurrentActor, Is.SameAs(actor));
            Assert.That(actor.currentHp, Is.EqualTo(hp));
            Assert.That(mixed.BossGuard, Is.EqualTo(guard));

            Assert.That(mixed.TryAct(BattleAction.Dodge, reactionResponses: responses).Success, Is.True);
            Assert.That(mixed.LastReactionSuccessfulHits, Is.EqualTo(2));
            Assert.That(mixed.LastReactionHitCount, Is.EqualTo(3));
            CollectionAssert.AreEqual(new[] { BattleEffectKind.Dodge, BattleEffectKind.Parry,
                BattleEffectKind.Damage, BattleEffectKind.Damage }, mixed.LastEffects.Select(effect => effect.Kind));
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 2 }, mixed.LastEffects.Select(effect => effect.ReactionHitIndex));
            var mixedDamage = mixed.LastEffects.Where(effect => effect.Kind == BattleEffectKind.Damage)
                .ToDictionary(effect => effect.ReactionHitIndex, effect => effect.Amount);
            Assert.That(mixedDamage[1], Is.Positive.And.LessThan(missedDamage[1]));
            Assert.That(mixedDamage[2], Is.EqualTo(missedDamage[2]));
            Assert.That(hp - actor.currentHp, Is.EqualTo(mixedDamage[1] + mixedDamage[2]));
            Assert.That(guard - mixed.BossGuard, Is.EqualTo(12));
            Assert.That(mixed.TideIsOpen, Is.False);
        }

        [Test]
        public void AThirdHitParryChangesDisplayedGuardAtTheThirdImpact()
        {
            var party = CreateParty(1);
            var battle = BeginTidalCombo(party);
            var actor = battle.CurrentActor;
            var before = BattleVisualSnapshot.Capture(battle, party, catalog);
            var responses = new[] { BattleReactionResponse.Dodge, BattleReactionResponse.Dodge, BattleReactionResponse.Parry };

            Assert.That(battle.TryAct(BattleAction.Dodge, reactionResponses: responses).Success, Is.True);
            Assert.That(battle.BossGuard, Is.LessThan(before.Guard));
            var presentation = new BattleActionPresentation(battle, BattleAction.Dodge, actor,
                actor.speciesId, catalog[actor.speciesId].primaryElement, before: before);
            Assert.That(presentation.GuardChangesAt, Is.EqualTo(BattleActionPresentation.ResponseImpact(2)));
        }

        [Test]
        public void AMissedFollowUpRemainsAnAttackAndTwoGoodInputsIncreaseItsRealDamage()
        {
            int[] damage = new int[4];
            for (int variant = 0; variant < damage.Length; variant++)
            {
                var battle = CreateRuinsTrial(CreateParty(3), "crystal-warden");
                BreakGuardThroughAttacks(battle);
                Assert.That(battle.CanFollowUp, Is.True);
                var actor = battle.CurrentActor;
                int health = battle.Wild.currentHp;
                int sequence = battle.ActionSequence;
                var result = variant == 0 ? battle.TryAct(BattleAction.Attack)
                    : battle.TryAct(BattleAction.FollowUp, followUpHits: variant - 1);
                Assert.That(result.Success, Is.True);
                damage[variant] = health - battle.Wild.currentHp;
                Assert.That(battle.LastEffects.Single(effect => effect.Kind == BattleEffectKind.Damage
                    && effect.SourceInstanceId == actor.instanceId && effect.TargetInstanceId == battle.Wild.instanceId).Amount,
                    Is.EqualTo(damage[variant]));
                Assert.That(battle.ActionSequence, Is.EqualTo(sequence + 1));
                Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Ongoing));
                if (variant > 0) Assert.That(result.Message, Does.Contain("破防追击（" + (variant - 1) + "/2）"));
            }
            Assert.That(damage[1], Is.EqualTo(damage[0]), "Missing both QTE inputs removed the ordinary attack.");
            Assert.That(damage[2], Is.GreaterThan(damage[1]));
            Assert.That(damage[3], Is.GreaterThan(damage[2]));
        }

        [Test]
        public void AFollowUpIsSharedOncePerBreakAndInvalidResultsCannotSpendItsOpportunity()
        {
            var battle = CreateRuinsTrial(CreateParty(3), "crystal-warden");
            Assert.That(battle.CanFollowUp, Is.False);
            Assert.That(battle.TryAct(BattleAction.FollowUp, followUpHits: 2).Success, Is.False);
            Assert.That(battle.ActionSequence, Is.Zero);
            BreakGuardThroughAttacks(battle);
            var actor = battle.CurrentActor;
            int health = battle.Wild.currentHp;
            int sequence = battle.ActionSequence;
            Assert.That(battle.TryAct(BattleAction.FollowUp, followUpHits: -1).Success, Is.False);
            Assert.That(battle.TryAct(BattleAction.FollowUp, followUpHits: 3).Success, Is.False);
            Assert.That(battle.TryAct(BattleAction.Attack, followUpHits: 2).Success, Is.False);
            Assert.That(battle.CurrentActor, Is.SameAs(actor));
            Assert.That(battle.ActionSequence, Is.EqualTo(sequence));
            Assert.That(battle.Wild.currentHp, Is.EqualTo(health));
            Assert.That(battle.CanFollowUp, Is.True);

            Assert.That(battle.TryAct(BattleAction.FollowUp, followUpHits: 0).Success, Is.True);
            Assert.That(battle.BossGuardBroken, Is.True, "The test must attempt reuse during the same active break.");
            Assert.That(battle.CurrentActor, Is.Not.SameAs(actor), "The follow-up failed to consume the normal action.");
            Assert.That(battle.CanFollowUp, Is.False);
            sequence = battle.ActionSequence;
            health = battle.Wild.currentHp;
            Assert.That(battle.TryAct(BattleAction.FollowUp, followUpHits: 2).Success, Is.False);
            Assert.That(battle.ActionSequence, Is.EqualTo(sequence));
            Assert.That(battle.Wild.currentHp, Is.EqualTo(health));
            for (int action = 0; action < 9 && battle.BossGuardBroken; action++)
                Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True);
            Assert.That(battle.BossGuardBroken, Is.False);
            Assert.That(battle.CanFollowUp, Is.False);
            BreakGuardThroughAttacks(battle);
            Assert.That(battle.CanFollowUp, Is.True, "A later genuine guard break did not open a new opportunity.");
            Assert.That(battle.TryAct(BattleAction.FollowUp, followUpHits: 2).Success, Is.True);
        }

        private static void BreakGuardThroughAttacks(BattleSession battle)
        {
            for (int action = 0; action < 12 && !battle.BossGuardBroken; action++)
                Assert.That(battle.TryAct(BattleAction.Attack).Success, Is.True);
            Assert.That(battle.BossGuardBroken, Is.True, "Normal attacks failed to create the fixture's guard break.");
        }

        private BattleSession BeginTidalCombo(PartyRoster party)
        {
            var battle = CreateRuinsTrial(party, "tidal-warden");
            foreach (var member in party.Deployed)
                Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True, member.nickname);
            Assert.That(battle.ReactionPlan.Hits, Has.Count.EqualTo(3));
            return battle;
        }

        [TestCase(BattleKind.Guardian, "crystal-warden")]
        [TestCase(BattleKind.FinalBoss, "final-boss")]
        public void PrismRelayAddsPostureDamageWithoutChangingTheNormalSkillHit(BattleKind kind, string opponent)
        {
            var party = CreatePrismParty("moatail", true);
            var trained = CreateTargetingBattle(party, opponent, kind);
            var baseline = CreateTargetingBattle(CreatePrismParty("moatail", false), opponent, kind);

            Assert.That(trained.CanTriggerPrismRelay, Is.False);
            Assert.That(trained.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(baseline.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(trained.BossGuard, Is.EqualTo(baseline.BossGuard));
            Assert.That(trained.CanTriggerPrismRelay, Is.True);
            Assert.That(trained.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(baseline.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(trained.Wild.currentHp, Is.EqualTo(baseline.Wild.currentHp));
            Assert.That(trained.CrystalAttunedElement, Is.EqualTo(baseline.CrystalAttunedElement));
            Assert.That(trained.BossGuard, Is.EqualTo(baseline.BossGuard - BattleSession.PrismRelayGuardBonus));
            Assert.That(trained.PrismRelayUsed, Is.True);
            var effect = trained.LastEffects.Single(value => value.Kind == BattleEffectKind.PrismRelay);
            Assert.That(effect.Amount, Is.EqualTo(BattleSession.PrismRelayGuardBonus));
            Assert.That(effect.SourceInstanceId, Is.EqualTo(party.Members[1].instanceId));
            Assert.That(effect.TargetInstanceId, Is.EqualTo(trained.Wild.instanceId));
            Assert.That(trained.Log.Any(line => line.Contains("棱镜协练")), Is.True);
        }

        [TestCase("moss-lumi", BattleAction.Skill, BattleKind.Guardian, true, false)]
        [TestCase("moatail", BattleAction.Attack, BattleKind.Guardian, true, false)]
        [TestCase("moatail", BattleAction.Skill, BattleKind.Wild, true, false)]
        [TestCase("moatail", BattleAction.Skill, BattleKind.Guardian, false, false)]
        [TestCase("moatail", BattleAction.Skill, BattleKind.Guardian, true, true)]
        public void PrismRelayNeedsTrainingAndAnOffensiveSkillFromADifferentNonNeutralElement(
            string learner, BattleAction opening, BattleKind kind, bool trained, bool neutralLeader)
        {
            if (neutralLeader) catalog["moss-lumi"].primaryElement = ElementType.Neutral;
            var battle = CreateTargetingBattle(CreatePrismParty(learner, trained),
                kind == BattleKind.Wild ? "wild-03" : "crystal-warden", kind);
            Assert.That(battle.TryAct(opening).Success, Is.True);
            Assert.That(battle.CanTriggerPrismRelay, Is.False);
            Assert.That(battle.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(battle.PrismRelayUsed, Is.False);
            Assert.That(battle.LastEffects.Any(effect => effect.Kind == BattleEffectKind.PrismRelay), Is.False);
        }

        [Test]
        public void PrismRelayCanCauseGuardBreakAndStaysSpentWhenTheGuardRecovers()
        {
            var battle = CreateRuinsTrial(CreatePrismParty("moatail", true), "crystal-warden");
            foreach (var action in new[] { BattleAction.Attack, BattleAction.Attack, BattleAction.Defend, BattleAction.Attack, BattleAction.Skill })
                Assert.That(battle.TryAct(action).Success, Is.True);
            Assert.That(battle.BossGuard, Is.EqualTo(27));
            Assert.That(battle.CanTriggerPrismRelay, Is.True);
            Assert.That(battle.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(battle.LastEffects.Single(effect => effect.Kind == BattleEffectKind.PrismRelay).Amount, Is.EqualTo(6));
            Assert.That(battle.LastEffects.Any(effect => effect.Kind == BattleEffectKind.GuardBreak), Is.True);
            Assert.That(battle.BossGuardBroken && battle.CanFollowUp, Is.True);

            Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True);
            Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True);
            Assert.That(battle.BossGuard, Is.EqualTo(battle.BossGuardMax));
            Assert.That(battle.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(battle.CanTriggerPrismRelay, Is.False);
            Assert.That(battle.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(battle.LastEffects.Any(effect => effect.Kind == BattleEffectKind.PrismRelay), Is.False);
            Assert.That(battle.Log.Count(line => line.Contains("棱镜协练")), Is.EqualTo(1));
        }

        [Test]
        public void PrismRelayPreparationEndsWithTheRoundAndCannotChipFinalCharge()
        {
            var guardian = CreateRuinsTrial(CreatePrismParty("moatail", true), "crystal-warden");
            Assert.That(guardian.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(guardian.CanTriggerPrismRelay, Is.True);
            Assert.That(guardian.TryAct(BattleAction.Defend).Success, Is.True);
            Assert.That(guardian.TryAct(BattleAction.Attack).Success, Is.True);
            Assert.That(guardian.CanTriggerPrismRelay, Is.False);
            Assert.That(guardian.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(guardian.PrismRelayUsed, Is.False);

            var final = CreateTargetingBattle(CreatePrismParty("moatail", true), "final-boss", BattleKind.FinalBoss);
            final.Wild.currentHp = 301;
            Assert.That(final.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(final.FinalStage, Is.EqualTo(FinalBossStage.Charging));
            int guard = final.BossGuard;
            Assert.That(final.CanTriggerPrismRelay, Is.False);
            Assert.That(final.TryAct(BattleAction.Skill).Success, Is.True);
            Assert.That(final.BossGuard, Is.EqualTo(guard));
            Assert.That(final.PrismRelayUsed, Is.False);
        }

        private PartyRoster CreatePrismParty(string learnerId, bool trained)
        {
            var party = new PartyRoster();
            Assert.That(party.TryAdd(new CreatureInstance(catalog["moss-lumi"], 1, true)), Is.True);
            var learner = new CreatureInstance(catalog[learnerId], 1, false) { knowsPrismRelay = trained };
            Assert.That(party.TryAdd(learner), Is.True);
            return party;
        }

        private BattleSession CreateTargetingBattle(PartyRoster party, string id = "wild-03", BattleKind kind = BattleKind.Wild)
        {
            var species = catalog[id];
            species.baseMaxHp = 500;
            species.baseDefense = 2;
            species.baseAttack = 14;
            return new BattleSession(party, catalog, new Inventory(), new CreatureInstance(species, 1, false), () => 0f, kind);
        }

        private BattleSession CreateRuinsTrial(PartyRoster party, string id)
        {
            var species = catalog[id];
            species.baseMaxHp = 5000;
            species.baseDefense = 2;
            species.baseAttack = id == "tidal-warden" ? 23 : 1;
            return new BattleSession(party, catalog, new Inventory(), new CreatureInstance(species, 1, false),
                () => 0f, BattleKind.Guardian);
        }
    }
}
