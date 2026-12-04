using System.Collections.Generic;
using System.Linq;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed class FieldHabitatRecord
    {
        public DesignPackNode Node { get; }
        public string Name { get; }

        internal FieldHabitatRecord(DesignPackNode node, string name)
        {
            Node = node;
            Name = name;
        }

        public Vector2 ChartPosition => DesignPackEncounterZone.TryGetWorldBounds(Node, out var bounds)
            ? bounds.center : Node.Position;
    }

    public static class FieldHabitatRecords
    {
        private static readonly (string Sign, string Encounter, string Name, string NamedSpecies)[] Locations = {
            ("M01_FOREST_SCOUT_SIGN", DesignPackTidewindGeometry.EncounterGrass, "北路高草", "wild-01"),
            (DesignPackNarrative.ForestSouthEntry, "M02_FIREFLY_MEADOW", "萤火草甸", "wild-05"),
            (DesignPackRuinsGeometry.ArrivalSnailSign, "M03_CRYSTAL_SNAIL_SIGHTING", "罗盘前庭东北", "wild-09"),
            ("M03_TIDE_TEMPLE", DesignPackRuinsGeometry.TideHabitat, "潮汐神殿浅湾", null),
            ("M03_CRYSTAL_ARCHIVE", DesignPackRuinsGeometry.CrystalHabitat, "档案馆外晶簇", null)
        };

        public static bool KnowsSpecies(WorldSaveData progress, string speciesId)
            => !string.IsNullOrEmpty(speciesId) && (progress.discoveredSpeciesIds.Contains(speciesId) || progress.adoptedSpeciesIds.Contains(speciesId)
                || Locations.Any(location => (location.NamedSpecies == null || location.NamedSpecies == speciesId)
                    && TryReadNode(progress, location.Sign, location.Encounter, out var node)
                    && node.EncounterSpeciesIds.Contains(speciesId)));

        public static IEnumerable<FieldHabitatRecord> ReadFor(WorldSaveData progress, string speciesId)
        {
            if (!KnowsSpecies(progress, speciesId)) yield break;
            foreach (var location in Locations)
            {
                if (!TryReadNode(progress, location.Sign, location.Encounter, out var node)
                    || !node.EncounterSpeciesIds.Contains(speciesId)) continue;
                yield return new FieldHabitatRecord(node, location.Name);
            }
        }

        private static bool TryReadNode(WorldSaveData progress, string sign, string encounter, out DesignPackNode node)
        {
            node = null;
            return progress.storyFlags.Contains(sign) && DesignPackCatalog.TryGetInteraction(encounter, out node)
                && progress.visitedMapIds.Contains(node.RoomId);
        }
    }
}
