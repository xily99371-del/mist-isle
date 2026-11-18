using System.Linq;
using MistIsle.Creatures;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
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
                if (Session.ForestNurseryUnlocked)
                    instruction += "\n花粉 ×2、露水 ×1 可种下森息药草，约 " + GameSession.ForestNurserySeconds / 60 + " 分钟后可照料一位伙伴。";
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
            GUI.Label(new Rect(188, 296, 885, 69), instruction, body);
            GUI.Label(new Rect(188, 385, 885, 35), "背包  野莓 ×" + Session.Inventory.GetCount("berry") + "    露水 ×"
                + Session.Inventory.GetCount("dew") + "    花粉 ×" + Session.Inventory.GetCount("pollen"), small);
            if (plot == null)
            {
                bool enabledBefore = GUI.enabled;
                bool hasDew = Session.Inventory.GetCount("dew") > 0;
                GUI.enabled = enabledBefore && hasDew && Session.Inventory.GetCount("berry") > 0;
                if (GUI.Button(new Rect(161, 482, 248, 51), "播种并浇灌", button)) Session.PlantNurseryPlot();
                if (Session.ForestNurseryUnlocked)
                {
                    GUI.enabled = enabledBefore && hasDew && Session.Inventory.GetCount("pollen") >= 2;
                    if (GUI.Button(new Rect(430, 482, 258, 51), "种植森息药草", button)) Session.PlantForestNurseryPlot();
                }
                GUI.enabled = enabledBefore;
            }
            else if (remaining == 0 && GUI.Button(new Rect(161, 482, 248, 51), "采收并整理苗槽", button)) Session.HarvestNurseryPlot();
            CloseButton();
        }

        private void DrawForestNurseryCare()
        {
            GUI.Label(new Rect(159, 197, 956, 66), "森息药草已经成熟。选择一位随身伙伴，获得 "
                + GameSession.ForestNurseryExperience + " 点经验和 " + GameSession.ForestNurseryBond + " 点亲密度。", body);
            for (int i = 0; i < Session.Party.Members.Count; i++)
            {
                var creature = Session.Party.Members[i];
                if (DrawCenterCompanionAction(creature, i, Session.ForestNurseryCareRequirement(creature), "用药草照料"))
                    Session.TendCompanionWithForestHerbs(creature.instanceId);
            }
        }

        private void DrawCenterTraining()
        {
            BeginWindow("伙伴训练 · 潮息护航");
            GUI.Label(new Rect(159, 197, 956, 66), "为生命最低的出战伙伴回复最多三成体力，并保护它一轮。每位学会的伙伴每场可施展一次。", body);
            for (int i = 0; i < Session.Party.Members.Count; i++)
            {
                var creature = Session.Party.Members[i];
                if (DrawCenterCompanionAction(creature, i, Session.HarborWardRequirement(creature), "花粉 ×2、露水 ×1 学习"))
                    Session.TeachHarborWard(creature.instanceId);
            }
            CloseButton();
        }

        private bool DrawCenterCompanionAction(CreatureInstance creature, int index, string requirement, string action)
        {
            float y = 260 + index * 57;
            GUI.Box(new Rect(158, y, 960, 51), GUIContent.none, card);
            DrawCreature(creature.speciesId, new Rect(168, y + 3, 45, 45));
            GUI.Label(new Rect(228, y + 8, 620, 40), creature.nickname + "  Lv." + creature.level + "   亲密 " + creature.bond, body);
            bool enabledBefore = GUI.enabled;
            GUI.enabled = enabledBefore && requirement == null;
            bool clicked = GUI.Button(new Rect(827, y + 5, 281, 41), requirement ?? action, button);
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
            CloseButton();
        }
    }
}
