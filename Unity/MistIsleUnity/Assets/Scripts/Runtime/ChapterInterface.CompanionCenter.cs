using System.Linq;
using MistIsle.Creatures;
using MistIsle.Items;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private enum CenterLesson { HarborWard, ShellCalm, PrismRelay }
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
            long remaining = Session.NurseryRemaining(plot);
            bool forestHerbs = plot != null && plot.forestHerbs;
            bool canGrowForestHerbs = Session.ForestNurseryUnlocked;
            int compost = Session.Inventory.GetCount(CampfireExperiments.SproutCompost);
            if (forestHerbs && remaining == 0)
            {
                DrawForestNurseryCare();
                CloseButton();
                return;
            }

            GUI.Box(new Rect(160, 209, 960, 234), GUIContent.none, card);
            string plotTitle;
            string instruction;
            if (plot == null)
            {
                plotTitle = "空苗槽";
                instruction = "消耗野莓 ×1、露水 ×1，种下伙伴的野莓。";
                if (canGrowForestHerbs)
                    instruction += "\n森息药草消耗花粉 ×2、露水 ×1，约 " + GameSession.ForestNurserySeconds / 60 + " 分钟成熟。"
                        + "\n拌入森芽培土 ×1，只需花粉 ×1、露水 ×1，约 " + GameSession.ForestNurseryCompostSeconds / 60 + " 分钟成熟。";
            }
            else if (remaining > 0)
            {
                plotTitle = forestHerbs ? "森息药草生长中" : "幼苗生长中";
                instruction = "还需约 " + remaining + " 秒。离开院馆或退出游戏后，幼苗仍会生长。";
            }
            else
            {
                plotTitle = "野莓丛已成熟";
                instruction = "可采收野莓 ×3、花粉 ×2。花粉可在训练台换取招式指导。";
            }
            GUI.Label(new Rect(188, 233, 850, 44), plotTitle, heading);
            GUI.Label(new Rect(188, 296, 885, 83), instruction, body);
            GUI.Label(new Rect(188, 385, 885, 35), "背包  野莓 ×" + Session.Inventory.GetCount("berry") + "    露水 ×"
                + Session.Inventory.GetCount("dew") + "    花粉 ×" + Session.Inventory.GetCount("pollen")
                + (canGrowForestHerbs ? "    森芽培土 ×" + compost : ""), small);
            if (plot == null)
            {
                bool enabledBefore = GUI.enabled;
                bool hasDew = Session.Inventory.GetCount("dew") > 0;
                int pollen = Session.Inventory.GetCount("pollen");
                GUI.enabled = enabledBefore && hasDew && Session.Inventory.GetCount("berry") > 0;
                if (GUI.Button(new Rect(161, 482, 248, 51), "播种并浇灌", button)) Session.PlantNurseryPlot();
                if (canGrowForestHerbs)
                {
                    GUI.enabled = enabledBefore && hasDew && pollen >= 2;
                    if (GUI.Button(new Rect(430, 482, 258, 51), "种植森息药草", button)) Session.PlantForestNurseryPlot();
                    GUI.enabled = enabledBefore && hasDew && pollen > 0 && compost > 0;
                    if (GUI.Button(new Rect(709, 482, 294, 51), "拌入森芽培土种植", button)) Session.PlantForestNurseryWithCompost();
                }
                GUI.enabled = enabledBefore;
            }
            else if (remaining == 0 && GUI.Button(new Rect(161, 482, 248, 51), "采收并整理苗槽", button)) Session.HarvestNurseryPlot();
            CloseButton();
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
            DrawRule(new Rect(158 + (int)centerLesson * 237, 238, 219, 3), new Color(.30f, .56f, .46f));
            string supplies = centerLesson switch
            {
                CenterLesson.ShellCalm => $"贝壳 ×{Session.Inventory.GetCount("shell")}  花粉 ×{Session.Inventory.GetCount("pollen")}",
                CenterLesson.PrismRelay => $"{GameCatalog.ItemName("crystal")} ×{Session.Inventory.GetCount("crystal")}",
                _ => $"花粉 ×{Session.Inventory.GetCount("pollen")}  露水 ×{Session.Inventory.GetCount("dew")}"
            };
            GUI.Label(new Rect(873, 204, 241, 28), supplies, small);
            int calmBonus = Mathf.RoundToInt(BattleSession.ShellCalmCaptureBonus * 100f);
            string lesson = centerLesson switch
            {
                CenterLesson.ShellCalm when Session.ShellCalmTrainingUnlocked =>
                    "在普通野生遭遇中占用一次行动。之后本场投喂和捕获机会最多提高 " + calmBonus + " 个百分点，全队限用一次。",
                CenterLesson.ShellCalm => "拾光把方法记在营地东南的贝滩路牌上。读完后，带一枚空贝壳和一份花粉回来。",
                CenterLesson.PrismRelay when Session.PrismRelayTrainingUnlocked =>
                    $"同一轮让两位伙伴先后以不同属性的技能命中守卫。\n受训者接力时额外削减最多 {BattleSession.PrismRelayGuardBonus} 点架势，全队每场一次。",
                CenterLesson.PrismRelay => "先去晶簇档案馆的东廊查看晶样标签，带两份晶尘回到训练台。",
                _ => "回复体力最低的出战伙伴最多三成体力，并保护它一轮。每位学会的伙伴每场可施展一次。"
            };
            GUI.Label(new Rect(159, 248, 956, 55), lesson, body);
            for (int i = 0; i < Session.Party.Members.Count; i++)
            {
                var creature = Session.Party.Members[i];
                (string requirement, string action) = centerLesson switch
                {
                    CenterLesson.ShellCalm => (Session.ShellCalmRequirement(creature), "贝壳 ×1、花粉 ×1 学习"),
                    CenterLesson.PrismRelay => (Session.PrismRelayRequirement(creature), "晶尘 ×2 学习"),
                    _ => (Session.HarborWardRequirement(creature), "花粉 ×2、露水 ×1 学习")
                };
                if (!DrawCenterCompanionAction(creature, new Rect(158, 310 + i * 47, 960, 43), requirement, action)) continue;
                switch (centerLesson)
                {
                    case CenterLesson.ShellCalm: Session.TeachShellCalm(creature.instanceId); break;
                    case CenterLesson.PrismRelay: Session.TeachPrismRelay(creature.instanceId); break;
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
