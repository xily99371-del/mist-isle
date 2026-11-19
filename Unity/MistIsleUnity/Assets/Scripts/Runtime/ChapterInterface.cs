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
    // Presentation only: all mutations go through GameSession and the gameplay services.
    public sealed partial class ChapterInterface : MonoBehaviour
    {
        public GameSession Session;
        public int DrawnFrameCount { get; private set; }
        private GUIStyle title, heading, body, small, button, card, panel, accent, dialogueBody, dialogueName;
        private GUIStyle trialHeading, trialBody, trialSmall, growthLabel, trialGrowthLabel;
        private Texture2D dark, paper, selected, veil;
        private Font font;
        private Vector2 scroll;
        private GamePanel lastPanel;
        private readonly TitlePresentation titlePresentation = new TitlePresentation();
        private int starterSelection;
        private float panelOpenedAt;
        private float viewportScale;
        private Vector2 viewportOffset;
        private bool panelInitialized;
        private readonly Dictionary<string, Sprite> portraits = new Dictionary<string, Sprite>();
        private const float Width = 1280f, Height = 720f;
        private static readonly Color ink = new Color(.10f, .165f, .182f);
        private static readonly Color paleInk = new Color(.99f, .95f, .86f);

        private void Init()
        {
            font = Resources.Load<Font>("Art/Fonts/NotoSansSC");
            dark = Solid(new Color(.08f, .15f, .18f, .94f));
            paper = Solid(new Color(.96f, .94f, .86f, .97f));
            selected = Solid(new Color(.82f, .9f, .82f, .98f));
            veil = Solid(new Color(.04f, .10f, .15f, .56f));
            body = new GUIStyle(GUI.skin.label) { font = font, fontSize = 20, wordWrap = true, normal = { textColor = ink } };
            small = new GUIStyle(body) { fontSize = 16 };
            heading = new GUIStyle(body) { fontSize = 26, fontStyle = FontStyle.Bold };
            title = new GUIStyle(body) { fontSize = 62, fontStyle = FontStyle.Bold, normal = { textColor = new Color(.99f, .95f, .81f) } };
            accent = new GUIStyle(small) { normal = { textColor = paleInk } };
            dialogueBody = new GUIStyle(body) { fontSize = 23, normal = { textColor = paleInk } };
            dialogueName = new GUIStyle(heading) { fontSize = 24, normal = { textColor = new Color(.99f, .88f, .61f) } };
            trialHeading = new GUIStyle(heading) { fontSize = 29, normal = { textColor = new Color(1f, .94f, .75f) } };
            trialBody = new GUIStyle(body) { normal = { textColor = new Color(.96f, .96f, .88f) } };
            trialSmall = new GUIStyle(trialBody) { fontSize = 17 };
            growthLabel = new GUIStyle(small) {
                alignment = TextAnchor.MiddleLeft, padding = new RectOffset(0, 0, 0, 0), wordWrap = false
            };
            trialGrowthLabel = new GUIStyle(growthLabel) { normal = { textColor = trialSmall.normal.textColor } };
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 18, wordWrap = true, padding = new RectOffset(10, 10, 3, 3) };
            ApplyButtonAppearance(button, selected, paper);
            card = new GUIStyle(GUI.skin.box) { normal = { background = selected }, padding = new RectOffset(12,12,10,10) };
            panel = new GUIStyle(GUI.skin.box) { normal = { background = paper }, padding = new RectOffset(24,24,20,20) };
        }

        internal static void ApplyButtonAppearance(GUIStyle style, Texture2D resting, Texture2D highlighted)
        {
            foreach (var state in new[] { style.normal, style.active, style.onNormal, style.onActive })
            {
                state.background = resting;
                state.textColor = ink;
            }
            foreach (var state in new[] { style.hover, style.focused, style.onHover, style.onFocused })
            {
                state.background = highlighted;
                state.textColor = ink;
            }
        }

        private static Texture2D Solid(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private void OnGUI()
        {
            if (Session == null || Session.Catalog == null) return;
            if (Event.current.type == EventType.Repaint) DrawnFrameCount++;
            if (body == null) Init();
            Matrix4x4 previousMatrix = GUI.matrix;
            viewportScale = Mathf.Min(Screen.width / Width, Screen.height / Height);
            viewportOffset = new Vector2((Screen.width - Width * viewportScale) * .5f, (Screen.height - Height * viewportScale) * .5f);
            GUI.matrix = Matrix4x4.identity;
            if (viewportOffset.x > 0f)
            {
                GUI.DrawTexture(new Rect(0, 0, viewportOffset.x, Screen.height), Texture2D.blackTexture, ScaleMode.StretchToFill, false);
                GUI.DrawTexture(new Rect(Screen.width - viewportOffset.x, 0, viewportOffset.x, Screen.height), Texture2D.blackTexture, ScaleMode.StretchToFill, false);
            }
            if (viewportOffset.y > 0f)
            {
                GUI.DrawTexture(new Rect(0, 0, Screen.width, viewportOffset.y), Texture2D.blackTexture, ScaleMode.StretchToFill, false);
                GUI.DrawTexture(new Rect(0, Screen.height - viewportOffset.y, Screen.width, viewportOffset.y), Texture2D.blackTexture, ScaleMode.StretchToFill, false);
            }
            GUI.matrix = Matrix4x4.TRS(new Vector3(viewportOffset.x, viewportOffset.y, 0), Quaternion.identity, Vector3.one * viewportScale);
            if (!panelInitialized || lastPanel != Session.Panel)
            {
                panelInitialized = true;
                scroll = Vector2.zero;
                if (Session.Panel != GamePanel.Battle)
                {
                    revealedAwakening = null;
                    awakeningPortrait = null;
                }
                lastPanel = Session.Panel;
                panelOpenedAt = Time.unscaledTime;
                if (Session.Panel == GamePanel.Title) titlePresentation.Open(Session.Saves.Exists);
                if (Session.Panel == GamePanel.Starter)
                    starterSelection = Mathf.Max(0, Array.IndexOf(GameCatalog.StarterIds, Session.HighlightStarterId));
                if (Session.Panel == GamePanel.WorldMap)
                {
                    selectedMap = DesignPackCatalog.GetMap(Session.Progress.roomId).Index;
                    showCenterMap = Session.Progress.roomId == DesignPackCompanionCenter.RoomId;
                    shownChamber = DesignPackRuinsInterior.ForRoom(Session.Progress.roomId);
                }
            }
            if (Session.Panel == GamePanel.Title) DrawTitle();
            else if (Session.Panel == GamePanel.Starter) DrawStarters();
            else if (Session.Panel == GamePanel.CenterReveal) DrawCenterReveal();
            else if (Session.Panel == GamePanel.Ending) DrawEnding();
            else
            {
                DrawHud();
                switch (Session.Panel)
                {
                    case GamePanel.Dialogue: DrawDialogue(); break;
                    case GamePanel.Campfire: DrawCampfire(); break;
                    case GamePanel.Watcher: DrawWatcher(); break;
                    case GamePanel.Shop: DrawShop(); break;
                    case GamePanel.WorldMap: DrawWorldMap(); break;
                    case GamePanel.CenterNursery: DrawCenterNursery(); break;
                    case GamePanel.CenterTraining: DrawCenterTraining(); break;
                    case GamePanel.CenterCollection: DrawCenterCollection(); break;
                    case GamePanel.Party: DrawParty(); break;
                    case GamePanel.Storage: DrawStorage(); break;
                    case GamePanel.Journal: DrawJournal(); break;
                    case GamePanel.Battle: DrawBattle(); break;
                    default:
                        if (!string.IsNullOrEmpty(Session.InteractionPrompt))
                        {
                            GUI.DrawTexture(new Rect(420, 618, 440, 52), dark);
                            GUI.Label(new Rect(440, 630, 400, 32), Session.InteractionPrompt, accent);
                        }
                        break;
                }
            }
            if (Session.Panel != GamePanel.CenterReveal && Session.Panel != GamePanel.Ending
                && Time.unscaledTime < Session.ToastUntil && !string.IsNullOrEmpty(Session.Toast))
            {
                GUI.DrawTexture(new Rect(280, 8, 720, 56), dark);
                GUI.Label(new Rect(298, 18, 684, 42), Session.Toast, accent);
            }
            GUI.matrix = previousMatrix;
        }

        private void DrawTitle()
        {
            var mouse = new Vector2((Input.mousePosition.x - viewportOffset.x) / viewportScale,
                (Screen.height - Input.mousePosition.y - viewportOffset.y) / viewportScale);
            titlePresentation.Draw(Session, font, paper, selected, veil, mouse);
        }

        private void DrawStarters()
        {
            GUI.DrawTexture(new Rect(0, 0, Width, Height), veil);
            GUI.DrawTexture(new Rect(42, 66, 1196, 616), paper);
            DrawRule(new Rect(68, 87, 1144, 2), new Color(.73f, .58f, .33f));
            GUI.Label(new Rect(76, 108, 235, 35), "海岸营地 · 初次回应", small);
            GUI.Label(new Rect(330, 107, 860, 52), "第一位同行者", new GUIStyle(heading) { fontSize = 37 });
            GUI.Label(new Rect(333, 168, 850, 48), "拾光：它们都在等一个愿意倾听的人。先认识一下，再做决定吧。", body);
            DrawSpeaker("shiguang", new Rect(78, 192, 218, 307));
            GUI.Label(new Rect(84, 514, 230, 105), "“别急着比较强弱。\n看看谁愿意回应你。”", new GUIStyle(body) { fontSize = 19 });
            string[] ids = GameCatalog.StarterIds;
            string[] roles = { "草木 · 治疗与辅助", "潮汐 · 恢复与控制", "晶能 · 爆发与共鸣" };
            string[] notes = {
                "藤光为伙伴恢复生命，并用藤蔓缠绕对手。探索时，它能点亮隐藏标记、恢复藤蔓道路。",
                "潮汐回复体力、削弱对手的攻击。探索时，它能引水、平息火焰，唤醒沉睡的水路。",
                "晶能爆发积聚力量，造成集中的共鸣伤害。探索时，它能激活导体、破坏共鸣矿石。" };
            var input = Event.current;
            if (Time.unscaledTime - panelOpenedAt > .3f && input.type == EventType.KeyDown)
            {
                if (input.keyCode == KeyCode.LeftArrow || input.keyCode == KeyCode.A) { starterSelection = (starterSelection + 2) % 3; input.Use(); }
                else if (input.keyCode == KeyCode.RightArrow || input.keyCode == KeyCode.D) { starterSelection = (starterSelection + 1) % 3; input.Use(); }
                else if (input.keyCode == KeyCode.Return) { Session.ChooseStarter(ids[starterSelection]); input.Use(); }
                else if (input.keyCode == KeyCode.Escape) { Session.ClearStoryFocus(); Session.SetPanel(GamePanel.Explore); input.Use(); }
            }
            for (int i = 0; i < 3; i++)
            {
                float x = 337 + i * 289;
                bool focus = starterSelection == i;
                if (focus) DrawRule(new Rect(x + 24, 446, 218, 3), new Color(.72f, .51f, .24f));
                DrawCreature(ids[i], new Rect(x + 27, 232 + Mathf.Sin(Time.unscaledTime * 1.5f + i) * 3f, 217, 190), portrait: true);
                GUI.Label(new Rect(x + 2, 455, 266, 37), Session.Catalog[ids[i]].displayName,
                    new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter, normal = { textColor = focus ? new Color(.55f, .35f, .16f) : ink } });
                GUI.Label(new Rect(x + 2, 493, 266, 31), roles[i], new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
                if (GUI.Button(new Rect(x, 221, 273, 306), GUIContent.none, GUIStyle.none)) starterSelection = i;
            }
            DrawRule(new Rect(336, 536, 849, 1), new Color(.69f, .63f, .49f, .5f));
            GUI.Label(new Rect(340, 551, 820, 62), notes[starterSelection], small);
            GUI.Label(new Rect(340, 631, 533, 38), "未选择的伙伴，仍可在后续旅程中重逢。", small);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = Time.unscaledTime - panelOpenedAt > .3f;
            if (GUI.Button(new Rect(82, 618, 214, 45), "再看看其他伙伴", button))
            { Session.ClearStoryFocus(); Session.SetPanel(GamePanel.Explore); }
            if (GUI.Button(new Rect(917, 618, 271, 45), "确认 · 与" + Session.Catalog[ids[starterSelection]].displayName + "同行", button))
                Session.ChooseStarter(ids[starterSelection]);
            GUI.enabled = wasEnabled;
        }

        private void DrawHud()
        {
            GUI.DrawTexture(new Rect(18, 15, 730, 83), dark);
            DrawRule(new Rect(18, 15, 3, 83), new Color(.82f, .68f, .4f));
            GUI.Label(new Rect(36, 23, 680, 34), Session.RoomName, new GUIStyle(heading) { fontSize = 23, normal = { textColor = Color.white } });
            GUI.Label(new Rect(37, 61, 686, 32), Session.Objective, accent);
            GUI.DrawTexture(new Rect(1054, 18, 204, 80), dark);
            GUI.Label(new Rect(1074, 25, 165, 28), "区域封印  " + Session.Progress.seals.Count + " / 4", accent);
            if (Session.Panel == GamePanel.Explore && !Session.IsWorldInputPaused && GUI.Button(new Rect(1073, 59, 166, 30), "伙伴旅队 · Tab", button)) Session.OpenParty();
            if (Session.Panel == GamePanel.Explore && !string.IsNullOrEmpty(Session.TutorialHint))
            {
                GUI.DrawTexture(new Rect(20, 112, 601, 65), dark);
                GUI.Label(new Rect(38, 125, 566, 46), Session.TutorialHint, accent);
            }
            if (Session.Panel == GamePanel.Explore)
            {
                GUI.DrawTexture(new Rect(274, 679, 732, 32), dark);
                GUI.Label(new Rect(289, 684, 710, 26), "WASD 移动  E 交互  Tab 伙伴  J 图鉴  M 地图  F5 保存  ·  同行 " + Session.Party.Count + "/6", accent);
            }
        }

        private void BeginWindow(string label)
        {
            GUI.Box(new Rect(125, 120, 1030, 540), GUIContent.none, panel);
            GUI.Label(new Rect(154, 139, 920, 44), label, heading);
        }

        private void DrawDialogue()
        {
            bool hasSpeaker = DrawSpeaker(Session.DialogueSpeakerId, new Rect(38, 237, 260, 430));
            float left = hasSpeaker ? 310f : 91f;
            GUI.DrawTexture(new Rect(left, 460, 1189 - left, 207), dark);
            DrawRule(new Rect(left + 2, 460, 1185 - left, 2), new Color(.83f, .71f, .45f));
            GUI.Label(new Rect(left + 27, 473, 785, 35), Session.DialogueTitle, dialogueName);
            GUI.Label(new Rect(left + 29, 518, 1129 - left, 108), Session.DialogueText, dialogueBody);
            GUI.Label(new Rect(left + 29, 636, 620, 24), "Space / E · 继续", accent);
            int page = Mathf.Clamp(Session.DialoguePageIndex + 1, 1, Mathf.Max(1, Session.DialoguePageCount));
            GUI.Label(new Rect(971, 638, 70, 24), page + " / " + Mathf.Max(1, Session.DialoguePageCount), accent);
            if (GUI.Button(new Rect(1052, 620, 113, 36), page < Session.DialoguePageCount ? "继续  ›" : "回应  ›", button)) Session.AdvanceDialogue();
        }

        private void DrawCampfire()
        {
            BeginWindow("篝火 · 烹饪与共鸣合成");
            GUI.Label(new Rect(158, 192, 940, 62), InventoryLine(), small);
            for (int i = 0; i < Session.Recipes.Count; i++)
            {
                CampfireRecipe recipe = Session.Recipes[i];
                float y = 265 + i * 96;
                GUI.Box(new Rect(156, y, 966, 82), GUIContent.none, card);
                GUI.Label(new Rect(172, y + 7, 670, 32), recipe.displayName, body);
                GUI.Label(new Rect(172, y + 43, 690, 32), string.Join(" + ", recipe.ingredients.Select(v => GameCatalog.ItemName(v.itemId) + " ×" + v.amount)), small);
                if (GUI.Button(new Rect(902, y + 17, 200, 46), "制作 ×" + recipe.outputAmount, button)) Session.Craft(recipe);
            }
            if (GUI.Button(new Rect(160, 594, 250, 40), "休息并恢复伙伴", button)) Session.Recover();
            CloseButton();
        }

        private string InventoryLine() => string.Join("    ", Session.Inventory.Entries.Select(s => GameCatalog.ItemName(s.itemId) + " ×" + s.count));

        private void DrawWatcher()
        {
            BeginWindow("Watcher · 归航照护站");
            GUI.Label(new Rect(160, 208, 930, 75), "欢迎回来。让伙伴们休息一会儿吧。\n我会照料整个旅队；拾光会帮你了解野生伙伴与捕获方法。", body);
            if (GUI.Button(new Rect(160, 310, 420, 60), "恢复全部伙伴 · 免费", button)) Session.Recover();
            if (GUI.Button(new Rect(612, 310, 480, 60), "整理旅队与出战顺序", button)) Session.OpenParty();
            if (GUI.Button(new Rect(160, 377, 930, 40), "伙伴寄存 · 腾出随身位置，保留培养进度", button)) Session.OpenStorage();
            GUI.Label(new Rect(160, 405, 930, 42), "伙伴重逢 · 完成两枚封印后解锁", heading);
            string[] starters = { "moss-lumi", "moatail", "crystal-gecko" };
            for (int i = 0; i < starters.Length; i++)
            {
                string id = starters[i];
                if (GUI.Button(new Rect(160 + i * 316, 465, 296, 65), "拾光的线索 · " + Session.Catalog[id].displayName, button)) Session.ReuniteStarter(id);
            }
            CloseButton();
        }

        private void DrawParty()
        {
            BeginWindow("旅队 · 最多六位同行，三位出战");
            for (int i = 0; i < Session.Party.Members.Count; i++)
            {
                var c = Session.Party.Members[i];
                var species = Session.Catalog[c.speciesId];
                float x = 158 + (i % 2) * 487, y = 202 + (i / 2) * 124;
                GUI.Box(new Rect(x, y, 466, 114), GUIContent.none, card);
                DrawCreature(c.speciesId, new Rect(x + 7, y + 4, 92, 100));
                string starterStatus = c.isStarter ? (c.awakened ? " · 已超进化" : " · 初始伙伴") : "";
                GUI.Label(new Rect(x + 105, y + 6, 350, 32), species.displayName + "  Lv." + c.level + starterStatus, body);
                GUI.Label(new Rect(x + 105, y + 41, 350, 30), "HP " + c.currentHp + "/" + CreatureInstance.MaxHp(species, c.level)
                    + "   亲密 " + c.bond + "   " + ElementName(species.primaryElement) + "系" + (c.currentHp == 0 ? " · 需休息" : ""), small);
                if (GUI.Button(new Rect(x + 105, y + 77, 107, 32), Session.Party.DeployedIds.Contains(c.instanceId) ? "取消出战" : "加入出战", button)) Session.ToggleDeployment(c);
                bool following = Session.FollowingCompanion == c;
                bool enabledBefore = GUI.enabled;
                GUI.enabled = enabledBefore && !following;
                if (GUI.Button(new Rect(x + 217, y + 77, 112, 32), following ? "跟随中" : "设为跟随", button)) Session.SelectFollowingCompanion(c.instanceId);
                GUI.enabled = enabledBefore;
                if (species.evolutionTarget != null && GUI.Button(new Rect(x + 334, y + 77, 117, 32), "进化条件", button)) Session.Evolve(c);
            }
            GUI.Label(new Rect(160, 585, 700, 44), "出战顺序即行动顺序。替换伙伴会消耗战斗中的一次行动。", small);
            if (GUI.Button(new Rect(925, 600, 180, 40), "返回", button)) Session.ReturnFromParty();
        }

        private void DrawJournal()
        {
            BeginWindow("同行图鉴 · 属性、偏好与探索线索");
            var species = Session.Catalog.Values.Where(s => s.capturable).ToArray();
            scroll = GUI.BeginScrollView(new Rect(152, 196, 970, 390), scroll, new Rect(0, 0, 940, Mathf.Ceil(species.Length / 3f) * 146));
            for (int i = 0; i < species.Length; i++)
            {
                var s = species[i];
                float x = (i % 3) * 310, y = (i / 3) * 146;
                GUI.Box(new Rect(x, y, 300, 138), GUIContent.none, card);
                DrawCreature(s.speciesId, new Rect(x + 7, y + 10, 85, 100));
                GUI.Label(new Rect(x + 98, y + 11, 196, 33), s.displayName, body);
                GUI.Label(new Rect(x + 98, y + 49, 196, 80), (Session.Progress.discoveredSpeciesIds.Contains(s.speciesId) ? "已发现" : "尚未遇见") + " · " + ElementName(s.primaryElement) + "\n" + s.fieldLore, small);
            }
            GUI.EndScrollView();
            CloseButton();
        }

        private void DrawStorage()
        {
            BeginWindow("Watcher · 伙伴寄存");
            GUI.Label(new Rect(158, 187, 940, 40), "随身最多六只。初始伙伴始终同行；寄存保留等级、经验与亲密度。", small);
            int count = Session.Party.Count + Session.Storage.Members.Count;
            scroll = GUI.BeginScrollView(new Rect(154, 234, 970, 350), scroll, new Rect(0, 0, 942, count * 65));
            int row = 0;
            foreach (var c in Session.Party.Members.ToArray())
            {
                GUI.Label(new Rect(8, row * 65 + 8, 640, 42), "同行 · " + Session.Catalog[c.speciesId].displayName + "  Lv." + c.level, body);
                if (GUI.Button(new Rect(690, row * 65, 220, 48), c.isStarter ? "初始伙伴 · 同行" : "寄存", button) && !c.isStarter) Session.Deposit(c);
                row++;
            }
            foreach (var c in Session.Storage.Members.ToArray())
            {
                GUI.Label(new Rect(8, row * 65 + 8, 640, 42), "寄存 · " + Session.Catalog[c.speciesId].displayName + "  Lv." + c.level, body);
                if (GUI.Button(new Rect(690, row * 65, 220, 48), "接回旅队", button)) Session.Withdraw(c);
                row++;
            }
            GUI.EndScrollView();
            CloseButton();
        }

        private void DrawBattle()
        {
            var battle = Session.Battle;
            if (battle == null) return;
            if (DrawAwakeningReveal(battle)) return;
            RefreshBattlePartySelection(battle);
            if (battlePartyOpen) { DrawBattleParty(); return; }
            if (battle.FinalStage == FinalBossStage.Silence)
                DrawRule(new Rect(0, 0, Width, Height), new Color(.035f, .06f, .14f, .63f));
            bool trial = battle.Kind != BattleKind.Wild;
            Color trialColor = Color.white;
            string trialName = "野生遭遇";
            if (trial)
            {
                (trialName, trialColor) = GuardianTrial(battle.Wild.speciesId);
                DrawTrialFrame(trialColor);
            }
            else GUI.Box(new Rect(80, 118, 1120, 545), GUIContent.none, panel);
            GUIStyle battleBody = trial ? trialBody : body;
            GUIStyle battleSmall = trial ? trialSmall : small;
            GUIStyle battleHeading = trial ? trialHeading : heading;
            string encounterTitle = battle.Kind == BattleKind.FinalBoss
                ? battle.WildSpecies.displayName : trialName + " · " + battle.WildSpecies.displayName;
            GUI.Label(new Rect(108, 135, 1000, 45), encounterTitle, battleHeading);
            if (!string.IsNullOrEmpty(Session.TutorialHint))
                GUI.Label(new Rect(112, 181, 670, 44), Session.TutorialHint, new GUIStyle(small) { normal = { textColor = new Color(.53f, .36f, .15f) } });
            else if (battle.Outcome == BattleOutcome.Ongoing)
                DrawRuinsTrialHint(battle, trialColor);
            var opponentArea = battle.Kind == BattleKind.FinalBoss ? new Rect(748, 139, 422, 301) :
                trial ? new Rect(758, 155, 403, 283) : new Rect(830, 190, 245, 210);
            if (battle.FinalStage == FinalBossStage.Charging)
                DrawEchoRing(opponentArea, new Color(.94f, .55f, .21f), 1.3f);
            else if (battle.TideWaveIncoming)
                DrawEchoRing(opponentArea, trialColor, .60f);
            else if (battle.TideIsOpen || battle.CrystalIsOpen)
                DrawEchoRing(opponentArea, new Color(.99f, .89f, .62f), .42f);
            else if (trial) DrawEchoRing(opponentArea, trialColor, .17f);
            DrawCreature(battle.Wild.speciesId, opponentArea);
            GUI.Label(new Rect(840, trial ? 442f : 408f, 290, 36), battle.IsCaptureLesson
                ? "警戒 " + battle.Wild.currentHp + "/" + CreatureInstance.MaxHp(battle.WildSpecies, battle.Wild.level)
                : "Lv." + battle.Wild.level + "   HP " + battle.Wild.currentHp + "/" + CreatureInstance.MaxHp(battle.WildSpecies, battle.Wild.level), battleBody);
            if (trial)
            {
                var hp = new Rect(842, 477, 235, 4);
                DrawRule(hp, new Color(.27f, .33f, .34f));
                hp.width *= Mathf.Clamp01((float)battle.Wild.currentHp / CreatureInstance.MaxHp(battle.WildSpecies, battle.Wild.level));
                DrawRule(hp, trialColor);
            }
            GUI.Label(new Rect(840, trial ? 487f : 446f, 320, 28), "状态 · " + battle.WildStatus, battleSmall);
            for (int i = 0; i < Session.Party.DeployedIds.Count; i++)
            {
                string id = Session.Party.DeployedIds[i];
                var c = Session.Party.Members.FirstOrDefault(v => v.instanceId == id);
                if (c == null) continue;
                float x = 110 + i * 217;
                var companionArea = new Rect(x, 229, 135, 91);
                bool awakened = c == battle.AwakenedStarter;
                if (awakened) DrawEchoRing(companionArea, new Color(.29f, .62f, .92f), .7f);
                Color before = GUI.color;
                if (c.currentHp == 0) GUI.color = new Color(.62f, .65f, .75f, .66f);
                if (awakened) DrawAwakeningPortrait(c, companionArea);
                else DrawCreature(c.speciesId, companionArea);
                GUI.color = before;
                if (battle.CurrentActor == c) DrawRule(new Rect(x, 379, 177, 3), new Color(.77f, .54f, .23f));
                var species = Session.Catalog[c.speciesId];
                string affinity = battle.IsCrystalTrial ? " · " + ElementName(species.primaryElement) : "";
                GUI.Label(new Rect(x, 320, 210, 75), species.displayName + " Lv." + c.level + affinity
                    + "\nHP " + c.currentHp + "/" + CreatureInstance.MaxHp(species, c.level), battleSmall);
            }
            if (battle.Outcome == BattleOutcome.Victory || battle.Outcome == BattleOutcome.Captured)
            {
                DrawBattleGrowth(battle, trial);
                return;
            }
            GUI.Label(new Rect(110, 398, 650, 80), string.Join("\n", battle.Log.Skip(Mathf.Max(0, battle.Log.Count - 3))), battleSmall);
            if (battle.Outcome != BattleOutcome.Ongoing)
            {
                if (GUI.Button(new Rect(430, 544, 420, 65), "返回探索", button)) Session.LeaveBattle();
                return;
            }
            if (battle.FinalStage == FinalBossStage.Silence)
            {
                GUI.Label(new Rect(110, 486, 723, 43), "一切声音都消失了。唯有最初的羁绊，还在回应你。", battleHeading);
                if (GUI.Button(new Rect(410, 552, 460, 63), "呼唤初始伙伴 · 共鸣觉醒", button)) Session.Act(BattleAction.Continue);
                return;
            }
            var actor = battle.CurrentActor;
            string current = actor == null ? "伙伴行动" : Session.Catalog[actor.speciesId].displayName + "的行动";
            if (actor != null && battle.IsCrystalTrial)
                current += " · " + ElementName(Session.Catalog[actor.speciesId].primaryElement);
            string command = trial ? current : current + "   ·   " + InventoryLine();
            GUI.Label(new Rect(110, 478, trial ? 714f : 1000f, 32), battle.FinalStage == FinalBossStage.Charging
                ? "警告：观测者正在蓄能！下一轮共鸣冲击将击倒出战伙伴。" : command, battleSmall);
            BattleButton(110, battle.IsCaptureLesson ? "轻柔牵制\n让它安静下来" : "攻击\n削弱对手", BattleAction.Attack);
            BattleButton(287, "专属技能\n发挥伙伴特长", BattleAction.Skill);
            BattleButton(464, "防御\n减少本轮伤害", BattleAction.Defend);
            BattleButton(641, "投喂点心\n建立信任", BattleAction.Feed, "berry-treat");
            BattleButton(818, "共鸣捕获\n邀请它同行", BattleAction.Capture, "resonance-capsule");
            BattleButton(995, "撤离\n退回探索", BattleAction.Flee);
            DrawBattlePartyButton(battle);
            if (battle.CanUseFinalResonance)
            {
                var response = new Rect(550, 596, 340, 41);
                if (!battle.HasReleasedFinalResonance)
                    DrawRule(new Rect(response.x, response.y - 4, response.width, 2), new Color(.98f, .80f, .51f));
                string label = battle.HasReleasedFinalResonance ? "归航回响 · 羁绊反击" : "归航回响 · 首次施展保护全队";
                if (GUI.Button(response, label, button)) Session.Act(BattleAction.Resonance);
            }
            if (battle.CurrentActor != null && battle.CurrentActor.knowsHarborWard && !battle.IsCaptureLesson)
            {
                bool previousEnabled = GUI.enabled;
                GUI.enabled = previousEnabled && battle.CanUseHarborWard;
                if (GUI.Button(new Rect(907, 598, 251, 37), battle.CanUseHarborWard ? "潮息护航 · 回血与保护" : "潮息护航 · 本场已用", button))
                    Session.Act(BattleAction.HarborWard);
                GUI.enabled = previousEnabled;
            }
            else if (battle.Kind == BattleKind.Wild && GUI.Button(new Rect(550, 598, 210, 37), "投喂野莓", button)) Session.Act(BattleAction.Feed, "berry");
        }

        private void DrawRuinsTrialHint(BattleSession battle, Color trialColor)
        {
            string tactic;
            Color accentColor = trialColor;
            if (battle.TideWaveIncoming)
                tactic = "全体浪涌 · 防御与潮息护航可减伤，藤光缠绕可打断";
            else if (battle.TideIsOpen)
            {
                tactic = "退潮露隙 · 本轮攻击伤害 +36%，蟹王暂停回应";
                accentColor = new Color(.99f, .87f, .59f);
            }
            else if (battle.IsCrystalTrial)
            {
                if (battle.CrystalIsOpen)
                {
                    tactic = "晶面散光 · 下一击伤害 +30%";
                    accentColor = new Color(.99f, .87f, .59f);
                }
                else if (battle.CrystalAttunedElement is ElementType affinity)
                    tactic = "晶面记住" + ElementName(affinity) + " · 同属性伤害 −28%，换属性 +30%，防御可散光";
                else tactic = "晶面尚未充盈 · 可用不同属性轮流攻击";
            }
            else if (battle.Kind == BattleKind.Guardian && battle.Wild.speciesId == "tidal-warden")
                tactic = "潮势平稳 · 留意浪涌预警";
            else return;

            DrawRule(new Rect(110, 184, 650, 35), new Color(.045f, .105f, .14f, .92f));
            DrawRule(new Rect(110, 184, 3, 35), accentColor);
            GUI.Label(new Rect(121, 188, 629, 28), tactic, trialSmall);
        }

        private void DrawBattleGrowth(BattleSession battle, bool trial)
        {
            var label = trial ? trialGrowthLabel : growthLabel;
            bool captured = battle.Outcome == BattleOutcome.Captured;
            string summary = "战斗胜利 · 成长结算";
            if (captured)
                summary = battle.WildSpecies.displayName + (Session.Party.Members.Contains(battle.Wild)
                    ? "加入旅队" : "已由伙伴中心照护") + " · 成长结算";
            GUI.Label(new Rect(110, 391, 640, 30), summary, label);

            Color background = trial ? new Color(.11f, .20f, .22f, .92f) : new Color(.83f, .90f, .79f);
            for (int i = 0; i < battle.GrowthRewards.Count; i++)
            {
                var reward = battle.GrowthRewards[i];
                float x = 110 + (i % 2) * 322;
                float y = 422 + (i / 2) * 48;
                DrawRule(new Rect(x, y, 312, 45), background);
                string name = reward.EvolvedName == null ? reward.CompanionName
                    : reward.CompanionName + " → " + reward.EvolvedName;
                string stats = reward.Experience > 0 ? "经验 +" + reward.Experience : "已满级";
                if (reward.Bond > 0) stats += "    亲密 +" + reward.Bond;
                if (reward.Level > reward.PreviousLevel) stats += "    Lv." + reward.PreviousLevel + " → " + reward.Level;
                GUI.Label(new Rect(x + 8, y, 296, 26), name, label);
                GUI.Label(new Rect(x + 8, y + 20, 296, 25), stats, label);
            }

            if (GUI.Button(new Rect(430, 570, 420, 58), captured ? "返回探索" : "继续旅程", button))
                Session.LeaveBattle();
        }

        private static (string, Color) GuardianTrial(string species)
        {
            switch (species)
            {
                case "glowglade-warden": return ("森印试炼", new Color(.70f, .91f, .52f));
                case "tidal-warden": return ("潮印试炼", new Color(.46f, .85f, .99f));
                case "crystal-warden": return ("晶印试炼", new Color(.83f, .68f, 1f));
                case "lighthouse-warden": return ("灯塔试炼", new Color(1f, .81f, .51f));
                default: return ("灯塔终局", new Color(1f, .83f, .57f));
            }
        }

        private static void DrawTrialFrame(Color color)
        {
            DrawRule(new Rect(80, 118, 1120, 545), new Color(.032f, .075f, .093f, .80f));
            DrawRule(new Rect(80, 518, 1120, 145), new Color(.036f, .080f, .10f, .64f));
            color.a = .73f;
            DrawRule(new Rect(80, 118, 1120, 2), color);
            DrawRule(new Rect(80, 661, 1120, 2), color);
            DrawRule(new Rect(80, 120, 2, 49), color);
            DrawRule(new Rect(1198, 612, 2, 49), color);
        }

        private static void DrawEchoRing(Rect area, Color tint, float speed)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector2 centre = area.center;
            float clock = Time.unscaledTime * speed;
            for (int i = 0; i < 32; i++)
            {
                float angle = i * Mathf.PI / 16f + clock;
                float shimmer = .5f + .5f * Mathf.Sin(angle * 3f - clock * 5f);
                float x = centre.x + Mathf.Cos(angle) * area.width * .54f;
                float y = centre.y + Mathf.Sin(angle) * area.height * .48f;
                float size = Mathf.Lerp(2.5f, 5f, shimmer);
                tint.a = Mathf.Lerp(.32f, .95f, shimmer);
                DrawRule(new Rect(x - size * .5f, y - size * .5f, size, size), tint);
            }
        }

        private void BattleButton(float x, string text, BattleAction action, string item = null)
        {
            bool enabledBefore = GUI.enabled;
            bool wildOnly = action == BattleAction.Capture || action == BattleAction.Feed || action == BattleAction.Flee;
            var battle = Session.Battle;
            GUI.enabled = enabledBefore && (!wildOnly || battle.Kind == BattleKind.Wild);
            string hint = Session.TutorialHint ?? "";
            bool recommended = action == BattleAction.Attack && (hint.Contains("削弱") || hint.Contains("牵制"))
                || action == BattleAction.Capture && hint.Contains("捕获") && !hint.Contains("削弱")
                || action == BattleAction.Feed && hint.Contains("投喂") && !hint.Contains("削弱")
                || action == BattleAction.Skill && hint.Contains("技能");
            if (action == BattleAction.Defend)
            {
                var actor = battle.CurrentActor;
                recommended = battle.TideWaveIncoming || (!battle.CrystalIsOpen
                    && battle.CrystalAttunedElement is ElementType affinity && actor != null
                    && Session.Catalog[actor.speciesId].primaryElement == affinity);
            }
            if (recommended && GUI.enabled)
                DrawRule(new Rect(x - 2, 526, 167, 3), new Color(.83f, .57f, .19f));
            if (GUI.Button(new Rect(x, 530, 163, 54), text, new GUIStyle(button) { fontSize = 16 })) Session.Act(action, item);
            GUI.enabled = enabledBefore;
        }

        private void DrawEnding()
        {
            GUI.DrawTexture(new Rect(33, 491, 1214, 197), dark);
            DrawRule(new Rect(54, 502, 1168, 2), new Color(.71f, .56f, .32f));
            GUI.Label(new Rect(56, 506, 810, 61), "灯火回应了雾海", new GUIStyle(title) { fontSize = 35 });
            GUI.Label(new Rect(60, 577, 847, 41),
                "灯塔重新照亮航道。沿东阶下山，到海岸营地的小屋写下求援回执。", dialogueBody);
            GUI.Label(new Rect(60, 630, 820, 37), "第一章 · 归航之灯    四枚封印 · " + Session.Progress.discoveredSpeciesIds.Count
                + " 个已发现形态 · " + Mathf.RoundToInt(Session.Progress.playSeconds / 60f) + " 分钟旅程", accent);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && Session.CanLeaveLighthouseEnding;
            if (GUI.Button(new Rect(963, 618, 252, 51), "返回庭院 · E", button)) Session.ClosePanel();
            GUI.enabled = enabled;
        }

        private void CloseButton()
        {
            if (GUI.Button(new Rect(925, 600, 180, 40), "返回探索", button)) Session.ClosePanel();
        }

        private static string ElementName(ElementType element)
        {
            string[] names = { "无相", "草木", "潮汐", "焰火", "风息", "岩土", "晶能", "幽影", "辉光" };
            return names[(int)element];
        }

        private static void DrawRule(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private bool DrawSpeaker(string id, Rect rect)
        {
            string key = (id ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(key) || key == "narrator" || key == "narration") return false;
            if (Session.Catalog.ContainsKey(key)) { DrawCreature(key, rect, true); return true; }
            string resource = key == "shiguang" || key == "拾光" ? "Art/Portraits/ShiguangApproved"
                : key == "traveler" || key == "traveller" || key == "旅人" ? "Art/Portraits/TravelerApproved"
                : key == "watcher" ? "Art/Portraits/WatcherApproved" : null;
            if (resource == null) return false;
            string cacheKey = "$speaker:" + resource;
            if (!portraits.TryGetValue(cacheKey, out var sprite))
            {
                sprite = Resources.Load<Sprite>(resource);
                portraits[cacheKey] = sprite;
            }
            if (sprite == null) return false;
            Rect source = sprite.textureRect;
            // Keep the complete approved artwork on disk. Dialogue uses a consistent upper-body view.
            float upperBody = resource.EndsWith("TravelerApproved", StringComparison.Ordinal) ? .78f
                : resource.EndsWith("ShiguangApproved", StringComparison.Ordinal) ? .68f : 1f;
            source.y += source.height * (1f - upperBody);
            source.height *= upperBody;
            float factor = Mathf.Min(rect.width / source.width, rect.height / source.height);
            Rect draw = new Rect(rect.center.x - source.width * factor * .5f,
                rect.yMax - source.height * factor, source.width * factor, source.height * factor);
            Rect frame = new Rect(draw.x - 5f, draw.y - 5f, draw.width + 10f, draw.height + 10f);
            GUI.DrawTexture(new Rect(frame.x + 3f, frame.y + 3f, frame.width, frame.height), dark);
            GUI.DrawTexture(frame, paper);
            var border = new Color(.72f, .59f, .35f, .9f);
            DrawRule(new Rect(frame.x, frame.y, frame.width, 1f), border);
            DrawRule(new Rect(frame.x, frame.yMax - 1f, frame.width, 1f), border);
            DrawRule(new Rect(frame.x, frame.y, 1f, frame.height), border);
            DrawRule(new Rect(frame.xMax - 1f, frame.y, 1f, frame.height), border);
            GUI.DrawTextureWithTexCoords(draw, sprite.texture,
                new Rect(source.x / sprite.texture.width, source.y / sprite.texture.height,
                    source.width / sprite.texture.width, source.height / sprite.texture.height), true);
            return true;
        }

        private void DrawCreature(string id, Rect rect, bool portrait = false)
        {
            string key = portrait ? "$creature-portrait:" + id : id;
            if (!portraits.TryGetValue(key, out var sprite))
            {
                sprite = portrait ? null : CreatureWorldPixels.Idle(id);
                if (sprite == null && Session.Catalog.TryGetValue(id, out var species))
                    sprite = Resources.Load<Sprite>(species.spriteResourcePath);
                if (sprite == null) sprite = Resources.Load<Sprite>("Art/Creatures/" + id);
                portraits[key] = sprite;
            }
            if (sprite == null)
            {
                GUI.Label(rect, "◇", new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter });
                return;
            }
            Rect r = sprite.textureRect;
            float factor = Mathf.Min(rect.width / r.width, rect.height / r.height);
            Rect draw = new Rect(rect.center.x - r.width * factor / 2f, rect.center.y - r.height * factor / 2f, r.width * factor, r.height * factor);
            GUI.DrawTextureWithTexCoords(draw, sprite.texture, new Rect(r.x / sprite.texture.width, r.y / sprite.texture.height, r.width / sprite.texture.width, r.height / sprite.texture.height), true);
        }

        private void OnDestroy()
        {
            foreach (var map in mapTextures.Values) if (map != null) Destroy(map);
            titlePresentation.Dispose();
            if (dark != null) Destroy(dark);
            if (paper != null) Destroy(paper);
            if (selected != null) Destroy(selected);
            if (veil != null) Destroy(veil);
        }
    }
}
