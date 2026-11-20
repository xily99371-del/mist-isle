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
                "任选两到三种原料，每种用一份。第一次试出随机材料，同样的组合可以照方制作。", small);
            for (int i = 0; i < CampfireExperiments.Materials.Count; i++)
                DrawExperimentMaterial(i, new Rect(160 + i * 189f, 271, 178, 90));

            CampfireRecipe known = Session.FindCampfireMixture(experimentSelection);
            CampfireRecipe shown = lastExperiment ?? known;
            DrawRule(new Rect(160, 382, 961, 105), InventoryDetailPaper);
            DrawRule(new Rect(175, 396, 73, 73), InventorySlate);
            if (shown == null)
            {
                GUI.Label(new Rect(175, 396, 73, 73), "？", new GUIStyle(inventorySlotName) { fontSize = 27 });
                GUI.Label(new Rect(263, 396, 793, 35), "等待试制", body);
                GUI.Label(new Rect(263, 437, 795, 28), "原料会影响出现机会。试出新材料后，组合会记入试制手记。", small);
            }
            else
            {
                DrawItemIcon(shown.outputItemId, new Rect(183, 404, 57, 57));
                string status = lastExperimentDiscovered ? "新配方已记下" : "已记录配方";
                GUI.Label(new Rect(263, 396, 795, 35), $"{shown.displayName} ×{shown.outputAmount}　·　{status}", body);
                GUI.Label(new Rect(263, 437, 795, 33), CampfireExperiments.Use(shown.outputItemId), small);
            }

            int selectedCount = CampfireExperiments.MaterialCount(experimentSelection);
            GUI.Label(new Rect(161, 512, 173, 30), $"已选 {selectedCount} / {CampfireExperiments.MaxMaterials}", inventoryMaterial);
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

        private void DrawExperimentMaterial(int index, Rect area)
        {
            string item = CampfireExperiments.Materials[index];
            int count = Session.Inventory.GetCount(item);
            int bit = 1 << index;
            bool chosen = (experimentSelection & bit) != 0;
            DrawRule(area, chosen ? new Color(.77f, .63f, .36f) : InventoryLineColor);
            DrawRule(new Rect(area.x + 2, area.y + 2, area.width - 4, area.height - 4),
                chosen ? InventorySlateSelected : count > 0 ? InventorySlate : new Color(.86f, .85f, .76f));
            DrawRule(new Rect(area.x + 11, area.y + 17, 57, 57), InventorySlate);
            DrawItemIcon(item, new Rect(area.x + 18, area.y + 24, 43, 43));
            GUI.Label(new Rect(area.x + 78, area.y + 12, 94, 31), GameCatalog.ItemName(item), count > 0 ? accent : small);
            string message = count == 0 ? "缺料" : chosen ? $"已选 1 / {count}" : $"持有 ×{count}";
            GUI.Label(new Rect(area.x + 78, area.y + 47, 94, 31), message, count > 0 ? accent : small);
            if (count == 0 || !GUI.Button(area, GUIContent.none, GUIStyle.none)) return;
            if (chosen || CampfireExperiments.MaterialCount(experimentSelection) < CampfireExperiments.MaxMaterials)
            {
                experimentSelection ^= bit;
                lastExperiment = null;
                lastExperimentDiscovered = false;
            }
        }
    }
}
