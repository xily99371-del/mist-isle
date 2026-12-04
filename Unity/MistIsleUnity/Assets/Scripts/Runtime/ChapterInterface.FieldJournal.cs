using System.Linq;
using MistIsle.Creatures;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private static readonly (string Ability, string Label)[] JournalAbilities = {
            ("verdant", "树根桥、藤径"), ("tide", "潮汐水路"), ("crystal", "导能、碎石径")
        };
        private string journalSpeciesId;
        private (FieldHabitatRecord Habitat, string SpeciesName) pendingHabitat;
        private (FieldHabitatRecord Habitat, string SpeciesName) focusedHabitat;

        private void DrawJournal()
        {
            BeginWindow("同行图鉴");
            var progress = Session.Progress;
            var species = Session.Catalog.Values.Where(entry => entry.capturable && entry.contentReady)
                .OrderByDescending(entry => progress.adoptedSpeciesIds.Contains(entry.speciesId))
                .ThenByDescending(entry => FieldHabitatRecords.KnowsSpecies(progress, entry.speciesId))
                .ThenBy(entry => entry.displayName, System.StringComparer.Ordinal).ToArray();
            int known = species.Count(entry => FieldHabitatRecords.KnowsSpecies(progress, entry.speciesId));
            GUI.Label(new Rect(164, 187, 380, 30), $"已结伴 {Session.CollectedSpeciesCount} / {species.Length}　已记录 {known}", small);

            var current = species.FirstOrDefault(entry => entry.speciesId == journalSpeciesId)
                ?? species.FirstOrDefault(entry => FieldHabitatRecords.KnowsSpecies(progress, entry.speciesId));
            GUI.Box(new Rect(155, 223, 385, 354), GUIContent.none, card);
            scroll = GUI.BeginScrollView(new Rect(162, 229, 372, 342), scroll,
                new Rect(0, 0, 351, Mathf.Max(342, species.Length * 54)));
            for (int i = 0; i < species.Length; ++i)
            {
                var entry = species[i];
                string id = entry.speciesId;
                bool seen = FieldHabitatRecords.KnowsSpecies(progress, id);
                float y = i * 54;
                if (GUI.Button(new Rect(0, y, 345, 48), GUIContent.none, button))
                {
                    journalSpeciesId = id;
                    current = entry;
                }
                if (current == entry) DrawRule(new Rect(0, y, 5, 48), new Color(.24f, .53f, .47f));
                if (seen) DrawCreature(id, new Rect(12, y + 4, 47, 40));
                else GUI.Label(new Rect(24, y + 8, 35, 35), "？", body);
                GUI.Label(new Rect(68, y + 8, 154, 33), seen ? entry.displayName : "待发现", body);
                if (seen)
                {
                    string status = progress.adoptedSpeciesIds.Contains(id) ? "已结伴"
                        : progress.discoveredSpeciesIds.Contains(id) ? "已遇见" : "已读踪迹";
                    GUI.Label(new Rect(229, y + 10, 109, 28), status, small);
                }
            }
            GUI.EndScrollView();

            GUI.Box(new Rect(557, 223, 559, 354), GUIContent.none, card);
            if (current != null && FieldHabitatRecords.KnowsSpecies(progress, current.speciesId)) DrawJournalEntry(current);
            else GUI.Label(new Rect(583, 264, 490, 83), "遇见新的伙伴后，图鉴会记录它的属性和食物偏好。\n沿途的栖地线索可以带你回到野外寻找它。", body);
            CloseButton();
        }

        private void DrawJournalEntry(CreatureSpecies species)
        {
            DrawCreature(species.speciesId, new Rect(577, 239, 112, 107));
            GUI.Label(new Rect(705, 237, 379, 47), species.displayName, heading);
            GUI.Label(new Rect(705, 289, 389, 32), ElementName(species.primaryElement) + "属性", body);
            if (species.preferredFoodIds.Count > 0)
            {
                DrawItemIcon(species.preferredFoodIds[0], new Rect(704, 328, 31, 31));
                GUI.Label(new Rect(743, 326, 356, 35), "喜欢 " + string.Join("、", species.preferredFoodIds.Select(GameCatalog.ItemName)), body);
            }

            string abilities = string.Join("、", JournalAbilities.Where(entry => GameSession.SupportsDesignFieldAbility(species, entry.Ability))
                .Select(entry => entry.Label));
            if (abilities.Length != 0) GUI.Label(new Rect(583, 362, 510, 29), "探索能力　" + abilities, small);
            if (abilities.Length == 0 || (species.evolutionTarget == null && species.dislikedFoodIds.Count == 0))
                GUI.Label(new Rect(583, abilities.Length == 0 ? 362 : 389, 510, abilities.Length == 0 ? 53 : 45), species.fieldLore, small);
            if (species.evolutionTarget != null)
                GUI.Label(new Rect(583, 396, 510, 32), $"进化条件　Lv.{species.evolutionLevel}　亲密 {species.evolutionBond}", small);
            else if (species.dislikedFoodIds.Count > 0)
                GUI.Label(new Rect(583, 396, 510, 32), "不喜欢 " + string.Join("、", species.dislikedFoodIds.Select(GameCatalog.ItemName)), small);

            float y = 434f;
            foreach (var habitat in FieldHabitatRecords.ReadFor(Session.Progress, species.speciesId))
            {
                var map = DesignPackCatalog.GetMap(habitat.Node.RoomId);
                GUI.Box(new Rect(581, y, 510, 51), GUIContent.none, card);
                GUI.Label(new Rect(591, y + 2, 331, 25), map.Name + " · " + habitat.Name, small);
                GUI.Label(new Rect(591, y + 24, 328, 28), $"野生 Lv.{habitat.Node.MinLevel}–{habitat.Node.MaxLevel}", small);
                if (GUI.Button(new Rect(933, y + 6, 149, 39), "查看航图", button))
                    TryOpenFieldHabitat(species.speciesId, habitat.Node.Id);
                y += 57f;
            }
            if (y == 434f && species.speciesId.StartsWith("wild-", System.StringComparison.Ordinal))
                GUI.Label(new Rect(583, 448, 497, 78), "栖地待记录。阅读草丛附近的巡路牌或遗迹记录后，可以在航图上追寻。", small);
        }

        internal bool TryOpenFieldHabitat(string speciesId, string nodeId)
        {
            if (Session.Panel != GamePanel.Journal || !Session.Catalog.TryGetValue(speciesId, out var species)
                || !species.capturable || !species.contentReady) return false;
            var habitat = FieldHabitatRecords.ReadFor(Session.Progress, speciesId).FirstOrDefault(entry => entry.Node.Id == nodeId);
            if (habitat == null) return false;
            pendingHabitat = (habitat, species.displayName);
            Session.SetPanel(GamePanel.WorldMap);
            return true;
        }

        private void OpenChartView()
        {
            focusedHabitat = pendingHabitat;
            pendingHabitat = default;
            if (focusedHabitat.Habitat != null)
            {
                selectedMap = DesignPackCatalog.GetMap(focusedHabitat.Habitat.Node.RoomId).Index;
                showCenterMap = false;
                shownChamber = null;
                return;
            }
            selectedMap = DesignPackCatalog.GetMap(Session.Progress.roomId).Index;
            showCenterMap = Session.Progress.roomId == DesignPackCompanionCenter.RoomId;
            shownChamber = DesignPackRuinsInterior.ForRoom(Session.Progress.roomId);
        }
    }
}
