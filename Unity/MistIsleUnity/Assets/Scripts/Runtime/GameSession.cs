using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.Player;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public enum GamePanel { Title, Starter, Explore, Dialogue, Campfire, Watcher, Party, Storage, Journal, Battle, Ending, Shop, WorldMap,
        CenterReveal, CenterNursery, CenterTraining, CenterCollection, NoticeBoard, Backpack }

    public sealed partial class GameSession : MonoBehaviour
    {
        public Dictionary<string, CreatureSpecies> Catalog { get; private set; }
        public List<CampfireRecipe> Recipes { get; private set; }
        public Inventory Inventory { get; private set; } = new Inventory();
        public PartyRoster Party { get; private set; } = new PartyRoster();
        public CompanionStorage Storage { get; private set; } = new CompanionStorage();
        public WorldSaveData Progress { get; private set; } = new WorldSaveData();
        public GamePanel Panel { get; private set; } = GamePanel.Title;
        public BattleSession Battle { get; private set; }
        public event Action<BattleActionPresentation> BattleActionPresented;
        public ChapterSaveStore Saves { get; private set; }
        public CoastalWorldLayout World { get; private set; }
        public string DialogueTitle { get; private set; }
        public string DialogueText { get; private set; }
        public string Toast { get; private set; }
        public float ToastUntil { get; private set; }
        public GamePanel ToastPanel { get; private set; }
        public string RoomName => World == null ? "海岸营地" : World.GetRoomName(Progress.roomId);
        public string Objective => opening != null && opening.Objective != null ? opening.Objective
            : Progress.roomId == "lighthouse-0" && World != null ? LighthouseObjective()
            : CurrentRouteObjective();

        private const float WorldInteractionRadius = 1.8f;
        private TopDownPlayerMotor motor;
        private PlayerInteractionSensor sensor;
        private CoastalCamera follow;
        private Action afterDialogue;
        private string encounterId;
        private SpriteRenderer guardianBattleSprite;
        private AudioSource music;
        private float autosaveAt;
        public string SaveDirectoryOverride { get; set; }
        private GamePanel previousPanel;
        private static readonly string[] RegionIds = { "camp", "coast", "glowglade", "tidal", "crystal", "lighthouse" };

        private void Start()
        {
            Catalog = GameCatalog.CreateSpecies();
            var authored = Resources.LoadAll<CreatureSpecies>("Data/Species");
            foreach (var species in authored) Catalog[species.speciesId] = species;
            // Display-only canon update: stable id, art and old creature instances are preserved.
            Catalog["crystal-warden"].displayName = "棱晶蛇王";
            Recipes = GameCatalog.CreateRecipes();
            var authoredRecipes = Resources.LoadAll<CampfireRecipe>("Data/Recipes");
            if (authoredRecipes.Length > 0) Recipes = new List<CampfireRecipe>(authoredRecipes);
            Saves = new ChapterSaveStore(SaveDirectoryOverride ?? Environment.GetEnvironmentVariable("MIST_ISLE_SAVE_DIRECTORY"));
            World = DesignPackWorldBuilder.Build(transform, HandleWorldAction, id => !NodeAvailable(id));
            tideFerry = GetComponentInChildren<DesignPackTideFerry>();
            lighthouse = GetComponentInChildren<DesignPackLighthouseScene>();
            companionCenter = GetComponentInChildren<DesignPackCompanionCenter>();
            RefreshLighthouseProgress();
            CreatePlayer();
            lighthouse.WatchTraveler(motor.transform);
            GetComponentInChildren<DesignPackCampEastTrail>(true)?.WatchTraveler(motor.transform,
                () => Panel == GamePanel.Explore && Progress.roomId == "camp-0");
            GetComponentInChildren<DesignPackWorldConsequences>(true)?.WatchGuardian(motor.transform,
                World.GetActor(DesignPackForestGeometry.Guardian), () => Panel == GamePanel.Explore && Progress.roomId == "glowglade-0");
            GetComponentInChildren<DesignPackRuinsComposition>(true)?.WatchTideShallows(motor.transform,
                World.GetActor("tidal-warden"), () => Panel == GamePanel.Explore && Progress.roomId == "tidal-0");
            DesignPackEncounterZone.Install(this, transform);
            CreateCamera();
            opening = gameObject.AddComponent<OpeningDirector>();
            opening.Initialize(this);
            gameObject.AddComponent<ChapterInterface>().Session = this;
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = .22f;
            ChangeRoom("camp-0", false);
            SetPanel(GamePanel.Title);
            autosaveAt = Time.unscaledTime + 30f;
        }

        private void CreatePlayer()
        {
            var player = new GameObject("Traveler", typeof(Rigidbody2D), typeof(CapsuleCollider2D));
            player.transform.SetParent(transform, false);
            var collider = player.GetComponent<CapsuleCollider2D>();
            collider.size = new Vector2(.52f, .34f);
            collider.offset = new Vector2(0, .17f);
            collider.direction = CapsuleDirection2D.Horizontal;
            var material = new PhysicsMaterial2D("TravelerFrictionless") { friction = 0f, bounciness = 0f };
            collider.sharedMaterial = material;
            motor = player.AddComponent<TopDownPlayerMotor>();
            sensor = player.AddComponent<PlayerInteractionSensor>();
            sensor.Configure(LayerMask.NameToLayer("Interactable") >= 0 ? LayerMask.GetMask("Interactable") : Physics2D.AllLayers, WorldInteractionRadius);
            var visual = new GameObject("TravelerSprite", typeof(SpriteRenderer));
            visual.transform.SetParent(player.transform, false);
            var sprite = visual.GetComponent<SpriteRenderer>();
            var artwork = CharacterSpritePack.Load("Traveler");
            var frames = artwork.Frames;
            sprite.sharedMaterial = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var animation = player.AddComponent<TravelerPresentation>();
            animation.WalkFps = artwork.FramesPerSecond;
            animation.Down = frames.Take(4).ToArray();
            animation.Left = frames.Skip(4).Take(4).ToArray();
            animation.Right = frames.Skip(8).Take(4).ToArray();
            animation.Up = frames.Skip(12).Take(4).ToArray();
            sprite.sprite = frames[0];
            CharacterSpritePack.FitSceneScale(sprite, frames[0]);
        }

        private void CreateCamera()
        {
            var camera = Camera.main;
            if (camera == null) camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 5.6f;
            camera.backgroundColor = new Color(.19f, .28f, .32f);
            follow = camera.gameObject.AddComponent<CoastalCamera>();
            follow.Target = motor.transform;
            follow.GuardianSubjects = GameCatalog.GuardianIds.Concat(new[] { "final-boss" })
                .Select(id => World.GetActor(id)?.GetComponentInChildren<SpriteRenderer>(true))
                .Where(renderer => renderer != null).ToArray();
        }

        private void Update()
        {
            if (Catalog == null) return;
            if (activeWorkbench != null && !AtShiguangWorkbench) { ClosePanel(); return; }
            UpdateCompanionCenter();
            if (Panel == GamePanel.CenterReveal) { UpdateCenterReveal(); return; }
            if (Panel == GamePanel.Ending) { UpdateLighthouseEnding(); return; }
            if (IsWorldInputPaused)
            {
                Progress.playSeconds += Time.unscaledDeltaTime;
                if (Input.GetKeyDown(KeyCode.F5)) Save();
                return;
            }
            if (Panel == GamePanel.WorldMap && Input.GetKeyDown(KeyCode.M)) { SetPanel(GamePanel.Explore); return; }
            if (Panel == GamePanel.Backpack && Input.GetKeyDown(KeyCode.B)) { ClosePanel(); return; }
            RefreshDesignNodes();
            if (Panel == GamePanel.Dialogue && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            { AdvanceDialogue(); return; }
            if (Panel != GamePanel.Title && Panel != GamePanel.Starter) Progress.playSeconds += Time.unscaledDeltaTime;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (Panel == GamePanel.Explore) OpenParty();
                else if (Panel == GamePanel.Dialogue) AdvanceDialogue();
                else if (Panel != GamePanel.Battle && Panel != GamePanel.Starter && Panel != GamePanel.Title) ClosePanel();
            }
            if (Panel == GamePanel.Explore)
            {
                if (Input.GetKeyDown(KeyCode.Tab)) OpenParty();
                if (Input.GetKeyDown(KeyCode.J)) SetPanel(GamePanel.Journal);
                if (Input.GetKeyDown(KeyCode.M)) SetPanel(GamePanel.WorldMap);
                if (Input.GetKeyDown(KeyCode.B) && Panel == GamePanel.Explore) SetPanel(GamePanel.Backpack);
                if (Input.GetKeyDown(KeyCode.F5)) Save();
                if (Time.unscaledTime > autosaveAt)
                {
                    Save(false);
                    autosaveAt = Time.unscaledTime + 30f;
                }
            }
        }

        public void NewJourney()
        {
            try { Saves.ArchiveBeforeNewJourney(); }
            catch (Exception ex) { Notify("旧进度备份失败，已保留原存档：" + ex.Message); return; }
            FinishDesignReveal();
            Progress = new WorldSaveData();
            Party = new PartyRoster();
            Inventory = new Inventory();
            Inventory.Add(ShopCatalog.CurrencyItemId, 24);
            World.ResetCollected(_ => false);
            World.ResetFields(_ => false);
            RestoreDesignObjects();
            Storage = new CompanionStorage();
            opening.Begin();
        }

        public void ChooseStarter(string id)
        {
            if (Panel != GamePanel.Starter || !string.IsNullOrEmpty(Progress.selectedStarterSpeciesId)) return;
            if (!Catalog.TryGetValue(id, out var species) || !species.isStarterSpecies) return;
            Party.TryAdd(new CreatureInstance(species, 3, true));
            Progress.selectedStarterSpeciesId = id;
            Discover(id);
            opening.OnChosen(id);
        }

        public void ContinueJourney()
        {
            if (!Saves.TryLoad(Catalog, out var loaded, out var message)) { Notify(message); return; }
            if (loaded.roster.Count == 0 && (loaded.openingStage <= 0 || loaded.openingStage > (int)OpeningStage.ChooseCompanion))
            { Notify("存档没有有效伙伴，原文件已保留。可选择新旅程并自动备份。 "); return; }
            FinishDesignReveal();
            Progress = loaded;
            Storage = new CompanionStorage(loaded.storedRoster);
            Party = new PartyRoster();
            foreach (var creature in loaded.roster) Party.TryAdd(creature);
            if (loaded.deployedIds.Count > 0) Party.TrySetDeployment(loaded.deployedIds, out _);
            TrackAdoptedSpecies();
            Inventory = new Inventory();
            for (int i = 0; i < Math.Min(loaded.inventoryItemIds.Count, loaded.inventoryCounts.Count); i++)
                if (!string.IsNullOrEmpty(loaded.inventoryItemIds[i]) && loaded.inventoryCounts[i] > 0)
                    Inventory.Add(loaded.inventoryItemIds[i], loaded.inventoryCounts[i]);
            World.ResetCollected(id => !NodeAvailable(id));
            RestoreDesignObjects();
            if (!ChangeRoom(Progress.roomId, false)) ChangeRoom("camp-0", false);
            RestoreSavedMapPosition();
            follow.Snap();
            SetPanel(GamePanel.Explore);
            opening.Restore();
            if (!string.IsNullOrEmpty(Progress.pendingStoryId) && (OpeningPhase == OpeningStage.Complete
                || (CompanionCenterUnlocked && Progress.pendingStoryId == CampNoticeId)))
                ObserveDesignStory(Progress.pendingStoryId);
            if (Panel == GamePanel.Explore) TryBeginCenterReveal();
            Notify(message);
        }

        public void SetPanel(GamePanel panel)
        {
            if (panel != GamePanel.Dialogue) FinishDesignReveal();
            if (panel != GamePanel.Dialogue) EndGuardianIntroduction();
            if (panel != GamePanel.Campfire) activeWorkbench = null;
            if (Panel == GamePanel.Battle && panel != GamePanel.Battle && guardianBattleSprite != null)
            {
                guardianBattleSprite.forceRenderingOff = false;
                guardianBattleSprite = null;
            }
            if (Panel != GamePanel.Battle && panel == GamePanel.Battle && Battle != null && Battle.Kind != BattleKind.Wild)
            {
                guardianBattleSprite = World.GetActor(encounterId)?.GetComponentInChildren<SpriteRenderer>(true);
                if (guardianBattleSprite != null) guardianBattleSprite.forceRenderingOff = true;
            }
            Panel = panel;
            if (motor != null) motor.InputEnabled = panel == GamePanel.Explore && !IsWorldInputPaused;
            if (sensor != null) sensor.InputEnabled = panel == GamePanel.Explore && !IsWorldInputPaused;
            if (panel != GamePanel.Explore && motor != null) motor.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        }

        public void ClosePanel()
        {
            if (Panel == GamePanel.CenterReveal) { FinishCenterReveal(); return; }
            if (Panel == GamePanel.Ending)
            {
                follow.ClearFocus();
                sensor.SuppressInteraction();
            }
            if (Panel == GamePanel.Dialogue) { AdvanceDialogue(); return; }
            var callback = afterDialogue;
            afterDialogue = null;
            SetPanel(GamePanel.Explore);
            callback?.Invoke();
        }

        public void Say(string title, string text, Action afterward = null)
        {
            string speaker = title.Contains("拾光") ? "shiguang" : title.Contains("Watcher") ? "watcher" : title == "旅人" ? "traveler" : "narrator";
            var pages = text.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries).Select(words => new StoryLine(speaker, words)).ToArray();
            SayPages(pages, afterward);
            if (speaker == "narrator") DialogueTitle = title;
        }

        public void Notify(string text)
        {
            Toast = text;
            ToastPanel = Panel;
            ToastUntil = Time.unscaledTime + 5f;
        }

        public void HandleWorldAction(string kind, string id)
        {
            if (Panel != GamePanel.Explore || IsWorldInputPaused) return;
            if (opening.HandleInteraction(kind, id)) return;
            PlaySound(kind == "resource" ? "pickup" : "interact");
            if (HandleDesignAction(kind, id)) return;
            switch (kind)
            {
                case "exit": ChangeRoom(id, true, enteringFromRoomId: Progress.roomId); break;
                case "npc":
                    if (id == "watcher") SetPanel(GamePanel.Watcher);
                    else Say("拾光 · 捕获引导", "削弱野生伙伴后使用共鸣胶囊，或者试着投喂莓果点心。观察它的偏好，失败也能积累了解。\n\n旅队最多六只，最多三只参与战斗。未选择的初始伙伴，可在完成区域探索后通过营地的伙伴重逢获得。\n\n" + Objective);
                    break;
                case "campfire": SetPanel(GamePanel.Campfire); break;
                case "resource":
                    if (Progress.collectedNodeIds.Contains(id)) return;
                    string item = id.Split('-')[0];
                    Inventory.Add(item, 2);
                    Progress.collectedNodeIds.Add(id);
                    World.SetCollected(id);
                    Notify("拾取 " + GameCatalog.ItemName(item) + " ×2");
                    opening.CheckIngredients();
                    Save(false);
                    break;
                case "encounter": StartEncounter(id, BattleKind.Wild); break;
                case "guardian":
                    if (Progress.seals.HasSeal(id)) Say("封印已解除", "这里的守卫已经认可了你。继续前进吧。 ");
                    else StartEncounter(id, BattleKind.Guardian);
                    break;
                case "boss":
                    if (!Progress.seals.CanEnterLighthouse) Say("四印之门", "需要四枚区域封印，灯塔的入口才能开启。 ");
                    else if (Progress.chapterCompleted) Say("雾散之后", "灯塔已经重新点亮。伙伴们仍在等待新的旅程。 ");
                    else StartEncounter("final-boss", BattleKind.FinalBoss);
                    break;
                case "field": UseFieldAbility(id); break;
                case "sign": Say("旅途手记", id); break;
            }
        }

        public bool ChangeRoom(string roomId, bool save, string enteringFromRoomId = null)
            => ChangeRoom(roomId, save, enteringFromRoomId, null);

        private bool ChangeRoom(string roomId, bool save, string enteringFromRoomId, WorldWaypoint waypoint)
        {
            if (IsWorldInputPaused) return false;
            if (string.IsNullOrEmpty(roomId) || !World.RoomIds.Contains(roomId)) roomId = "camp-0";
            string parentRoom = DesignPackCatalog.GetMap(roomId).RoomId;
            if (opening != null && !opening.CanTravel(parentRoom)) return false;
            if (roomId == DesignPackCompanionCenter.RoomId && !CompanionCenterUnlocked) return false;
            string region = parentRoom.Split('-')[0];
            if (roomId == "lighthouse-0" && !HasThreeSeals)
            { Say("三印仍未齐全", "灯塔通路需要森印、潮印与晶印。\n\n" + Objective); return false; }
            var connection = TravelConnection(enteringFromRoomId, roomId);
            bool hasArrival = waypoint == null
                ? TryRoomArrival(roomId, connection, out var spawn)
                : TrySafeMapPosition(roomId, waypoint.Arrival, out spawn) && spawn == waypoint.Arrival;
            if (!hasArrival)
            {
                Notify(waypoint == null ? "入口暂时被阻挡，请稍后再试。 " : "锚点落脚处暂时被阻挡，请稍后再试。");
                return false;
            }
            RememberMapDeparture(connection);
            Progress.roomId = roomId;
            PlaceTravelerFoot(spawn);
            if (connection != null || waypoint != null)
            {
                Vector2 facing = connection?.Facing ?? Vector2.down;
                motor.SetFacing(facing);
                motor.GetComponent<SpriteFrameAnimator>()?.Face(facing);
            }
            sensor?.SuppressInteraction();
            follow.Bounds = World.GetBounds(roomId);
            follow.WaypointLandmark = DesignPackWaypoints.ForRoom(roomId).FirstOrDefault()?.Position;
            follow.RevealLighthouseSummit = roomId == "lighthouse-0";
            follow.RevealRuinsGate = roomId == DesignPackRuinsInterior.RuinsRoom;
            follow.ClearFocus();
            follow.Snap();
            ChangeMusic(region);
            opening?.OnRoomEntered();
            if (!Progress.visitedMapIds.Contains(parentRoom)) Progress.visitedMapIds.Add(parentRoom);
            bool isDiscoverableInterior = roomId == DesignPackCompanionCenter.RoomId || DesignPackRuinsInterior.ForRoom(roomId) != null;
            if (isDiscoverableInterior && !Progress.visitedMapIds.Contains(roomId)) Progress.visitedMapIds.Add(roomId);
            nextCenterRefresh = 0f;
            if (save) { Notify(RoomName); Save(false); }
            return true;
        }

        private void PlaySound(string key)
        {
            var sound = Resources.Load<AudioClip>("Art/Audio/" + key);
            if (sound != null && music != null) music.PlayOneShot(sound, .35f);
        }

        private void ChangeMusic(string region)
        {
            if (music == null) return;
            string key = region == "camp" ? "camp" : region == "glowglade" ? "grove" : region == "lighthouse" ? "enemy" : "ruins";
            var clip = Resources.Load<AudioClip>("Art/Audio/" + key);
            if (clip != null && music.clip != clip) { music.clip = clip; music.Play(); }
        }

        private void StartEncounter(string id, BattleKind kind)
        {
            if (!Party.Members.Any(c => c.currentHp > 0)) { Say("伙伴需要休息", "回到营地找 Watcher，或在篝火旁恢复体力。 "); return; }
            encounterId = id;
            string speciesId = id;
            bool lesson = id == "tutorial-coast-crab" && !Progress.captureTutorialCompleted && OpeningPhase == OpeningStage.FirstEncounter;
            if (id == "tutorial-coast-crab") speciesId = "wild-03";
            string region = Progress.roomId.Split('-')[0];
            int index = Mathf.Max(0, Array.IndexOf(RegionIds, region) - 1);
            if (kind == BattleKind.Wild && id != "tutorial-coast-crab")
            {
                if (DesignPackCatalog.TryGetInteraction(id, out var node) && node.EncounterSpeciesIds.Length > 0)
                {
                    var candidates = node.EncounterSpeciesIds.Where(key => Catalog.ContainsKey(key) && Catalog[key].contentReady).ToArray();
                    if (candidates.Length == 0) { Notify("这片草丛暂时没有新的踪迹。 "); return; }
                    speciesId = candidates[UnityEngine.Random.Range(0, candidates.Length)];
                }
                else
                {
                int[][] pools = { new[] { 1, 2, 3 }, new[] { 4, 5, 6 }, new[] { 7, 8, 9 }, new[] { 10, 11 }, new[] { 11, 12 } };
                var pool = pools[Mathf.Clamp(index, 0, pools.Length - 1)];
                var candidates = pool.Select(n => "wild-" + n.ToString("00"))
                    .Where(key => Catalog.ContainsKey(key) && Catalog[key].contentReady).ToArray();
                if (candidates.Length == 0) candidates = Catalog.Values.Where(s => s.capturable && s.contentReady && s.speciesId.StartsWith("wild-"))
                    .Select(s => s.speciesId).ToArray();
                if (candidates.Length == 0) { Notify("这片区域暂时没有可遭遇的伙伴。 "); return; }
                speciesId = candidates[UnityEngine.Random.Range(0, candidates.Length)];
                }
            }
            if (!Catalog.TryGetValue(speciesId, out var species)) { Notify("这场遭遇的数据尚未就绪。 "); return; }
            Discover(speciesId);
            int level = lesson ? 1 : kind == BattleKind.Wild ? 2 + index * 2 : kind == BattleKind.Guardian ? 4 + index * 2 : 12;
            if (!lesson && kind == BattleKind.Wild && DesignPackCatalog.TryGetInteraction(id, out var encounterNode))
                level = UnityEngine.Random.Range(encounterNode.MinLevel, encounterNode.MaxLevel + 1);
            if (kind == BattleKind.Guardian) level = id == "glowglade-warden" ? 6 : id == "tidal-warden" ? 7 : id == "crystal-warden" ? 8 : 10;
            var wild = new CreatureInstance(species, level, false);
            Battle = new BattleSession(Party, Catalog, Inventory, wild, null, kind, level, lesson,
                CompanionCenterUnlocked ? Storage : null);
            if (id == DesignPackForestGeometry.Guardian) RefreshForestPassages();
            SetPanel(GamePanel.Battle);
        }

        public void Act(BattleAction action, string item = null, bool timed = false,
            IReadOnlyList<BattleReactionResponse> reactionResponses = null, int followUpHits = 0)
        {
            if (Battle == null || Panel != GamePanel.Battle) return;
            var actor = Battle.CurrentActor;
            string speciesId = actor?.speciesId;
            string skillName = Battle.CurrentSkillName;
            ElementType element = speciesId != null && Catalog.TryGetValue(speciesId, out var species)
                ? species.primaryElement : ElementType.Radiant;
            var before = BattleVisualSnapshot.Capture(Battle, Party, Catalog);
            var result = Battle.TryAct(action, item, timed, reactionResponses: reactionResponses, followUpHits: followUpHits);
            if (!result.Success) Notify(result.Message);
            else BattleActionPresented?.Invoke(new BattleActionPresentation(Battle, action,
                actor ?? Battle.AwakenedStarter, speciesId ?? Battle.AwakenedStarter?.speciesId, element, false, skillName, before));
        }

        public void SwapBattle(string outgoing, string incoming)
        {
            if (Battle == null) return;
            var actor = Battle.CurrentActor;
            string speciesId = actor?.speciesId;
            ElementType element = speciesId != null && Catalog.TryGetValue(speciesId, out var species)
                ? species.primaryElement : ElementType.Neutral;
            var before = BattleVisualSnapshot.Capture(Battle, Party, Catalog);
            var result = Battle.TrySwap(outgoing, incoming);
            if (!result.Success) Notify(result.Message);
            else BattleActionPresented?.Invoke(new BattleActionPresentation(Battle, BattleAction.Defend,
                actor, speciesId, element, true, before: before));
        }

        public void LeaveBattle()
        {
            if (Battle == null || Battle.Outcome == BattleOutcome.Ongoing) return;
            var outcome = Battle.Outcome;
            var kind = Battle.Kind;
            bool lesson = Battle.IsCaptureLesson;
            if (outcome == BattleOutcome.Captured) { Progress.captureTutorialCompleted = true; Discover(Battle.Wild.speciesId); }
            foreach (var member in Party.Members) Discover(member.speciesId);
            Battle = null;
            if (encounterId == DesignPackForestGeometry.Guardian && outcome != BattleOutcome.Victory)
                RefreshForestPassages();
            bool guardianVictory = outcome == BattleOutcome.Victory && kind == BattleKind.Guardian;
            if (!guardianVictory) SetPanel(GamePanel.Explore);
            if (guardianVictory)
            {
                bool firstSeal = !Progress.seals.HasSeal(encounterId);
                bool firstForestVictory = encounterId == DesignPackForestGeometry.Guardian
                    && Progress.roomId == "glowglade-0" && firstSeal;
                bool secondRuinsSeal = firstSeal && Progress.roomId == "tidal-0"
                    && ((encounterId == "crystal-warden" && Progress.seals.HasSeal("tidal-warden"))
                        || (encounterId == "tidal-warden" && Progress.seals.HasSeal("crystal-warden")));
                Progress.seals.RecordGuardianVictory(encounterId);
                RefreshDesignWorldConsequences();
                Inventory.Add("resonance-capsule", 3);
                Inventory.Add("berry-treat", 2);
                Inventory.Add(ShopCatalog.CurrencyItemId, 25);
                ObserveDesignStory("after:" + encounterId, frameTwinBridge: secondRuinsSeal,
                    frameForestReturn: firstForestVictory);
            }
            else if (outcome == BattleOutcome.Victory && kind == BattleKind.FinalBoss)
            {
                if (!Progress.chapterCompleted)
                {
                    Inventory.Add("observer-core", 1);
                    Inventory.Add("resonance-crystal", 1);
                    Inventory.Add("lighthouse-relic", 3);
                }
                Progress.chapterCompleted = true;
                RefreshDesignWorldConsequences();
                ObserveDesignStory("after:final-boss");
            }
            else if (outcome == BattleOutcome.Defeat && !TryReturnToLighthouseCamp())
            {
                ChangeRoom("camp-0", false);
                Recover(false);
                Say("Watcher · 归航之灯", "我把你们接回了营地。伙伴们已经恢复，也没有丢失收集到的物品。准备好了再出发吧。 ");
            }
            opening.OnBattleEnded(outcome, lesson);
            if (kind == BattleKind.Wild && !lesson && (outcome == BattleOutcome.Victory || outcome == BattleOutcome.Captured))
            { DepleteNode(encounterId, DesignPackCatalog.TryGetInteraction(encounterId, out var node) ? node.RespawnSeconds : 90); Inventory.Add(ShopCatalog.CurrencyItemId, 3); }
            Save(false);
        }

        private void Discover(string id)
        {
            if (!Progress.discoveredSpeciesIds.Contains(id)) Progress.discoveredSpeciesIds.Add(id);
        }

        public void Recover(bool showMessage = true)
        {
            foreach (var c in Party.Members) c.currentHp = CreatureInstance.MaxHp(Catalog[c.speciesId], c.level);
            if (AtLighthouseCampfire && !LighthouseCampPrepared) Progress.storyFlags.Add(LighthouseCampPreparedFlag);
            if (showMessage) Notify(AtLighthouseCampfire ? "伙伴已恢复。半山回返点已登记，旅程已保存。" :
                "伙伴们恢复了体力。沿途资源会随时间自然恢复。");
            Save(false);
        }

        public void Craft(CampfireRecipe recipe)
        {
            string stationRequirement = RecipeStationRequirement(recipe);
            if (stationRequirement != null) { Notify(stationRequirement); return; }
            if (CampfireExperiments.IsNotebookRecipe(recipe) && !CanCraftNotebookRecipe(recipe))
            { Notify("这份配方需要在篝火手记里解锁。"); return; }
            bool crafted = CraftingService.TryCraft(Inventory, recipe, out var reason);
            Notify(reason);
            if (crafted) { opening.OnCrafted(recipe.recipeId); Save(false); }
        }

        public void OpenParty() { previousPanel = Panel; SetPanel(GamePanel.Party); }
        public void ReturnFromParty() { SetPanel(previousPanel == GamePanel.Watcher ? GamePanel.Watcher : GamePanel.Explore); Save(false); }
        public void ToggleDeployment(CreatureInstance creature)
        {
            var ids = new List<string>(Party.DeployedIds);
            if (!ids.Remove(creature.instanceId)) ids.Add(creature.instanceId);
            if (!Party.TrySetDeployment(ids, out var reason)) Notify(reason);
            else Save(false);
        }

        public void Evolve(CreatureInstance creature)
        {
            if (GrowthRules.TryEvolve(creature, Catalog, out var target))
            { Discover(target.speciesId); opening.RefreshCompanion(); Notify("伙伴进化为 " + target.displayName + "！"); Save(false); }
            else Notify("进化需要达到物种要求的等级与亲密度。 ");
        }

        public void OpenStorage() { SetPanel(GamePanel.Storage); }
        public void Deposit(CreatureInstance creature)
        {
            if (Storage.TryDeposit(Party, creature.instanceId, out var reason))
            {
                if (Progress.followingCompanionId == creature.instanceId) Progress.followingCompanionId = FollowingCompanion?.instanceId;
                opening.RefreshCompanion();
                Save(false);
            }
            Notify(reason);
        }
        public void Withdraw(CreatureInstance creature)
        {
            if (Storage.TryWithdraw(Party, creature.instanceId, out var reason)) Save(false);
            Notify(reason);
        }

        private static (string record, string place, string clue, string reunion) StarterReunion(string id)
            => id switch
            {
                "moss-lumi" => (DesignPackNarrative.ForestHiddenClearing, "林地西侧的隐藏花圃",
                    "苔藓灵一直在照顾两盆快枯掉的幼苗。它想知道，老巡路人怎么让花圃的植株再次发芽。去林地西侧看看花圃的记录吧。",
                    "你给苔藓灵画出花圃留根和留种的做法。它把两盆幼苗挪到同一片光下，随后把自己的叶芽伸向你。它想和你去看看还有哪些地方可以重新长起来。"),
                "moatail" => ("M03_CISTERN_RECORD", "潮汐神殿的蓄水厅",
                    "沫尾兽天天等在岸边，想弄明白以前回程的小艇怎样在涨潮时靠岸。潮汐神殿蓄水厅的水位记录里应该有答案。",
                    "你用手指在湿沙上划出深槽和缓水湾。沫尾兽用尾尖补上一条折回岸边的水线。它在你脚旁停稳，等你一起去看那条路。"),
                "crystal-gecko" => ("M03_INDEX_RECORD", "晶灯室楼上的总索引",
                    "鸣晶蜥对着旧航单上的双棱纹回鸣了很久。去晶簇档案馆的晶灯室，上楼读一读总索引，看看守灯人怎样把信号送出海湾。",
                    "你把总索引里的双棱纹描给鸣晶蜥。它先敲两下木桌，听完你的回应，才转过身在门边等你。它也想把那些等回音的航单送出去。"),
                _ => default
            };

        private bool HasReunitedStarter(string id)
            => Progress.selectedStarterSpeciesId == id || Progress.storyFlags.Contains("reunited:" + id)
                || Party.Members.Concat(Storage.Members).Any(c => c.speciesId == id || c.speciesId == id + "-evolved");

        public string StarterReunionHint(string id)
        {
            var reunion = StarterReunion(id);
            if (reunion.record == null) return string.Empty;
            if (HasReunitedStarter(id)) return "已结伴";
            if (Progress.seals.Count < 2) return "取得两枚封印后可问拾光";
            return Progress.storyFlags.Contains(reunion.record) ? "已有线索，可以重逢" : "线索 · " + reunion.place;
        }

        public void ReuniteStarter(string id)
        {
            var reunion = StarterReunion(id);
            if (Panel != GamePanel.Watcher || reunion.record == null) return;
            if (HasReunitedStarter(id)) { Notify("这位伙伴已经结伴。"); return; }
            if (Progress.seals.Count < 2) { Notify("取得两枚封印后，拾光会带来伙伴的近况。"); return; }
            if (!Progress.storyFlags.Contains(reunion.record))
            {
                Say("拾光 · 伙伴近况", reunion.clue, () => SetPanel(GamePanel.Watcher));
                return;
            }
            if (Party.Count >= PartyRoster.Capacity)
            {
                Notify("旅队已经满员。可以请 Watcher 照护一位伙伴，再来邀请。");
                return;
            }
            Say(Catalog[id].displayName + " · 重逢", reunion.reunion, () =>
            {
                SetPanel(GamePanel.Watcher);
                if (HasReunitedStarter(id) || !Party.TryAdd(new CreatureInstance(Catalog[id], 5, false) { bond = 9 })) return;
                Discover(id);
                Progress.storyFlags.Add("reunited:" + id);
                Notify(Catalog[id].displayName + "加入了旅队。");
                Save(false);
            });
        }

        private void UseFieldAbility(string id)
        {
            if (Progress.completedFieldIds.Contains(id)) { Say("旧路新生", "这条支线已经探索过了。 "); return; }
            string required = id.Contains("tidal") || id.Contains("coast") ? "tide" : id.Contains("crystal") || id.Contains("lighthouse") ? "crystal" : "verdant";
            bool available = Party.Members.Any(c => {
                var s = Catalog[c.speciesId];
                return s.fieldAbilityId != null && (s.fieldAbilityId.Contains(required) ||
                    (required == "verdant" && s.primaryElement == ElementType.Verdant) ||
                    (required == "tide" && s.primaryElement == ElementType.Tide) ||
                    (required == "crystal" && s.primaryElement == ElementType.Crystal));
            });
            if (!available) { Say("伙伴探索能力", "这里需要" + (required == "tide" ? "引水" : required == "crystal" ? "共鸣" : "藤蔓生长") + "能力。收集不同伙伴后再回来吧，这条支线不影响主路。 "); return; }
            Progress.completedFieldIds.Add(id);
            World.OpenField(id);
            Inventory.Add("resonance-capsule", 2);
            Inventory.Add("pollen", 3);
            Say("伙伴打开了隐藏支路", "你们一起发现了遗留物资：共鸣胶囊 ×2、花粉 ×3。\n\n与伙伴的羁绊，让原本不可达的地方成为新的道路。 ");
            foreach (var c in Party.Members) c.bond += 5;
            Save(false);
        }

        public void Save(bool feedback = true)
        {
            if (Saves == null || (Party.Count == 0 && Progress.openingStage == 0)) return;
            TrackAdoptedSpecies();
            Progress.roster = new List<CreatureInstance>(Party.Members);
            Progress.storedRoster = new List<CreatureInstance>(Storage.Members);
            Progress.deployedIds = new List<string>(Party.DeployedIds);
            Progress.inventoryItemIds.Clear();
            Progress.inventoryCounts.Clear();
            foreach (var stack in Inventory.Entries) { Progress.inventoryItemIds.Add(stack.itemId); Progress.inventoryCounts.Add(stack.count); }
            Vector2 savePosition = IsFerryRiding ? tideFerry.SafeSavePosition : (Vector2)motor.transform.position;
            Progress.playerX = savePosition.x;
            Progress.playerY = savePosition.y;
            Progress.hasPosition = true;
            Progress.schemaVersion = WorldSaveData.CurrentSchemaVersion;
            if (!Saves.Save(Progress, out var error)) Notify(error);
            else if (feedback) Notify("旅程已保存。 ");
        }

        private void OnApplicationQuit() { if (Panel != GamePanel.Title && Panel != GamePanel.Starter && Panel != GamePanel.Battle) Save(false); }
        public string InteractionPrompt => Panel == GamePanel.Explore && sensor != null && sensor.Current != null ? "E · " + sensor.Current.InteractionPrompt : null;
        public void Quit() { Save(false); Application.Quit(); }
    }
}
