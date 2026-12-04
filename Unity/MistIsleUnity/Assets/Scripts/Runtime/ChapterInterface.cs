using System;
using System.Collections.Generic;
using System.Linq;
using MistIsle.Creatures;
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
        private string partyCareInstanceId;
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
            causewayCaption = new GUIStyle(dialogueBody) { fontSize = 19, alignment = TextAnchor.MiddleLeft };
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
                if (Session.Panel == GamePanel.Campfire) ResetCampfireView();
                if (Session.Panel == GamePanel.Starter)
                    starterSelection = Mathf.Max(0, Array.IndexOf(GameCatalog.StarterIds, Session.HighlightStarterId));
                if (Session.Panel == GamePanel.WorldMap)
                    OpenChartView();
            }
            if (Session.Panel == GamePanel.Title) DrawTitle();
            else if (Session.Panel == GamePanel.Starter) DrawStarters();
            else if (Session.Panel == GamePanel.CenterReveal) DrawCenterReveal();
            else if (Session.Panel == GamePanel.Ending) DrawEnding();
            else if (Session.Panel == GamePanel.Battle) DrawBattle();
            else
            {
                if (!Session.HideWorldHud) DrawHud();
                switch (Session.Panel)
                {
                    case GamePanel.Dialogue: DrawDialogue(); break;
                    case GamePanel.Campfire: DrawCampfire(); break;
                    case GamePanel.Backpack: DrawBackpack(); break;
                    case GamePanel.Watcher: DrawWatcher(); break;
                    case GamePanel.Shop: DrawShop(); break;
                    case GamePanel.WorldMap: DrawWorldMap(); break;
                    case GamePanel.NoticeBoard: DrawCampNotice(); break;
                    case GamePanel.CenterNursery: DrawCenterNursery(); break;
                    case GamePanel.CenterTraining: DrawCenterTraining(); break;
                    case GamePanel.CenterCollection: DrawCenterCollection(); break;
                    case GamePanel.Party: DrawParty(); break;
                    case GamePanel.Storage: DrawStorage(); break;
                    case GamePanel.Journal: DrawJournal(); break;
                    default:
                        if (!string.IsNullOrEmpty(Session.InteractionPrompt))
                        {
                            GUI.DrawTexture(new Rect(420, 618, 440, 52), dark);
                            GUI.Label(new Rect(440, 630, 400, 32), Session.InteractionPrompt, accent);
                        }
                        break;
                }
            }
            if (!Session.HideWorldHud && Session.Panel != GamePanel.CenterReveal && Session.Panel != GamePanel.Ending
                && (Session.Panel != GamePanel.Battle || Session.ToastPanel == GamePanel.Battle)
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
                GUI.DrawTexture(new Rect(233, 679, 814, 32), dark);
                GUI.Label(new Rect(248, 684, 792, 26), "WASD 移动  E 交互  B 背包  Tab 伙伴  J 图鉴  M 地图  F5 保存  ·  同行 " + Session.Party.Count + "/6", accent);
            }
        }

        private void BeginWindow(string label)
        {
            GUI.Box(new Rect(125, 120, 1030, 540), GUIContent.none, panel);
            GUI.Label(new Rect(154, 139, 920, 44), label, heading);
        }

        private GUIStyle causewayCaption;

        private void DrawDialogue()
        {
            if (Session.ShowTwinSealCausewayCaption)
            {
                var words = new GUIContent(Session.DialogueText);
                const float textWidth = 467f;
                float textHeight = Mathf.Max(61f, Mathf.Ceil(causewayCaption.CalcHeight(words, textWidth)) + 16f);
                GUI.DrawTexture(new Rect(315, 18, 625, textHeight + 20f), dark);
                DrawRule(new Rect(315, 18, 625, 1), new Color(.83f, .71f, .45f, .68f));
                GUI.Label(new Rect(334, 28, textWidth, textHeight), words, causewayCaption);
                if (GUI.Button(new Rect(812, 10f + textHeight * .5f, 109, 36), "继续 · E", button)) Session.AdvanceDialogue();
                return;
            }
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
                int x = 160 + i * 316;
                if (GUI.Button(new Rect(x, 458, 296, 56), Session.Catalog[id].displayName, button)) Session.ReuniteStarter(id);
                GUI.Label(new Rect(x, 521, 296, 58), Session.StarterReunionHint(id), small);
            }
            CloseButton();
        }

        private void DrawParty()
        {
            BeginWindow("旅队 · 最多六位同行，三位出战");
            GUI.Label(new Rect(619, 146, 507, 38), "出战顺序即行动顺序，战斗中换阵会消耗一次行动。", small);
            var careTarget = Session.Party.Members.FirstOrDefault(member => member.instanceId == partyCareInstanceId)
                ?? Session.Party.Members.FirstOrDefault();
            for (int i = 0; i < Session.Party.Members.Count; i++)
            {
                var c = Session.Party.Members[i];
                var species = Session.Catalog[c.speciesId];
                float x = 158 + (i % 2) * 487, y = 202 + (i / 2) * 124;
                GUI.Box(new Rect(x, y, 466, 114), GUIContent.none, card);
                DrawCreature(c.speciesId, new Rect(x + 7, y + 4, 92, 100));
                string starterStatus = c.isStarter ? (c.awakened ? " · 已超进化" : " · 初始伙伴") : "";
                GUI.Label(new Rect(x + 105, y + 6, 258, 32), species.displayName + "  Lv." + c.level + starterStatus, body);
                if (GUI.Button(new Rect(x + 364, y + 7, 87, 30), careTarget == c ? "已选中" : "照料", button))
                {
                    partyCareInstanceId = c.instanceId;
                    careTarget = c;
                }
                if (careTarget == c) DrawRule(new Rect(x, y + 2, 3, 110), InventoryHighlight);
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
            if (careTarget != null) DrawPartyFeeding(careTarget);
            if (GUI.Button(new Rect(925, 600, 180, 40), "返回", button)) Session.ReturnFromParty();
        }

        private void DrawPartyFeeding(CreatureInstance creature)
        {
            int stock = Session.Inventory.GetCount(GameCatalog.TideKelpId);
            string experience = creature.level >= GrowthRules.LevelCap ? "等级已满"
                : "经验 " + creature.experience + "/" + GrowthRules.ExperienceToNextLevel(creature.level);
            DrawRule(new Rect(158, 574, 949, 1), InventoryLineColor);
            DrawItemIcon(GameCatalog.TideKelpId, new Rect(161, 585, 48, 50));
            GUI.Label(new Rect(220, 578, 463, 30), creature.nickname + "  ·  " + experience + "  ·  亲密 " + creature.bond + "/100", small);
            GUI.Label(new Rect(220, 607, 465, 31), "浅湾潮藻 ×" + stock + "  ·  每份最多经验 +" + GameSession.TideKelpExperience
                + "、亲密 +" + GameSession.TideKelpBond, small);
            string requirement = Session.TideKelpCareRequirement(creature);
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && requirement == null;
            if (GUI.Button(new Rect(685, 596, 212, 45), requirement ?? "投喂潮藻 ×1", button))
                Session.FeedTideKelp(creature.instanceId);
            GUI.enabled = wasEnabled;
        }

        private void DrawStorage()
        {
            BeginWindow(Session.IsCenterStorage ? "栖息庭 · 伙伴寄存" : "Watcher · 伙伴寄存");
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
            if (Session.IsCenterStorage) DrawWovenMatExchange();
            CloseButton();
        }

        private GUIStyle battleUiTitle, battleUiText, battleUiSmall, battleUiCommand, battleSupplyLabel;

        private void EnsureBattleUiStyles()
        {
            if (battleUiText != null) return;
            battleUiTitle = new GUIStyle(trialHeading) { fontSize = 32 };
            battleUiText = new GUIStyle(trialBody) { fontSize = 18 };
            battleUiSmall = new GUIStyle(trialSmall) { fontSize = 15 };
            battleUiCommand = new GUIStyle(button) { fontSize = 17, alignment = TextAnchor.MiddleCenter };
            battleSupplyLabel = new GUIStyle(small) { wordWrap = false, alignment = TextAnchor.MiddleLeft };
        }

        private void DrawBattle()
        {
            var battle = Session.Battle;
            if (battle == null) return;
            DrawBattleBackdrop(battle.Kind);
            PrepareBattleActorArt(battle);
            var shownOutcome = DisplayedBattleOutcome;
            bool captureSettled = shownOutcome == BattleOutcome.Captured;
            bool capturePresenting = battle.Outcome == BattleOutcome.Captured && !captureSettled;
            var shownStage = DisplayedBattleFinalStage;
            if (shownStage == FinalBossStage.Awakened && DrawAwakeningReveal(battle)) return;
            RefreshBattlePartySelection(battle);
            if (battlePartyOpen) { DrawBattleParty(); return; }
            EnsureBattleUiStyles();
            bool trial = battle.Kind != BattleKind.Wild;
            bool summit = battle.Kind == BattleKind.FinalBoss;
            var (trialName, trialColor) = trial ? GuardianTrial(battle.Wild.speciesId)
                : ("野生遭遇", BattleElementColor(battle.WildSpecies.primaryElement));
            // Scene HUD occupies the edges. The full-height battlefield remains open;
            // no central panel covers the dedicated backdrop or contains the actors.
            DrawRule(new Rect(0, 0, Width, 146), new Color(.025f, .065f, .09f, summit ? .60f : .67f));
            DrawRule(new Rect(0, 487, Width, Height - 487), new Color(.025f, .065f, .09f, summit ? .86f : .96f));
            DrawRule(new Rect(0, 487, Width, 1), new Color(.72f, .78f, .79f, .34f));
            string encounterTitle = summit
                ? battle.WildSpecies.displayName : trialName + " · " + battle.WildSpecies.displayName;
            GUI.Label(new Rect(40, 23, 760, 50), encounterTitle, battleUiTitle);
            if (shownOutcome == BattleOutcome.Ongoing && shownStage != FinalBossStage.Silence && !ReactionActive && !FollowUpActive
                && !BattleSkillCutInActive) DrawRuinsTrialHint(battle, trialColor);
            DrawReactionGround();

            // Three companions share a ground line, with small depth differences in
            // their standing space. Information stays below their enlarged silhouettes.
            for (int i = 0; i < Session.Party.DeployedIds.Count; i++)
            {
                var c = Session.Party.Members.FirstOrDefault(v => v.instanceId == Session.Party.DeployedIds[i]);
                if (c == null || capturePresenting && c == battle.Wild) continue;
                float x = 52 + i * 240;
                var species = Session.Catalog[DisplayedBattleSpeciesId(c)];
                int shownLevel = DisplayedBattleLevel(c);
                int shownHp = DisplayedBattleHp(c);
                bool acting = !BattleEffectsBusy && battle.CurrentActor == c;
                bool awakened = c == battle.AwakenedStarter;
                Color element = BattleElementColor(species.primaryElement);
                DrawRule(new Rect(x, 429, 220, 55), new Color(.025f, .065f, .09f, .71f));
                if (acting) DrawRule(new Rect(x, 429, 3, 55), new Color(1f, .85f, .51f));
                float matchup = ElementChart.Multiplier(species.primaryElement, battle.WildSpecies.primaryElement);
                string affinity = ElementName(species.primaryElement) + " ×" + matchup.ToString("0.##");
                GUI.Label(new Rect(x + 8, 453, 112, 23), affinity,
                    new GUIStyle(battleUiSmall) { normal = { textColor = element } });
                string state = shownHp <= 0 ? "倒下" : BattleEffectsBusy ? "回应中"
                    : battle.ThreatenedCompanion == c ? "被锁定" : battle.CounterReadyCompanion == c ? "反击+25%"
                    : awakened ? "超进化" : acting ? "正在行动" : "待命";
                Color status = !BattleEffectsBusy && battle.ThreatenedCompanion == c ? new Color(1f, .59f, .47f)
                    : !BattleEffectsBusy && battle.CounterReadyCompanion == c || awakened ? new Color(1f, .86f, .50f) : paleInk;
                GUI.Label(new Rect(x + 158, 429, 55, 23), state,
                    new GUIStyle(battleUiSmall) { fontSize = 13, wordWrap = false, alignment = TextAnchor.MiddleRight, normal = { textColor = status } });
                Color previous = GUI.color;
                if (shownHp <= 0) GUI.color = new Color(.62f, .65f, .75f, .52f);
                else if (ReactionActive && !IsReactionCompanion(c)) GUI.color = new Color(.75f, .78f, .83f, .45f);
                float actorHeight = i == 1 ? 228f : i == 0 ? 202f : 196f;
                var actorArea = new Rect(x, 426 - actorHeight, 220, actorHeight);
                if (FollowUpActive && c == followUpActor) battleActorAnchors[c.instanceId] = actorArea;
                else DrawAnimatedBattleCompanion(c, actorArea, awakened);
                GUI.color = previous;
                GUI.Label(new Rect(x + 8, 429, 151, 27), species.displayName + "  Lv." + shownLevel, battleUiText);
                int maximum = DisplayedBattleMaxHp(c);
                GUI.Label(new Rect(x + 132, 453, 81, 22), shownHp + "/" + maximum,
                    new GUIStyle(battleUiSmall) { alignment = TextAnchor.MiddleRight });
                DrawBattleMeter(new Rect(x + 8, 477, 204, 6), shownHp, maximum, new Color(.45f, .88f, .70f));
            }

            if (!captureSettled)
            {
                DrawAnimatedBattleOpponent(battle, BattleOpponentArea(battle.Kind));
                int opponentHp = DisplayedBattleHp(battle.Wild);
                int opponentMax = DisplayedBattleMaxHp(battle.Wild);
                GUI.Label(new Rect(858, 29, 355, 27), "Lv." + DisplayedBattleLevel(battle.Wild) + "  ·  "
                    + ElementName(battle.WildSpecies.primaryElement) + "  ·  "
                    + (battle.IsCaptureLesson ? "警戒 " : "HP ") + opponentHp + " / " + opponentMax, battleUiText);
                DrawBattleMeter(new Rect(858, 63, 366, 11), opponentHp, opponentMax, trialColor);
                if (battle.BossGuardMax > 0)
                {
                    bool broken = DisplayedBattleGuard == 0;
                    GUI.Label(new Rect(858, 84, 366, 25), broken ? "架势击破 · 攻击伤害 +28%"
                        : "架势  " + DisplayedBattleGuard + " / " + battle.BossGuardMax
                            + (BattleEffectsBusy ? "" : "  ·  " + battle.WildStatus), battleUiSmall);
                    DrawBattleMeter(new Rect(858, 113, 366, 6), DisplayedBattleGuard,
                        battle.BossGuardMax, broken ? new Color(1f, .85f, .45f) : new Color(.72f, .67f, .94f));
                }
                else GUI.Label(new Rect(858, 88, 366, 25), BattleEffectsBusy ? "正在回应…" : "状态 · " + battle.WildStatus, battleUiSmall);
            }

            if (FollowUpActive && battleActorAnchors.TryGetValue(followUpActor.instanceId, out var pursuerArea))
                DrawAnimatedBattleCompanion(followUpActor, pursuerArea, followUpActor == battle.AwakenedStarter);
            DrawBattleActionEffects();
            DrawReactionPreview(battle);
            DrawFollowUpWorldCue();
            if (shownOutcome == BattleOutcome.Victory || shownOutcome == BattleOutcome.Captured)
            {
                DrawBattleGrowth(battle, true);
                return;
            }
            int sporeTreats = Session.Inventory.GetCount(GameCatalog.SporeTreatId);
            bool showSporeTreat = !trial && !battle.IsCaptureLesson && battle.WildSpecies.capturable
                && shownOutcome == BattleOutcome.Ongoing && sporeTreats > 0;
            GUI.Label(new Rect(42, showSporeTreat ? 670 : 651, 1194, showSporeTreat ? 49 : 55), BattleEffectsBusy ? BattlePhaseCaption()
                : string.Join("\n", battle.Log.Skip(Mathf.Max(0, battle.Log.Count - 2))), battleUiSmall);
            if (shownOutcome != BattleOutcome.Ongoing)
            {
                bool previous = GUI.enabled;
                GUI.enabled = previous && !BattleEffectsBusy;
                if (GUI.Button(new Rect(430, 544, 420, 65), "返回探索", battleUiCommand)) Session.LeaveBattle();
                GUI.enabled = previous;
                return;
            }
            if (shownStage == FinalBossStage.Silence)
            {
                GUI.Label(new Rect(110, 486, 1020, 43), "一切声音都消失了。唯有最初的羁绊，还在回应你。", battleUiText);
                bool previous = GUI.enabled;
                GUI.enabled = previous && !BattleEffectsBusy;
                if (GUI.Button(new Rect(410, 552, 460, 63), "呼唤初始伙伴 · 共鸣觉醒", battleUiCommand)) Session.Act(BattleAction.Continue);
                GUI.enabled = previous;
                return;
            }
            if (DrawTimedReaction(battle)) return;
            if (DrawFollowUpHud()) return;

            var actor = battle.CurrentActor;
            string current = BattleEffectsBusy ? "行动演出中" : actor == null ? "等待伙伴回应" : Session.Catalog[actor.speciesId].displayName + "的行动";
            GUI.Label(new Rect(121, 491, 272, 26), current, battleUiText);
            string skill = actor == null ? "" : battle.CurrentSkillName + " · "
                + BattleSkillDescription(Session.Catalog[actor.speciesId].primaryElement)
                + (battle.CurrentSkillCooldown > 0 ? " · 冷却 " + battle.CurrentSkillCooldown + " 轮" : " · 就绪");
            GUI.Label(new Rect(395, 492, 750, 24), skill, battleUiSmall);

            bool enabledBefore = GUI.enabled;
            GUI.enabled = enabledBefore && !BattleEffectsBusy;
            float multiplier = actor == null ? 1f : ElementChart.Multiplier(
                Session.Catalog[actor.speciesId].primaryElement, battle.WildSpecies.primaryElement);
            BattleButton(110, battle.IsCaptureLesson ? "轻柔牵制\n让它安静下来" : "攻击\n属性倍率 ×" + multiplier.ToString("0.##"), BattleAction.Attack);
            BattleButton(287, (string.IsNullOrEmpty(battle.CurrentSkillName) ? "专属技能" : battle.CurrentSkillName)
                + (battle.CurrentSkillCooldown > 0 ? "\n冷却 " + battle.CurrentSkillCooldown + " 轮"
                    : battle.CanTriggerPrismRelay ? "\n棱镜协练就绪" : "\n施展专属技能"), BattleAction.Skill);
            BattleButton(464, "防御\n减少本轮伤害", BattleAction.Defend);
            if (!trial)
            {
                BattleButton(641, "点心投喂\n点心 ×" + Session.Inventory.GetCount("berry-treat"), BattleAction.Feed, "berry-treat");
                BattleButton(818, "共鸣捕获\n胶囊 ×" + Session.Inventory.GetCount("resonance-capsule"), BattleAction.Capture, "resonance-capsule");
            }
            DrawReactionButtons(battle);
            DrawFollowUpButton(battle);
            if (!trial) BattleButton(995, "撤离\n返回探索", BattleAction.Flee);
            DrawBattlePartyButton(battle);
            if (battle.CanUseFinalResonance)
            {
                var response = new Rect(550, 596, 340, 41);
                if (!battle.HasReleasedFinalResonance)
                    DrawRule(new Rect(response.x, response.y - 4, response.width, 2), new Color(.98f, .80f, .51f));
                string label = battle.HasReleasedFinalResonance ? "归航回响 · 羁绊反击" : "归航回响 · 首次施展保护全队";
                if (GUI.Button(response, label, battleUiCommand)) Session.Act(BattleAction.Resonance);
            }
            if (actor != null && actor.knowsHarborWard && !battle.IsCaptureLesson)
            {
                bool previous = GUI.enabled;
                GUI.enabled = previous && battle.CanUseHarborWard;
                string ward = actor.knowsCoralWard ? BattleSession.CoralWardName : "潮息护航";
                string wardState = !battle.CanUseHarborWard ? "本场已用" : actor.knowsCoralWard ? "两位受护" : "回血与保护";
                if (GUI.Button(new Rect(907, 598, 251, 37), ward + " · " + wardState, battleUiCommand))
                    Session.Act(BattleAction.HarborWard);
                GUI.enabled = previous;
            }
            if (battle.Kind == BattleKind.Wild)
            {
                bool previous = GUI.enabled;
                GUI.enabled = previous && Session.Inventory.GetCount("berry") > 0;
                if (GUI.Button(new Rect(550, 598, 210, 37), "投喂野莓 ×" + Session.Inventory.GetCount("berry"), battleUiCommand))
                    Session.Act(BattleAction.Feed, "berry");
                GUI.enabled = previous;
            }
            if (actor != null && actor.knowsShellCalm && !battle.IsCaptureLesson && !trial && battle.WildSpecies.capturable)
            {
                bool previous = GUI.enabled;
                GUI.enabled = previous && battle.CanUseShellCalm;
                if (GUI.Button(new Rect(766, 598, 135, 37), battle.ShellCalmed ? "本场已安抚" : "贝声安抚", battleUiCommand))
                    Session.Act(BattleAction.ShellCalm);
                GUI.enabled = previous;
            }
            if (showSporeTreat) DrawSporeTreatAction(sporeTreats, actor != null);
            GUI.enabled = enabledBefore;
        }

        private void DrawSporeTreatAction(int quantity, bool hasActor)
        {
            var area = new Rect(550, 638, 472, 28);
            bool previous = GUI.enabled;
            GUI.enabled = previous && hasActor;
            if (GUI.Button(area, GUIContent.none, battleUiCommand))
                Session.Act(BattleAction.Feed, GameCatalog.SporeTreatId);
            DrawRule(new Rect(area.x, area.y, 3, area.height), new Color(.73f, .57f, .92f));
            DrawItemIcon(GameCatalog.SporeTreatId, new Rect(area.x + 10, area.y + 2, 24, 24));
            GUI.Label(new Rect(area.x + 39, area.y, 187, area.height), "投喂雾孢莓团 ×" + quantity, battleSupplyLabel);
            GUI.Label(new Rect(area.x + 224, area.y, 235, area.height), "未结伴时积累更多信任", battleSupplyLabel);
            GUI.enabled = previous;
        }

        private void DrawRuinsTrialHint(BattleSession battle, Color trialColor)
        {
            if (BattleEffectsBusy) return;
            string tactic;
            Color signal = trialColor;
            if (battle.FinalStage == FinalBossStage.Charging)
            {
                tactic = "蓄能预警 · 观测者即将释放共鸣冲击。留意对方动作，准备防御与回应。";
                signal = new Color(1f, .65f, .38f);
            }
            else if (battle.ReactionPlan is BattleReactionPlan plan)
            {
                tactic = plan.AttackName + "预警 · " + plan.Cue;
                signal = new Color(1f, .68f, .47f);
            }
            else if (battle.ThreatenedCompanion is CreatureInstance target)
            {
                tactic = "瞄准 " + target.nickname + " · 选择防御可稳住这次攻击，并准备 +25% 反击。";
                signal = new Color(1f, .63f, .47f);
            }
            else if (battle.CounterReadyCompanion is CreatureInstance counter)
            {
                tactic = counter.nickname + "已稳住架势 · 本轮下一次攻击伤害 +25%。";
                signal = new Color(1f, .86f, .50f);
            }
            else if (battle.TideWaveIncoming) tactic = "全体浪涌预警 · 看时机闪避或防反，也可防御。藤光缠绕能打断。";
            else if (battle.TideIsOpen) tactic = "退潮露隙 · 本轮攻击伤害 +36%，蟹王暂停回应。";
            else if (battle.IsCrystalTrial && battle.CrystalIsOpen) tactic = "晶面散光 · 下一击伤害 +30%。";
            else if (battle.IsCrystalTrial && battle.CrystalAttunedElement is ElementType affinity)
                tactic = "晶面记住" + ElementName(affinity) + " · 同属性伤害 −28%，换属性 +30%；防御可以散光。";
            else if (battle.IsCrystalTrial) tactic = "晶面尚未充盈 · 观察队伍属性，轮流施展不同属性的攻击。";
            else if (!string.IsNullOrEmpty(Session.TutorialHint)) tactic = Session.TutorialHint;
            else if (battle.Kind == BattleKind.Wild)
                tactic = "捕获准备 · 削弱后投喂可建立信任，再用共鸣胶囊邀请同行；观察伙伴顺序，准备对方的回应。";
            else tactic = "试炼提示 · 留意对方预警、架势条与伙伴属性；专属技能可以治疗、牵制或集中伤害。";
            DrawRule(new Rect(40, 77, 738, 63), new Color(.025f, .065f, .09f, .42f));
            DrawRule(new Rect(40, 77, 3, 63), signal);
            GUI.Label(new Rect(52, 81, 714, 57), tactic, battleUiText);

            string reactionPrompt = ReactionPrompt(battle);
            string followUpPrompt = FollowUpPrompt(battle);
            if (reactionPrompt == null && followUpPrompt == null) return;
            float reactionHeight = reactionPrompt == null ? 0f : 47f;
            float followUpHeight = followUpPrompt == null ? 0f : 27f;
            DrawRule(new Rect(40, 140, 738, reactionHeight + followUpHeight), new Color(.025f, .065f, .09f, .91f));
            DrawRule(new Rect(40, 140, 3, reactionHeight + followUpHeight), signal);
            if (reactionPrompt != null)
                GUI.Label(new Rect(52, 143, 714, reactionHeight - 3f), reactionPrompt, battleUiSmall);
            if (followUpPrompt != null)
                GUI.Label(new Rect(52, 143 + reactionHeight, 714, followUpHeight - 3f), followUpPrompt, battleUiSmall);
        }

        private string BattlePhaseCaption() => (battlePresentation?.Action, PresentationPhase) switch
        {
            (BattleAction.ShellCalm, BattlePresentationPhase.Windup or BattlePresentationPhase.Launch)
                => "伙伴轻轻敲响贝壳，等待回应…",
            (BattleAction.ShellCalm, BattlePresentationPhase.Impact or BattlePresentationPhase.Return)
                => "野生伙伴放松了警惕。本场投喂和捕获机会提高。",
            (_, BattlePresentationPhase.Windup) => "伙伴正在蓄力…",
            (_, BattlePresentationPhase.Launch) => "伙伴出手——",
            (_, BattlePresentationPhase.Impact) => "命中。",
            (_, BattlePresentationPhase.Return) => "伙伴正在归位…",
            (_, BattlePresentationPhase.OpponentWindup) => "对方正在蓄势…",
            (_, BattlePresentationPhase.OpponentLaunch) => "对方回应——",
            (_, BattlePresentationPhase.OpponentImpact) => "回应命中。",
            _ => "等待这次交锋落定…"
        };

        private static void DrawBattleMeter(Rect area, int current, int maximum, Color color)
        {
            DrawRule(area, new Color(.025f, .06f, .075f, 1f));
            float fraction = Mathf.Clamp01((float)current / Mathf.Max(1, maximum));
            if (fraction < .25f) color = new Color(.97f, .47f, .40f);
            else if (fraction < .5f) color = Color.Lerp(color, new Color(1f, .77f, .43f), .55f);
            if (fraction > 0)
                DrawRule(new Rect(area.x, area.y, area.width * fraction, area.height), color);
        }

        private static string BattleSkillDescription(ElementType element) => element switch
        {
            ElementType.Verdant => "全队回血 · 藤光牵制 · 伤害×0.7",
            ElementType.Tide => "自身回血 · 弱化2轮 · 伤害×0.9",
            ElementType.Crystal => "集中共鸣伤害×1.75",
            _ => "属性伤害×1.4"
        };

        private void DrawBattleGrowth(BattleSession battle, bool trial)
        {
            var label = trial ? trialGrowthLabel : growthLabel;
            bool captured = battle.Outcome == BattleOutcome.Captured;
            string summary = "战斗胜利 · 成长结算";
            if (captured)
                summary = battle.WildSpecies.displayName + (Session.Party.Members.Contains(battle.Wild)
                    ? "加入旅队" : "已由伙伴中心照护") + " · 成长结算";
            GUI.Label(new Rect(42, 493, 1194, 46), summary, battleUiTitle);

            Color background = trial ? new Color(.11f, .20f, .22f, .92f) : new Color(.83f, .90f, .79f);
            for (int i = 0; i < battle.GrowthRewards.Count; i++)
            {
                var reward = battle.GrowthRewards[i];
                float x = 42 + (i % 3) * 400;
                float y = 545 + (i / 3) * 52;
                DrawRule(new Rect(x, y, 386, 47), background);
                string name = reward.EvolvedName == null ? reward.CompanionName
                    : reward.CompanionName + " → " + reward.EvolvedName;
                string stats = reward.Experience > 0 ? "经验 +" + reward.Experience : "已满级";
                if (reward.Bond > 0) stats += "    亲密 +" + reward.Bond;
                if (reward.Level > reward.PreviousLevel) stats += "    Lv." + reward.PreviousLevel + " → " + reward.Level;
                GUI.Label(new Rect(x + 8, y, 370, 26), name, label);
                GUI.Label(new Rect(x + 8, y + 22, 370, 25), stats, label);
            }

            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && !BattleEffectsBusy;
            if (GUI.Button(new Rect(430, 663, 420, 42), captured ? "返回探索" : "继续旅程", battleUiCommand))
                Session.LeaveBattle();
            GUI.enabled = previousEnabled;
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
            GUI.enabled = enabledBefore && !BattleEffectsBusy && battle.CurrentActor != null
                && (!wildOnly || battle.Kind == BattleKind.Wild)
                && (action != BattleAction.Skill || battle.CurrentSkillCooldown == 0)
                && (item == null || Session.Inventory.GetCount(item) > 0);
            string hint = Session.TutorialHint ?? "";
            bool recommended = action == BattleAction.Attack && (hint.Contains("削弱") || hint.Contains("牵制"))
                || action == BattleAction.Capture && hint.Contains("捕获") && !hint.Contains("削弱")
                || action == BattleAction.Feed && hint.Contains("投喂") && !hint.Contains("削弱")
                || action == BattleAction.Skill && hint.Contains("技能");
            if (action == BattleAction.Defend)
            {
                var actor = battle.CurrentActor;
                recommended = battle.ThreatenedCompanion == actor || battle.TideWaveIncoming || (!battle.CrystalIsOpen
                    && battle.CrystalAttunedElement is ElementType affinity && actor != null
                    && Session.Catalog[actor.speciesId].primaryElement == affinity);
            }
            if (recommended && GUI.enabled)
                DrawRule(new Rect(x - 2, 526, 167, 3), new Color(.83f, .57f, .19f));
            var style = new GUIStyle(battleUiCommand) { fontSize = 16 };
            if (recommended && GUI.enabled) style.normal.background = paper;
            if (GUI.Button(new Rect(x, 530, 163, 54), text, style)) Session.Act(action, item);
            GUI.enabled = enabledBefore;
        }

        private void DrawEnding()
        {
            GUI.DrawTexture(new Rect(33, 491, 1214, 197), dark);
            DrawRule(new Rect(54, 502, 1168, 2), new Color(.71f, .56f, .32f));
            GUI.Label(new Rect(56, 506, 810, 61), "灯火回应了雾海", new GUIStyle(title) { fontSize = 35 });
            GUI.Label(new Rect(60, 573, 847, 51),
                "灯塔重新照亮航道。先走塔顶南阶，再沿前庭东侧的暖灯下山。\n回到海岸营地的小屋，写下求援回执。", dialogueBody);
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
            var sprite = GetCreatureSprite(id, portrait);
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

        private Sprite GetCreatureSprite(string id, bool portrait)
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
            return sprite;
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
