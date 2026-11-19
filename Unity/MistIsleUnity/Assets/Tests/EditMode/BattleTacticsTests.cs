using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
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
