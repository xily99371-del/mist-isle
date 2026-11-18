using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The temple's walkable cistern gallery and upper tide record chamber.</summary>
    internal static class DesignPackTideTempleInterior
    {
        internal static readonly Vector2 RecordPosition = new Vector2(15f, 18.25f);
        internal static readonly Vector2 GatherPosition = new Vector2(26.1f, 13.8f);

        internal static void Build(DesignPackRuinsInterior room)
        {
            room.Floor("Weathered temple entrance gallery", new Rect(2f, 2f, 26f, 5f), 0);
            room.Floor("Tide cistern central promenade", new Rect(10.7f, 6.4f, 8.6f, 12.05f), 1);
            room.Floor("Dry north cross gallery", new Rect(2f, 18.45f, 26f, 3f), 3);
            BuildSideGallery(room, 5.5f, 8.1f, 10.7f);
            BuildSideGallery(room, 19.3f, 21.9f, 19.3f);
            BuildRaisedCourt(room);
            BuildShrine(room);
            BuildPollenNiche(room);
        }

        private static void BuildSideGallery(DesignPackRuinsInterior room, float bank, float axis, float innerBank)
        {
            room.Water("Deep connected tidal basin", new Rect(bank, 7.05f, 5.2f, 11.4f));
            room.Wall("Weathered basin south cap", new Rect(bank - .06f, 6.55f, 5.32f, .5f), 1);
            room.Wall("Weathered basin headstone", new Rect(bank - .06f, 17.95f, 5.32f, .5f), 1);
            room.Floor("Stone rim above the cistern wall", new Rect(innerBank - .23f, 7.1f, .46f, 11.3f), 3);

            // Inlet buttresses rise from the solid basin cap, leaving the upper cross-gallery open.
            room.Wall("West inlet socket", new Rect(axis - 2.22f, 17.41f, 1.15f, .62f), 0);
            room.Wall("East inlet socket", new Rect(axis + 1.07f, 17.41f, 1.15f, .62f), 0);
            room.Vault("Stone vault between inlet piers", new Vector2(axis, 20.35f), 1.64f, 1.20f, 1);
            room.Prop("West inlet buttress", "MapDesignAdditions/IslandStoneColumnV1",
                new Vector2(axis - 1.64f, 17.82f), 3.84f);
            room.Prop("East inlet buttress", "MapDesignAdditions/IslandStoneColumnV1",
                new Vector2(axis + 1.64f, 17.82f), 3.84f);
            foreach (float y in new[] { 8.15f, 12.2f, 16.1f })
            {
                room.Casework("Stone-set gallery pier foundation", new Rect(innerBank - .60f, y - .12f, 1.2f, 1.02f), 1);
                room.Prop("Tidal gallery limestone column", "MapDesignAdditions/IslandStoneColumnV1",
                    new Vector2(innerBank, y), 4.52f, new Vector2(.84f, .54f));
            }

            room.Prop("Low moss on the south basin lip", "MapDesignAdditions/ForestShrub",
                new Vector2(axis - 1.76f, 6.32f), .87f);
            room.Prop("Shells left at the sluice edge", "MapDesignAdditions/ShellBankV1",
                new Vector2(axis + 1.73f, 6.44f), .72f);
            room.Lamp("Turquoise light reflected from the basin inlet", new Vector2(axis, 16.55f),
                new Color(.35f, .85f, 1f), 6.15f, .34f);
            room.Lamp("Shallow glow below the colonnade", new Vector2(axis, 9.15f),
                new Color(.30f, .74f, .96f), 4.7f, .17f);
        }

        private static void BuildRaisedCourt(DesignPackRuinsInterior room)
        {
            room.Floor("Upper blue stone tide court", new Rect(11.55f, 10.1f, 6.9f, 8.36f), 3);
            room.Wall("West stair cheek", new Rect(10.94f, 9.1f, 1.3f, .66f), 1);
            room.Wall("East stair cheek", new Rect(17.76f, 9.1f, 1.3f, .66f), 1);
            room.Stairs("Climbable temple stairs", new Rect(12.17f, 7.85f, 5.66f, 3.15f), 1);
            room.Inlay("Worn tide compass in the court", new Rect(12.45f, 11.8f, 5.1f, 4.1f), 1);
            room.Prop("Lantern at the west stair", "Environment/Lantern", new Vector2(11.86f, 7.6f), 1.55f, new Vector2(.38f, .28f));
            room.Prop("Lantern at the east stair", "Environment/Lantern", new Vector2(18.14f, 7.6f), 1.55f, new Vector2(.38f, .28f));
            room.Lamp("Warm guidance on the lower stair", new Vector2(15f, 8.48f), new Color(1f, .86f, .61f), 5f, .19f);
        }

        private static void BuildShrine(DesignPackRuinsInterior room)
        {
            room.Prop("Tide shrine archive arch", "MapDesignAdditions/LighthouseCloisterArchV1",
                new Vector2(15f, 18.85f), 5.12f);
            room.Box("West foot of the record arch", new Vector2(12.95f, 19.17f), new Vector2(.92f, .56f));
            room.Box("East foot of the record arch", new Vector2(17.05f, 19.17f), new Vector2(.92f, .56f));
            room.Prop("West shelf of worn tide markers", "MapDesignAdditions/IslandStoneColumnV1",
                new Vector2(11.94f, 17.35f), 2.38f, new Vector2(.68f, .50f));
            room.Prop("East shelf of worn tide markers", "MapDesignAdditions/IslandStoneColumnV1",
                new Vector2(18.06f, 17.35f), 2.38f, new Vector2(.68f, .50f));
            room.Lamp("Blue glow in the tide record alcove", new Vector2(15f, 19f), new Color(.43f,.86f,1f), 5.65f, .38f);
            room.Record("M03_CISTERN_RECORD", RecordPosition);
        }

        private static void BuildPollenNiche(DesignPackRuinsInterior room)
        {
            room.Prop("Slaty bank beside the pollen bed", "Environment/RockLarge", new Vector2(27.10f, 14.58f),
                1.32f, new Vector2(.74f, .48f));
            room.Prop("Pale flowers on the eastern gallery", "Environment/FlowerWhite", new Vector2(26.78f, 13.46f), .58f);
            room.Prop("Cistern ferns in the stone joints", "MapDesignAdditions/ForestShrub", new Vector2(27.02f, 12.95f), .85f);
            room.Lamp("Cool reflection on the flower bank", new Vector2(26.35f, 14.03f), new Color(.65f, .87f, 1f), 3.7f, .18f);
            room.Gather("M03_CISTERN_POLLEN", GatherPosition, "Environment/FlowerBlue");
        }
    }
}
