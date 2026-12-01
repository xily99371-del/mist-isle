using System.Collections.Generic;
using MistIsle.Creatures;
using MistIsle.Items;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class GameSession
    {
        private const string ShiguangWorkbenchId = "M00_SHIGUANG_STATION";
        private CampfireRecipe sporeTreatRecipe;
        private bool usingShiguangWorkbench;
        private readonly List<CampfireRecipe> campfireNotebook = new List<CampfireRecipe>();
        private readonly Dictionary<int, CampfireRecipe> discoveredMixtures = new Dictionary<int, CampfireRecipe>();
        private readonly HashSet<string> discoveredMaterials = new HashSet<string>();
        private WorldSaveData notebookJourney;

        public bool CampfireExperimentsUnlocked => OpeningPhase == OpeningStage.Complete
            || OpeningPhase == OpeningStage.None && Party.Count > 0;

        public bool AtShiguangWorkbench => usingShiguangWorkbench && Panel == GamePanel.Campfire && Progress.roomId == "camp-0";
        public bool ShiguangSporeTreatUnlocked => CampfireExperimentsUnlocked
            && Progress.storyFlags.Contains(DesignPackNarrative.ForestWaterfallLookout);
        public CampfireRecipe ShiguangSporeTreatRecipe => sporeTreatRecipe ??= GameCatalog.CreateSporeTreatRecipe();

        private void OpenShiguangWorkbench()
        {
            void Open()
            {
                usingShiguangWorkbench = true;
                SetPanel(GamePanel.Campfire);
            }

            if (Progress.storyFlags.Contains(ShiguangWorkbenchId)) Open();
            else ObserveDesignStory(ShiguangWorkbenchId, Open);
        }

        public IReadOnlyList<CampfireRecipe> CampfireNotebook
        {
            get
            {
                LoadCampfireNotebook();
                return campfireNotebook;
            }
        }

        public CampfireRecipe FindCampfireMixture(int materialMask)
        {
            LoadCampfireNotebook();
            return discoveredMixtures.TryGetValue(materialMask, out var recipe) ? recipe : null;
        }

        public string CampfireExperimentRequirement(int materialMask)
        {
            if (Panel != GamePanel.Campfire || !CampfireExperimentsUnlocked) return "完成首次捕获教学后开放试制";
            if (!CampfireExperiments.IsValidCombination(materialMask)) return "选择两到三份原料";
            for (int i = 0; i < CampfireExperiments.Materials.Count; i++)
            {
                int amount = CampfireExperiments.MaterialQuantity(materialMask, i);
                if (amount > 0 && Inventory.GetCount(CampfireExperiments.Materials[i]) < amount)
                    return "原料不足";
            }
            CampfireRecipe known = FindCampfireMixture(materialMask);
            if (known == null) return CampfireExperiments.HasRoomForOutput(materialMask, Inventory) ? null : "可产出的材料已满";
            if (!CraftingService.CanCraft(Inventory, known, out string reason)) return reason.TrimEnd('。');
            return null;
        }

        public CampfireRecipe TryCampfireExperiment(int materialMask)
        {
            string requirement = CampfireExperimentRequirement(materialMask);
            if (requirement != null) { Notify(requirement); return null; }

            CampfireRecipe known = FindCampfireMixture(materialMask);
            if (known != null)
            {
                Craft(known);
                return known;
            }

            string outputId = CampfireExperiments.PickOutput(materialMask, Inventory, Progress.campfireDiscoveries,
                size => Random.Range(0, size));
            if (outputId == null) { Notify("可产出的材料已满。"); return null; }
            var discovery = new CampfireDiscovery { materialMask = materialMask, outputItemId = outputId };
            CampfireRecipe recipe = CampfireExperiments.CreateDiscoveredRecipe(discovery);
            if (!CraftingService.TryCraft(Inventory, recipe, out string reason))
            {
                Destroy(recipe);
                Notify(reason);
                return null;
            }

            Progress.campfireDiscoveries.Add(discovery);
            RecordCampfireMixture(discovery, recipe);
            Notify("发现新配方：" + recipe.displayName);
            Save(false);
            return recipe;
        }

        private bool CanCraftNotebookRecipe(CampfireRecipe recipe)
        {
            LoadCampfireNotebook();
            return Panel == GamePanel.Campfire && CampfireExperimentsUnlocked && campfireNotebook.Contains(recipe);
        }

        private void LoadCampfireNotebook()
        {
            if (ReferenceEquals(notebookJourney, Progress)) return;
            ClearCampfireNotebook();
            notebookJourney = Progress;
            foreach (var discovery in Progress.campfireDiscoveries)
                RecordCampfireMixture(discovery, CampfireExperiments.CreateDiscoveredRecipe(discovery));
        }

        private void RecordCampfireMixture(CampfireDiscovery discovery, CampfireRecipe recipe)
        {
            discoveredMixtures.Add(discovery.materialMask, recipe);
            campfireNotebook.Insert(discoveredMixtures.Count - 1, recipe);
            string material = discovery.outputItemId;
            if (discoveredMaterials.Add(material) && material != CampfireExperiments.SproutCompost)
                campfireNotebook.Add(CampfireExperiments.CreateRefinement(material));
        }

        private void ClearCampfireNotebook()
        {
            foreach (var recipe in campfireNotebook) Destroy(recipe);
            campfireNotebook.Clear();
            discoveredMixtures.Clear();
            discoveredMaterials.Clear();
        }

        private void OnDestroy()
        {
            ClearCampfireNotebook();
            if (sporeTreatRecipe != null) Destroy(sporeTreatRecipe);
        }
    }
}
