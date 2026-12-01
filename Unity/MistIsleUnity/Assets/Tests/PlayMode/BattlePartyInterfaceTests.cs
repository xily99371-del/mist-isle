using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using MistIsle.Creatures;
using MistIsle.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class BattlePartyInterfaceTests
    {
        private GameObject root;
        private GameSession session;
        private ChapterInterface ui;
        private Camera[] previousCameras;
        private string temporaryDirectory;
        private BattleSession battle;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            temporaryDirectory = Path.Combine(Path.GetTempPath(), "MistIsleBattleParty-" + Guid.NewGuid().ToString("N"));
            previousCameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
            root = new GameObject("IsolatedBattlePartyInterface");
            session = root.AddComponent<GameSession>();
            session.SaveDirectoryOverride = temporaryDirectory;
            yield return null;
            Assert.That(session.Saves.Path, Is.EqualTo(Path.Combine(temporaryDirectory, "chapter-01.json")));
            ui = root.GetComponent<ChapterInterface>();
            for (int index = 0; index < 6; index++)
                Assert.That(session.Party.TryAdd(new CreatureInstance(session.Catalog["moss-lumi"], 4, index == 0)
                    { nickname = "同行伙伴 " + (index + 1) }), Is.True);
            InstallBattle();
        }

        private void InstallBattle(string opponent = "wild-01", int level = 10, BattleKind kind = BattleKind.Wild)
        {
            battle = new BattleSession(session.Party, session.Catalog, session.Inventory,
                new CreatureInstance(session.Catalog[opponent], level, false), () => 0f, kind);
            typeof(GameSession).GetProperty(nameof(GameSession.Battle)).SetValue(session, battle);
            session.SetPanel(GamePanel.Battle);
        }

        // Call the same presentation commands as the buttons, without claiming physical mouse-input coverage.
        private object Command(string name, params object[] args) => typeof(ChapterInterface)
            .GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, args);

        private T Selection<T>(string name) => (T)typeof(ChapterInterface)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui);

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (root != null) Object.Destroy(root);
            foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (!previousCameras.Contains(camera)) Object.Destroy(camera.gameObject);
            yield return null;
            if (!Directory.Exists(temporaryDirectory)) yield break;
            string allowed = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(temporaryDirectory);
            if (!full.StartsWith(allowed, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(full).StartsWith("MistIsleBattleParty-", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to remove a directory outside this test's temporary save folder.");
            Directory.Delete(full, true);
        }

        [UnityTest]
        public IEnumerator EveryReserveCanBeChosenAndCancelLeavesTheActionAndDeploymentUntouched()
        {
            var deployed = session.Party.Deployed.ToArray();
            var actor = battle.CurrentActor;
            int[] hp = session.Party.Members.Select(companion => companion.currentHp).ToArray();
            for (int index = 3; index < 6; index++)
            {
                Command("OpenBattleParty");
                Command("SelectBattleIncoming", session.Party.Members[index].instanceId);
                Assert.That(Selection<string>("battleIncomingId"), Is.EqualTo(session.Party.Members[index].instanceId));
                Assert.That(Command("CanConfirmBattleParty"), Is.True);
                Command("CancelBattleParty");
                Assert.That(Selection<bool>("battlePartyOpen"), Is.False);
                Assert.That(battle.CurrentActor, Is.SameAs(actor));
                CollectionAssert.AreEqual(deployed, session.Party.Deployed);
                CollectionAssert.AreEqual(hp, session.Party.Members.Select(companion => companion.currentHp).ToArray());
            }
            Command("OpenBattleParty");
            Command("SelectBattleIncoming", session.Party.Members[5].instanceId);
            Command("ConfirmBattleParty");
            Assert.That(session.Party.Deployed[0], Is.SameAs(session.Party.Members[5]));
            Assert.That(battle.CurrentActor, Is.SameAs(session.Party.Members[1]));
            Assert.That(Selection<bool>("battlePartyOpen"), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SelectorOffersAFaintedSlotAndRejectsAnotherLivingActorsSlot()
        {
            session.Party.Members[1].currentHp = 0;
            InstallBattle();
            Command("OpenBattleParty");
            string actorId = battle.CurrentActor.instanceId;
            Command("SelectBattleOutgoing", session.Party.Members[2].instanceId);
            Assert.That(Selection<string>("battleOutgoingId"), Is.EqualTo(actorId));
            Command("SelectBattleOutgoing", session.Party.Members[1].instanceId);
            Assert.That(Selection<string>("battleOutgoingId"), Is.EqualTo(session.Party.Members[1].instanceId));
            Command("SelectBattleIncoming", session.Party.Members[4].instanceId);
            Command("ConfirmBattleParty");
            Assert.That(session.Party.Deployed[1], Is.SameAs(session.Party.Members[4]));
            Assert.That(session.Party.Deployed.Count, Is.EqualTo(3));
            Assert.That(battle.CurrentActor, Is.SameAs(session.Party.Members[2]));
            yield return null;
        }

        [UnityTest]
        public IEnumerator OneDeployedCompanionStillAllowsChoosingTheSixthOfFiveReserves()
        {
            Assert.That(session.Party.TrySetDeployment(new[] { session.Party.Members[0].instanceId }, out _), Is.True);
            InstallBattle();
            Command("OpenBattleParty");
            Command("SelectBattleIncoming", session.Party.Members[5].instanceId);
            Assert.That(Command("CanConfirmBattleParty"), Is.True);
            Command("ConfirmBattleParty");
            CollectionAssert.AreEqual(new[] { session.Party.Members[5] }, session.Party.Deployed);
            Assert.That(battle.CurrentActor, Is.SameAs(session.Party.Members[5]));
            yield return null;
        }

        [UnityTest]
        public IEnumerator StaleSelectionClosesAfterTheActorChangesOrTheBattleEnds()
        {
            Command("OpenBattleParty");
            Command("SelectBattleIncoming", session.Party.Members[5].instanceId);
            battle.TryAct(BattleAction.Defend);
            Command("RefreshBattlePartySelection", battle);
            Assert.That(Selection<bool>("battlePartyOpen"), Is.False);
            Command("OpenBattleParty");
            Assert.That(Selection<bool>("battlePartyOpen"), Is.True);
            battle.TryAct(BattleAction.Flee);
            Command("RefreshBattlePartySelection", battle);
            Assert.That(Selection<bool>("battlePartyOpen"), Is.False);
            Assert.That(battle.Outcome, Is.EqualTo(BattleOutcome.Escaped));
            yield return null;
        }

        [UnityTest]
        public IEnumerator AGuardianPromptShowsRealFirstStrikeAndControlsBeforeStartingTheActorsResponse()
        {
            InstallBattle("glowglade-warden", 1, BattleKind.Guardian);
            Assert.That(Command("ReactionPrompt", battle), Is.Null);
            foreach (var companion in session.Party.Deployed)
                Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True, companion.nickname);

            var actor = battle.CurrentActor;
            var plan = battle.ReactionPlan;
            int sequence = battle.ActionSequence;
            string prompt = (string)Command("ReactionPrompt", battle);
            Assert.That(prompt, Does.Contain("首击锁定落点").And.Contain("红光")
                .And.Contain("靠近守卫").And.Contain("A / D").And.Contain("Space 翻滚").And.Contain("F 近身防反"));

            yield return new WaitForSecondsRealtime(plan.Hits[0].ImpactTime + .05f);
            Assert.That(Command("ReactionPrompt", battle), Is.EqualTo(prompt));
            Assert.That(Selection<BattleSession>("reactingBattle"), Is.Null);
            Assert.That(battle.CurrentActor, Is.SameAs(actor));
            Assert.That(battle.ActionSequence, Is.EqualTo(sequence));

            Command("StartReaction", battle);
            Assert.That(Selection<CreatureInstance>("reactingCompanion"), Is.SameAs(actor));
            Assert.That(Selection<BattleReactionPlan>("reactionPlan"), Is.SameAs(plan));
            Assert.That(Command("ReactionPrompt", battle), Is.Null);
            Assert.That(battle.ActionSequence, Is.EqualTo(sequence));

            InstallBattle("crystal-warden", 1, BattleKind.Guardian);
            foreach (var companion in session.Party.Deployed)
                Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True, companion.nickname);
            Assert.That(Command("ReactionPrompt", battle), Does.Contain("首击横扫").And.Contain("翻滚穿过"));
            Assert.That(battle.TryAct(BattleAction.Defend).Success, Is.True);
            Assert.That(Command("ReactionPrompt", battle), Is.Null, "Only the targeted companion can respond to this strike.");
        }

        [UnityTest]
        public IEnumerator AGuardBreakShowsFlankAndStrikeControlsUntilTheFollowUpIsSpent()
        {
            InstallBattle("crystal-warden", 1, BattleKind.Guardian);
            Assert.That(Command("FollowUpPrompt", battle), Is.Null);
            battle.Wild.currentHp = 2000;
            for (int action = 0; action < 12 && !battle.CanFollowUp; action++)
                Assert.That(battle.TryAct(BattleAction.Attack).Success, Is.True);
            Assert.That(battle.CanFollowUp, Is.True);

            var actor = battle.CurrentActor;
            int sequence = battle.ActionSequence;
            int opponentHp = battle.Wild.currentHp;
            string prompt = (string)Command("FollowUpPrompt", battle);
            Assert.That(prompt, Does.Contain("A / D").And.Contain("侧翼").And.Contain("破绽").And.Contain("F 或 Space"));

            yield return null;
            Assert.That(Command("FollowUpPrompt", battle), Is.EqualTo(prompt));
            Assert.That(Selection<BattleSession>("followUpBattle"), Is.Null);
            Assert.That(battle.CurrentActor, Is.SameAs(actor));
            Assert.That(battle.ActionSequence, Is.EqualTo(sequence));
            Assert.That(battle.Wild.currentHp, Is.EqualTo(opponentHp));
            Assert.That(battle.TryAct(BattleAction.FollowUp, followUpHits: 2).Success, Is.True);
            Assert.That(battle.ActionSequence, Is.EqualTo(sequence + 1));
            Assert.That(Command("FollowUpPrompt", battle), Is.Null);
        }

        [UnityTest]
        public IEnumerator ASessionSkillShowsDamageAtImpactAndThenTheOpponentsResponse()
        {
            var actor = session.Party.Members[0];
            actor.speciesId = "moatail";
            actor.currentHp = CreatureInstance.MaxHp(session.Catalog[actor.speciesId], actor.level) - 20;
            Assert.That(session.Party.TrySetDeployment(new[] { actor.instanceId }, out _), Is.True);
            InstallBattle();
            yield return null;

            var opponent = battle.Wild;
            int actorHpBefore = actor.currentHp;
            int opponentHpBefore = opponent.currentHp;
            BattleActionPresentation played = null;
            void OnPresented(BattleActionPresentation presentation) => played = presentation;
            session.BattleActionPresented += OnPresented;
            session.Act(BattleAction.Skill);
            session.BattleActionPresented -= OnPresented;

            Assert.That(played, Is.Not.Null);
            Assert.That(played.Action, Is.EqualTo(BattleAction.Skill));
            Assert.That(played.SkillName, Is.EqualTo("潮汐"));
            Assert.That(played.Sequence, Is.EqualTo(battle.ActionSequence));
            var healing = played.Effects.Single(effect => effect.Kind == BattleEffectKind.Heal && effect.TargetInstanceId == actor.instanceId);
            var skillHit = played.Effects.Single(effect => effect.Kind == BattleEffectKind.Damage && effect.TargetInstanceId == opponent.instanceId);
            var response = played.Effects.Single(effect => effect.Kind == BattleEffectKind.Damage && effect.TargetInstanceId == actor.instanceId);
            Assert.That(skillHit.SourceInstanceId, Is.EqualTo(actor.instanceId));
            Assert.That(response.SourceInstanceId, Is.EqualTo(opponent.instanceId));
            Assert.That(opponent.currentHp, Is.EqualTo(opponentHpBefore - skillHit.Amount));
            Assert.That(actor.currentHp, Is.EqualTo(actorHpBefore + healing.Amount - response.Amount));
            Assert.That(ui.BattleEffectsBusy, Is.True);
            Assert.That(ui.PresentationPhase, Is.EqualTo(BattlePresentationPhase.Windup));
            Assert.That(ui.DisplayedBattleHp(opponent), Is.EqualTo(opponentHpBefore));
            Assert.That(ui.DisplayedBattleHp(actor), Is.EqualTo(actorHpBefore));

            bool sawSkillBeforeResponse = false;
            float deadline = Time.realtimeSinceStartup + 4f;
            while (ui.BattleEffectsBusy && Time.realtimeSinceStartup < deadline)
            {
                if (ui.DisplayedBattleHp(opponent) == opponent.currentHp && ui.DisplayedBattleHp(actor) == actorHpBefore + healing.Amount)
                    sawSkillBeforeResponse = true;
                yield return null;
            }
            Assert.That(sawSkillBeforeResponse, Is.True, "The opponent's response appeared before the skill impact could be read.");
            Assert.That(ui.BattleEffectsBusy, Is.False);
            Assert.That(ui.PresentationPhase, Is.EqualTo(BattlePresentationPhase.Idle));
            Assert.That(ui.DisplayedBattleHp(opponent), Is.EqualTo(opponent.currentHp));
            Assert.That(ui.DisplayedBattleHp(actor), Is.EqualTo(actor.currentHp));
        }
    }
}
