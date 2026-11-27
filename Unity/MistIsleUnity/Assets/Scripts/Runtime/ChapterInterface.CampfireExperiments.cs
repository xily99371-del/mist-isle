using MistIsle.Creatures;
using MistIsle.Items;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private enum CampfireView { Standard, Experiment, Notebook }
        private static readonly string[] campfireTabs = { "常用配方", "自定义合成", "试制手记" };
        private CampfireView campfireView;
        private bool useRefinedMaterials;
        private int experimentSelection;
        private CampfireRecipe lastExperiment;
        private bool lastExperimentDiscovered;

        private void ResetCampfireView()
        {
            campfireView = CampfireView.Standard;
            useRefinedMaterials = false;
            experimentSelection = 0;
            lastExperiment = null;
            lastExperimentDiscovered = false;
        }

        private void DrawCampfireTabs()
        {
            for (int i = 0; i < campfireTabs.Length; i++)
            {
                var area = new Rect(160 + i * 181, 194, 165, 29);
                bool active = (int)campfireView == i;
                bool inviteExperiment = campfireView == CampfireView.Standard && i == (int)CampfireView.Experiment;
                if (GUI.Button(area, campfireTabs[i], active || inviteExperiment ? craftRecipeAction : button) && !active)
                {
                    campfireView = (CampfireView)i;
                    scroll = Vector2.zero;
                }
            }
        }

        private void DrawCampfireExperiment()
        {
            if (GUI.Button(new Rect(160, 232, 128, 28), "采集原料", useRefinedMaterials ? button : craftRecipeAction))
                useRefinedMaterials = false;
            if (GUI.Button(new Rect(299, 232, 128, 28), "试制材料", useRefinedMaterials ? craftRecipeAction : button))
                useRefinedMaterials = true;
            GUI.Label(new Rect(446, 231, 665, 31), useRefinedMaterials
                ? "加一份试制材料，有机会试出共鸣砂。" : "点击材料投放，可重复选择。新组合随机产出，配方会自动记下。", small);
            int start = useRefinedMaterials ? CampfireExperiments.RawMaterialCount : 0;
            int end = useRefinedMaterials ? CampfireExperiments.Materials.Count : CampfireExperiments.RawMaterialCount;
            for (int i = start; i < end; i++)
                DrawExperimentMaterial(i, new Rect(160 + (i - start) * 189f, 266, 178, 116));

            DrawExperimentSlots();
            int selectedCount = CampfireExperiments.MaterialCount(experimentSelection);

            CampfireRecipe known = Session.FindCampfireMixture(experimentSelection);
            CampfireRecipe shown = lastExperiment ?? known;
            DrawRule(new Rect(534, 394, 587, 105), InventoryDetailPaper);
            var outputIcon = new Rect(545, 410, 73, 73);
            DrawRule(outputIcon, InventorySlate);
            if (shown == null)
            {
                GUI.Label(outputIcon, "？", inventorySlotName);
                GUI.Label(new Rect(633, 407, 470, 35), "未知产物", body);
                GUI.Label(new Rect(633, 447, 470, 39), "原料和用量会影响产出机会。", small);
            }
            else
            {
                DrawItemIcon(shown.outputItemId, new Rect(553, 418, 57, 57));
                string status = lastExperimentDiscovered ? "新配方已解锁" : lastExperiment != null ? "制作完成" : "已记录配方";
                GUI.Label(new Rect(633, 407, 470, 35), $"{shown.displayName} ×{shown.outputAmount}　·　{status}", body);
                GUI.Label(new Rect(633, 440, 470, 47), CampfireExperiments.Use(shown.outputItemId), small);
            }

            GUI.Label(new Rect(161, 512, 173, 30), $"已选 {selectedCount} / {CampfireExperiments.MaxMaterials} 份", inventoryMaterial);
            if (selectedCount > 0 && GUI.Button(new Rect(299, 506, 131, 42), "清空原料", button))
            {
                experimentSelection = 0;
                lastExperiment = null;
                lastExperimentDiscovered = false;
            }
            if (lastExperiment != null && GUI.Button(new Rect(682, 504, 188, 49), "查看试制手记", button))
            {
                campfireView = CampfireView.Notebook;
                scroll = Vector2.zero;
            }

            string requirement = Session.CampfireExperimentRequirement(experimentSelection);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && requirement == null;
            string action = requirement ?? (known == null ? "开始试制" : "照方制作");
            if (GUI.Button(new Rect(888, 504, 224, 49), action, requirement == null ? craftRecipeAction : button))
            {
                var result = Session.TryCampfireExperiment(experimentSelection);
                if (result != null)
                {
                    lastExperiment = result;
                    lastExperimentDiscovered = known == null;
                    experimentSelection = 0;
                }
            }
            GUI.enabled = enabled;
        }

        private void DrawExperimentSlots()
        {
            DrawRule(new Rect(160, 394, 363, 105), InventoryDetailPaper);
            GUI.Label(new Rect(172, 396, 335, 26), "投料槽 · 点击已投材料可取回", small);
            int slot = 0;
            for (int i = 0; i < CampfireExperiments.Materials.Count; i++)
            {
                int amount = CampfireExperiments.MaterialQuantity(experimentSelection, i);
                for (int portion = 0; portion < amount; portion++)
                {
                    var area = ExperimentSlot(slot++);
                    DrawRule(area, InventorySlate);
                    DrawItemIcon(CampfireExperiments.Materials[i], new Rect(area.x + 12, area.y + 6, 40, 40));
                    if (GUI.Button(area, GUIContent.none, GUIStyle.none)) ChangeExperimentQuantity(i, amount - 1);
                }
            }
            for (; slot < CampfireExperiments.MaxMaterials; slot++)
            {
                var area = ExperimentSlot(slot);
                DrawRule(area, InventoryLineColor);
                GUI.Label(area, "空", inventoryCentered);
            }
        }

        private static Rect ExperimentSlot(int slot) => new Rect(172 + 75 * slot, 428, 64, 52);

        private void DrawExperimentMaterial(int index, Rect area)
        {
            string item = CampfireExperiments.Materials[index];
            int count = Session.Inventory.GetCount(item);
            int quantity = CampfireExperiments.MaterialQuantity(experimentSelection, index);
            DrawRule(area, quantity > 0 ? new Color(.77f, .63f, .36f) : InventoryLineColor);
            DrawRule(new Rect(area.x + 2, area.y + 2, area.width - 4, area.height - 4),
                quantity > 0 ? InventorySlateSelected : count > 0 ? InventorySlate : new Color(.86f, .85f, .76f));
            DrawRule(new Rect(area.x + 11, area.y + 10, 52, 52), InventorySlate);
            DrawItemIcon(item, new Rect(area.x + 17, area.y + 16, 40, 40));
            GUI.Label(new Rect(area.x + 73, area.y + 7, 98, 31), GameCatalog.ItemName(item), count > 0 ? accent : small);
            GUI.Label(new Rect(area.x + 73, area.y + 35, 98, 30), $"持有 ×{count}", count > 0 ? accent : small);
            DrawRule(new Rect(area.x + 11, area.y + 69, 156, 36), InventoryDetailPaper);
            GUI.Label(new Rect(area.x + 49, area.y + 69, 80, 36), $"{quantity} 份", inventoryCentered);

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && quantity > 0;
            bool remove = GUI.Button(new Rect(area.x + 13, area.y + 71, 35, 32), "−", button);
            GUI.enabled = enabled && quantity < count && CampfireExperiments.MaterialCount(experimentSelection) < CampfireExperiments.MaxMaterials;
            bool addFromCard = GUI.Button(new Rect(area.x + 4, area.y + 4, area.width - 8, 61), GUIContent.none, GUIStyle.none);
            bool add = GUI.Button(new Rect(area.x + 130, area.y + 71, 35, 32), "+", button);
            GUI.enabled = enabled;
            if (add || addFromCard) ChangeExperimentQuantity(index, quantity + 1);
            if (remove) ChangeExperimentQuantity(index, quantity - 1);
        }

        private void ChangeExperimentQuantity(int index, int quantity)
        {
            experimentSelection = CampfireExperiments.WithMaterialQuantity(experimentSelection, index, quantity);
            lastExperiment = null;
            lastExperimentDiscovered = false;
        }
    }
}
