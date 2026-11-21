using MistIsle.Creatures;
using MistIsle.Items;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private enum CampfireView { Standard, Experiment, Notebook }
        private static readonly string[] campfireTabs = { "常用配方", "自由试制", "试制手记" };
        private CampfireView campfireView;
        private int experimentSelection;
        private CampfireRecipe lastExperiment;
        private bool lastExperimentDiscovered;

        private void ResetCampfireView()
        {
            campfireView = CampfireView.Standard;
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
                if (GUI.Button(area, campfireTabs[i], active ? craftRecipeAction : button) && !active)
                {
                    campfireView = (CampfireView)i;
                    scroll = Vector2.zero;
                }
            }
        }

        private void DrawCampfireExperiment()
        {
            GUI.Label(new Rect(160, 231, 955, 31),
                "任选两到三份原料，可重复投放。初次随机产出，手记会留存原料和用量。", small);
            int selectedCount = CampfireExperiments.MaterialCount(experimentSelection);
            for (int i = 0; i < CampfireExperiments.Materials.Count; i++)
                DrawExperimentMaterial(i, new Rect(160 + i * 189f, 266, 178, 116), selectedCount);

            CampfireRecipe known = Session.FindCampfireMixture(experimentSelection);
            CampfireRecipe shown = lastExperiment ?? known;
            DrawRule(new Rect(160, 394, 961, 105), InventoryDetailPaper);
            DrawRule(new Rect(175, 410, 73, 73), InventorySlate);
            if (shown == null)
            {
                GUI.Label(new Rect(175, 410, 73, 73), "？", new GUIStyle(inventorySlotName) { fontSize = 27 });
                GUI.Label(new Rect(263, 407, 793, 35), "等待试制", body);
                GUI.Label(new Rect(263, 449, 795, 28), "原料和份量会影响产物出现的机会。", small);
            }
            else
            {
                DrawItemIcon(shown.outputItemId, new Rect(183, 418, 57, 57));
                string status = lastExperimentDiscovered ? "新配方已记下" : "已记录配方";
                GUI.Label(new Rect(263, 407, 795, 35), $"{shown.displayName} ×{shown.outputAmount}　·　{status}", body);
                GUI.Label(new Rect(263, 449, 795, 33), CampfireExperiments.Use(shown.outputItemId), small);
            }

            GUI.Label(new Rect(161, 512, 173, 30), $"已选 {selectedCount} / {CampfireExperiments.MaxMaterials} 份", inventoryMaterial);
            if (selectedCount > 0 && GUI.Button(new Rect(299, 506, 131, 42), "清空原料", button))
            {
                experimentSelection = 0;
                lastExperiment = null;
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

        private void DrawExperimentMaterial(int index, Rect area, int selectedCount)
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
            GUI.enabled = enabled && quantity < count && selectedCount < CampfireExperiments.MaxMaterials;
            bool add = GUI.Button(new Rect(area.x + 130, area.y + 71, 35, 32), "+", button);
            GUI.enabled = enabled;
            if (!remove && !add) return;
            experimentSelection = CampfireExperiments.WithMaterialQuantity(experimentSelection, index, quantity + (add ? 1 : -1));
            lastExperiment = null;
            lastExperimentDiscovered = false;
        }
    }
}
