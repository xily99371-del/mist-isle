using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private enum CenterLesson { HarborWard, ShellCalm, PrismRelay, CoralWard }
        private CenterLesson centerLesson;
        private bool showStoredForHerbs;
        private Vector2 nurseryCareScroll;

        private void DrawCenterReveal()
        {
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.64f, 1.83f, Session.CenterRevealTime));
            DrawRule(new Rect(0, 0, Width, 22), new Color(.04f, .075f, .09f, fade * .96f));
            DrawRule(new Rect(0, 536, Width, 184), new Color(.04f, .075f, .09f, fade * .96f));
            if (fade < .92f) return;
            GUI.Label(new Rect(125, 554, 775, 53), "海岸伙伴中心", trialHeading);
            GUI.Label(new Rect(127, 615, 825, 52), "苗圃、寄存庭和训练台现已开放。航图已收录这片院馆。", dialogueBody);
            if (GUI.Button(new Rect(954, 614, 203, 49), "探索院馆 · E", button)) Session.FinishCenterReveal();
        }

        private void DrawCenterNursery()
        {
            BeginWindow("伙伴苗圃 · 第 " + (Session.NurseryPlotIndex + 1) + " 槽");
            var plot = Session.GetNurseryPlot(Session.NurseryPlotIndex);
            if (plot == null)
            {
                DrawEmptyNursery();
                CloseButton();
                return;
            }

            long remaining = Session.NurseryRemaining(plot);
            if (plot.Crop == CompanionNurseryCrop.ForestHerbs && remaining == 0)
            {
                DrawForestNurseryCare();
                CloseButton();
                return;
            }

            var (name, icon) = plot.Crop switch
            {
                CompanionNurseryCrop.ForestHerbs => ("森息药草", "pollen"),
                CompanionNurseryCrop.TidewindGrass => ("潮风草", remaining > 0 ? GameCatalog.TidewindGrassSeedId : GameCatalog.TidewindGrassSheafId),
                _ => ("野莓丛", "berry")
            };
            GUI.Box(new Rect(160, 209, 960, 234), GUIContent.none, card);
            DrawRule(new Rect(186, 238, 153, 153), InventorySlate);
            DrawItemIcon(icon, new Rect(207, 257, 111, 111));
            GUI.Label(new Rect(367, 251, 697, 44), name + (remaining > 0 ? "生长中" : "已成熟"), heading);
            string instruction = remaining > 0
                ? "还需约 " + remaining + " 秒。离开院馆或退出游戏后，幼苗仍会生长。"
                : plot.Crop == CompanionNurseryCrop.TidewindGrass
                    ? "可割得潮风草穗 ×2。栖息庭用草穗编窝垫，营地补给铺也收购。"
                    : "可采收野莓 ×3、花粉 ×2。花粉可在训练台换取招式指导。";
            GUI.Label(new Rect(367, 314, 697, 75), instruction, body);
            if (remaining == 0 && GUI.Button(new Rect(161, 482, 248, 51), "采收并整理苗槽", button)) Session.HarvestNurseryPlot();
            CloseButton();
        }

        private void DrawEmptyNursery()
        {
            var inventory = Session.Inventory;
            int dew = inventory.GetCount("dew"), berries = inventory.GetCount("berry"), pollen = inventory.GetCount("pollen");
            int seeds = inventory.GetCount(GameCatalog.TidewindGrassSeedId), compost = inventory.GetCount(CampfireExperiments.SproutCompost);
            bool herbsUnlocked = Session.ForestNurseryUnlocked;
            DrawNurserySeedCard(160, "berry", "野莓", $"野莓 {berries}/1　露水 {dew}/1", "约 120 秒成熟\n野莓 ×3、花粉 ×2");
            DrawNurserySeedCard(487, GameCatalog.TidewindGrassSeedId, "潮风草", $"草籽 {seeds}/1　露水 {dew}/1",
                "约 90 秒成熟，收潮风草穗 ×2\n可编窝垫，也可出售");
            DrawNurserySeedCard(814, "pollen", "森息药草", herbsUnlocked ? $"花粉 {pollen}/2　露水 {dew}/1" : "养成方法尚未解锁",
                herbsUnlocked ? "约 180 秒成熟\n任选一位伙伴照料" : "取得森印后，调查返青的林地花圃。");

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && dew > 0 && berries > 0;
            if (GUI.Button(new Rect(160, 482, 305, 51), "种植野莓", button)) Session.PlantNurseryPlot();
            GUI.enabled = enabled && dew > 0 && seeds > 0;
            if (GUI.Button(new Rect(487, 482, 305, 51), "播种潮风草", button)) Session.PlantTidewindGrass();
            if (herbsUnlocked)
            {
                GUI.enabled = enabled && dew > 0 && pollen >= 2;
                if (GUI.Button(new Rect(814, 482, 305, 51), "种植森息药草", button)) Session.PlantForestNurseryPlot();
                GUI.enabled = enabled && dew > 0 && pollen > 0 && compost > 0;
                if (GUI.Button(new Rect(814, 540, 305, 43), "拌入森芽培土 · 持有 " + compost, button))
                    Session.PlantForestNurseryWithCompost();
                GUI.enabled = enabled;
                GUI.Label(new Rect(817, 582, 300, 23), "花粉 ×1、露水 ×1、培土 ×1 · 120 秒", small);
            }
            GUI.enabled = enabled;
        }

        private void DrawNurserySeedCard(float x, string icon, string name, string materials, string detail)
        {
            GUI.Box(new Rect(x, 214, 305, 250), GUIContent.none, card);
            DrawRule(new Rect(x + 16, 236, 92, 89), InventorySlate);
            DrawItemIcon(icon, new Rect(x + 26, 246, 72, 69));
            GUI.Label(new Rect(x + 122, 250, 169, 51), name, heading);
            DrawRule(new Rect(x + 17, 341, 272, 1), InventoryLineColor);
            GUI.Label(new Rect(x + 16, 351, 274, 30), materials, small);
            GUI.Label(new Rect(x + 16, 391, 274, 65), detail, body);
        }

        private void DrawWovenMatExchange()
        {
            int sheaves = Session.Inventory.GetCount(GameCatalog.TidewindGrassSheafId);
            GUI.Box(new Rect(157, 598, 733, 44), GUIContent.none, card);
            DrawItemIcon(GameCatalog.TidewindGrassSheafId, new Rect(172, 603, 36, 34));
            GUI.Label(new Rect(220, 604, 431, 32), Session.WovenMatPlaced ? "草编窝垫已铺好 · 围栏后可见"
                : "栖息庭草编窝垫　潮风草穗 " + sheaves + "/" + GameSession.WovenMatCost, small);
            if (Session.WovenMatPlaced) return;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && sheaves >= GameSession.WovenMatCost;
            if (GUI.Button(new Rect(654, 601, 226, 38), "编好铺下", button)) Session.PlaceCompanionWovenMat();
            GUI.enabled = enabled;
        }

        private void DrawForestNurseryCare()
        {
            GUI.Label(new Rect(159, 197, 956, 66), "森息药草已经成熟。选择一位伙伴，获得 "
                + GameSession.ForestNurseryExperience + " 点经验和 " + GameSession.ForestNurseryBond + " 点亲密度。\n"
                + "照料后留下一份种子，获得花粉 ×" + GameSession.ForestNurserySeedReturn + "。", body);
            bool stored = showStoredForHerbs;
            if (GUI.Button(new Rect(158, 273, 176, 40), "随行伙伴", button)) stored = false;
            if (GUI.Button(new Rect(350, 273, 176, 40), "寄存伙伴", button)) stored = true;
            if (stored != showStoredForHerbs)
            {
                showStoredForHerbs = stored;
                nurseryCareScroll = Vector2.zero;
            }
            DrawRule(new Rect(stored ? 350 : 158, 316, 176, 3), new Color(.30f, .56f, .46f));

            var companions = stored ? Session.Storage.Members : Session.Party.Members;
            if (companions.Count == 0)
            {
                GUI.Label(new Rect(165, 348, 934, 42), stored ? "目前没有寄存的伙伴。" : "目前没有随行的伙伴。", body);
                return;
            }
            const float rowSpacing = 56f;
            const float viewportHeight = 264f;
            nurseryCareScroll = GUI.BeginScrollView(new Rect(158, 334, 960, viewportHeight), nurseryCareScroll,
                new Rect(0, 0, 938, Mathf.Max(viewportHeight, companions.Count * rowSpacing)));
            for (int i = 0; i < companions.Count; i++)
            {
                var creature = companions[i];
                if (DrawCenterCompanionAction(creature, new Rect(0, i * rowSpacing, 938, 51),
                    Session.ForestNurseryCareRequirement(creature), "用药草照料"))
                    Session.TendCompanionWithForestHerbs(creature.instanceId);
            }
            GUI.EndScrollView();
        }

        private void DrawCenterTraining()
        {
            BeginWindow("伙伴训练");
            if (GUI.Button(new Rect(158, 193, 219, 42), "潮息护航", button)) centerLesson = CenterLesson.HarborWard;
            if (GUI.Button(new Rect(395, 193, 219, 42), "贝声安抚", button)) centerLesson = CenterLesson.ShellCalm;
            if (GUI.Button(new Rect(632, 193, 219, 42), "棱镜协练", button)) centerLesson = CenterLesson.PrismRelay;
            if (GUI.Button(new Rect(869, 193, 219, 42), BattleSession.CoralWardName, button)) centerLesson = CenterLesson.CoralWard;
            DrawRule(new Rect(158 + (int)centerLesson * 237, 238, 219, 3), new Color(.30f, .56f, .46f));
            string supplies = centerLesson switch
            {
                CenterLesson.ShellCalm => $"贝壳 ×{Session.Inventory.GetCount("shell")}  花粉 ×{Session.Inventory.GetCount("pollen")}",
                CenterLesson.PrismRelay => $"{GameCatalog.ItemName("crystal")} ×{Session.Inventory.GetCount("crystal")}",
                CenterLesson.CoralWard => $"回水珊枝 ×{Session.Inventory.GetCount(GameCatalog.BackwaterCoralId)}  贝壳 ×{Session.Inventory.GetCount("shell")}",
                _ => $"花粉 ×{Session.Inventory.GetCount("pollen")}  露水 ×{Session.Inventory.GetCount("dew")}"
            };
            if (centerLesson == CenterLesson.CoralWard) DrawItemIcon(GameCatalog.BackwaterCoralId, new Rect(837, 144, 31, 31));
            GUI.Label(new Rect(873, 146, 241, 28), supplies, small);
            int calmBonus = Mathf.RoundToInt(BattleSession.ShellCalmCaptureBonus * 100f);
            string lesson = centerLesson switch
            {
                CenterLesson.ShellCalm when Session.ShellCalmTrainingUnlocked =>
                    "在普通野生遭遇中占用一次行动。之后本场投喂和捕获机会最多提高 " + calmBonus + " 个百分点，全队限用一次。",
                CenterLesson.ShellCalm => "拾光把方法记在营地东南的贝滩路牌上。读完后，带一枚空贝壳和一份花粉回来。",
                CenterLesson.PrismRelay when Session.PrismRelayTrainingUnlocked =>
                    $"同一轮让两位伙伴先后以不同属性的技能命中守卫。\n受训者接力时额外削减最多 {BattleSession.PrismRelayGuardBonus} 点架势，全队每场一次。",
                CenterLesson.PrismRelay => "先去晶簇档案馆的东廊查看晶样标签，带两份晶尘回到训练台。",
                CenterLesson.CoralWard when Session.CoralWardTrainingUnlocked =>
                    "恢复体力比例最低的出战伙伴，最多三成，并使它与下一位体力比例最低的出战伙伴本轮受护。\n与潮息护航共用次数，每位伙伴每场可施展一次。",
                CenterLesson.CoralWard => "断潮蟹王稳住回水湾后，沿圆庭南阶去低礁拾回水珊枝，再带一枚贝壳来训练。",
                _ => "回复体力最低的出战伙伴最多三成体力，并保护它一轮。每位学会的伙伴每场可施展一次。"
            };
            GUI.Label(new Rect(159, 248, 956, 64), lesson, body);
            for (int i = 0; i < Session.Party.Members.Count; i++)
            {
                var creature = Session.Party.Members[i];
                (string requirement, string action) = centerLesson switch
                {
                    CenterLesson.ShellCalm => (Session.ShellCalmRequirement(creature), "贝壳 ×1、花粉 ×1 学习"),
                    CenterLesson.PrismRelay => (Session.PrismRelayRequirement(creature), "晶尘 ×2 学习"),
                    CenterLesson.CoralWard => (Session.CoralWardRequirement(creature), "珊枝 ×1、贝壳 ×1 学习"),
                    _ => (Session.HarborWardRequirement(creature), "花粉 ×2、露水 ×1 学习")
                };
                if (!DrawCenterCompanionAction(creature, new Rect(158, 318 + i * 47, 960, 43), requirement, action)) continue;
                switch (centerLesson)
                {
                    case CenterLesson.ShellCalm: Session.TeachShellCalm(creature.instanceId); break;
                    case CenterLesson.PrismRelay: Session.TeachPrismRelay(creature.instanceId); break;
                    case CenterLesson.CoralWard: Session.TeachCoralWard(creature.instanceId); break;
                    default: Session.TeachHarborWard(creature.instanceId); break;
                }
            }
            CloseButton();
        }

        private bool DrawCenterCompanionAction(CreatureInstance creature, Rect area, string requirement, string action)
        {
            GUI.Box(area, GUIContent.none, card);
            float iconSize = area.height - 6;
            DrawCreature(creature.speciesId, new Rect(area.x + 10, area.y + 3, iconSize, iconSize));
            GUI.Label(new Rect(area.x + 70, area.y + 5, area.width - 395, area.height - 10),
                creature.nickname + "  Lv." + creature.level + "   亲密 " + creature.bond, body);
            bool enabledBefore = GUI.enabled;
            GUI.enabled = enabledBefore && requirement == null;
            bool clicked = GUI.Button(new Rect(area.xMax - 291, area.y + 4, 281, area.height - 8), requirement ?? action, button);
            GUI.enabled = enabledBefore;
            return clicked;
        }

        private void DrawCenterCollection()
        {
            BeginWindow("伙伴收藏册");
            var species = Session.Catalog.Values.Where(value => value.capturable && value.contentReady)
                .OrderBy(value => value.speciesId).ToArray();
            GUI.Label(new Rect(159, 194, 954, 54), "已收集 " + Session.CollectedSpeciesCount + " / " + species.Length
                + " 种。曾同行或寄存的伙伴都会登记，进化形态各算一种。", body);
            for (int i = 0; i < GameSession.CollectionTargets.Length; i++)
            {
                int milestone = GameSession.CollectionTargets[i];
                float y = 260 + i * 77;
                bool claimed = Session.Progress.claimedCollectionRewards.Contains(milestone);
                GUI.Box(new Rect(158, y, 457, 66), GUIContent.none, card);
                GUI.Label(new Rect(169, y + 10, 307, 50), "收集 " + milestone + " 种\n共鸣贝 ×" + Session.CollectionCoinReward(milestone)
                    + "   共鸣胶囊 ×" + (milestone / 6 + 1), small);
                bool enabledBefore = GUI.enabled;
                GUI.enabled = enabledBefore && !claimed && Session.CollectedSpeciesCount >= milestone;
                if (GUI.Button(new Rect(492, y + 9, 112, 48), claimed ? "已领取" : Session.CollectedSpeciesCount < milestone ? "待收集" : "领取奖励", button))
                    Session.ClaimCenterCollection(milestone);
                GUI.enabled = enabledBefore;
            }
            var shelf = new Rect(636, 250, 482, 332);
            GUI.Box(shelf, GUIContent.none, card);
            var contents = new Rect(0, 0, 458, Mathf.Max(316, Mathf.CeilToInt(species.Length / 4f) * 64f));
            scroll = GUI.BeginScrollView(new Rect(643, 256, 466, 320), scroll, contents);
            for (int i = 0; i < species.Length; i++)
            {
                var entry = species[i];
                bool owned = Session.Progress.adoptedSpeciesIds.Contains(entry.speciesId);
                float x = i % 4 * 114f, y = i / 4 * 64f;
                if (owned) DrawCreature(entry.speciesId, new Rect(x + 29, y + 1, 48, 40));
                else GUI.Label(new Rect(x + 43, y + 2, 50, 40), "？", heading);
                string label = owned ? entry.displayName : Session.Progress.discoveredSpeciesIds.Contains(entry.speciesId) ? "已遇见" : "未发现";
                GUI.Label(new Rect(x + 12, y + 40, 105, 23), label, small);
            }
            GUI.EndScrollView();
            if (GUI.Button(new Rect(641, 600, 238, 40), "打开同行图鉴", button)) Session.SetPanel(GamePanel.Journal);
            CloseButton();
        }
    }
}
