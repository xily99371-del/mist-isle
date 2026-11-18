using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The crystal wing's reading aisles and elevated index gallery.</summary>
    internal static class DesignPackArchiveInterior
    {
        internal static readonly Vector2 RecordPosition = new Vector2(15f, 16.72f);
        internal static readonly Vector2 GatherPosition = new Vector2(24.08f, 16.85f);

        private const string Additions = "MapDesignAdditions/";
        private const string Column = Additions + "IslandStoneColumnV1";
        private const string Crystal = Additions + "CrystalClusterV1";
        private const string ArchiveArt = Additions + "CrystalArchiveFacadeV1";

        internal static void Build(DesignPackRuinsInterior room)
        {
            BuildTerrace(room);
            FurnishGalleries(room);
            BuildIndex(room);
        }

        private static void BuildTerrace(DesignPackRuinsInterior room)
        {
            room.Floor("Archive arrival flagstones", new Rect(13.28f, 2.35f, 3.44f, 11.58f), 1);
            room.Floor("Archive transverse aisle", new Rect(2.65f, 5.28f, 24.7f, 2.4f), 1);
            room.Floor("Warm limestone reading court", new Rect(3f, 7.68f, 9.9f, 5.83f), 3);
            room.Floor("Instrument gallery paving", new Rect(17.12f, 7.68f, 9.92f, 5.83f), 2);
            room.Floor("Raised crystal index floor", new Rect(2.6f, 14.16f, 24.8f, 7.37f), 2);
            room.Floor("Raised aisle from west stair", new Rect(7.52f, 14.16f, 2.75f, 5.93f), 1);
            room.Floor("Raised aisle from east stair", new Rect(19.87f, 14.16f, 2.76f, 5.93f), 1);

            room.Wall("West bookcase terrace face", new Rect(2.14f, 13.58f, 5.18f, .55f), 2);
            room.Wall("Center crystal terrace face", new Rect(10.45f, 13.58f, 9.26f, .55f), 2);
            room.Wall("East instrument terrace face", new Rect(22.78f, 13.58f, 5.08f, .55f), 2);

            foreach (float stair in new[] { 8.9f, 21.25f })
            {
                var approach = new Rect(stair - 1.42f, 12.7f, 2.84f, 1.68f);
                room.Stairs("Archive walkable stone stair", approach, 1);
                room.Box("Archive stair west cheek", new Vector2(approach.xMin + .20f, 13.27f), new Vector2(.34f, .66f));
                room.Box("Archive stair east cheek", new Vector2(approach.xMax - .20f, 13.27f), new Vector2(.34f, .66f));
            }
        }

        private static void FurnishGalleries(DesignPackRuinsInterior room)
        {
            var facade = Resources.Load<Sprite>("Art/" + ArchiveArt);
            if (facade == null) throw new System.InvalidOperationException("Missing authored crystal archive art.");
            var shelves = new[]
            {
                Shelf(room, facade, "West archive bookcase", new Rect(303f, 193f, 257f, 369f)),
                Shelf(room, facade, "East archive bookcase", new Rect(1235f, 191f, 260f, 372f))
            };
            (Vector2 foot, float height, int shelf)[] cases =
            {
                (new Vector2(5.45f, 8.83f), 2.95f, 0), (new Vector2(11.88f, 8.83f), 2.62f, 1),
                (new Vector2(5.45f, 11.53f), 3.13f, 1), (new Vector2(11.88f, 11.53f), 2.90f, 0),
                (new Vector2(17.78f, 9.21f), 2.75f, 0), (new Vector2(25.42f, 9.21f), 2.63f, 1),
                (new Vector2(25.42f, 11.73f), 2.57f, 0),
                (new Vector2(5.28f, 18.86f), 3.5f, 1), (new Vector2(10.26f, 18.86f), 3.55f, 0),
                (new Vector2(19.77f, 18.86f), 3.55f, 1), (new Vector2(24.75f, 18.86f), 3.5f, 0)
            };
            foreach (var entry in cases)
                room.Prop("Archive — carved bookshelf", shelves[entry.shelf], entry.foot, entry.height,
                    new Vector2(entry.height * .66f, .65f));

            foreach (var foot in new[] { new Vector2(4f, 5.5f), new Vector2(12.85f, 5.76f),
                new Vector2(17.2f, 5.76f), new Vector2(26f, 5.5f), new Vector2(3.67f, 17.35f),
                new Vector2(26.34f, 17.35f), new Vector2(12.25f, 19.04f), new Vector2(17.75f, 19.04f) })
            {
                room.Prop("Archive — limestone column", Column, foot, foot.y > 15f ? 4.55f : 3.7f,
                    new Vector2(.78f, .53f));
            }

            room.Prop("Archive — conservation workbench", Additions + "TravelerHutDeskV1", new Vector2(15.1f, 9.65f), 1.92f,
                new Vector2(1.8f, .68f));
            room.Prop("Archive — mapping crates", "Environment/Crate", new Vector2(3.67f, 8.0f), .92f, new Vector2(.70f, .44f));
            room.Prop("Archive — survey lamp", "Environment/Lantern", new Vector2(11.34f, 5.91f), 1.32f);
            room.Prop("Archive — relay crystal in the instrument gallery", Crystal, new Vector2(18.06f, 11.28f), 2.32f,
                new Vector2(1.54f, .87f));
            room.Prop("Archive — sealed specimen crate", "Environment/Crate", new Vector2(26.08f, 7.8f), .9f, new Vector2(.66f, .42f));
            room.Prop("Archive — accession crate", "Environment/Crate", new Vector2(5.25f, 4.03f), .76f, new Vector2(.63f, .42f));
            room.Prop("Archive — preservation barrel", "Environment/Barrel", new Vector2(4.36f, 3.91f), 1.04f, new Vector2(.68f, .48f));

            room.Lamp("Reading aisle amber light", new Vector2(8.0f, 10.45f), new Color(1f, .73f, .39f), 7.5f, .40f);
            room.Lamp("Arrival aisle lamplight", new Vector2(11.36f, 6.78f), new Color(1f, .78f, .46f), 5.9f, .29f);
            room.Lamp("Instrument gallery light", new Vector2(18.0f, 12.27f), new Color(.74f, .57f, 1f), 7.2f, .48f);
        }

        private static Sprite Shelf(DesignPackRuinsInterior room, Sprite facade, string label, Rect fromTop)
        {
            Rect atlas = facade.rect;
            // Sprite.Create expects texture coordinates from the bottom left; the surveyed source rectangles use image coordinates.
            var rect = new Rect(atlas.xMin + fromTop.xMin, atlas.yMax - fromTop.yMax, fromTop.width, fromTop.height);
            var shelf = Sprite.Create(facade.texture, rect, new Vector2(.5f, 0), facade.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            shelf.name = label;
            room.Own(shelf);
            return shelf;
        }

        private static void BuildIndex(DesignPackRuinsInterior room)
        {
            room.Inlay("Cut-stone compass in the index gallery", new Rect(11.66f, 15.22f, 6.68f, 4.87f), 2);

            room.Prop("Archive — historical index desk", Additions + "TravelerHutDeskV1",
                new Vector2(15f, 17.24f), 2.02f, new Vector2(1.97f, .69f));
            room.Record("M03_INDEX_RECORD", RecordPosition);

            room.Prop("Archive — central relay crystal", Crystal, new Vector2(15f, 19.27f), 3.38f, new Vector2(2.35f, .81f));
            room.Prop("Archive — small western relay", Crystal, new Vector2(12.76f, 18.39f), 1.37f, new Vector2(.92f, .52f));
            room.Prop("Archive — small eastern relay", Crystal, new Vector2(17.24f, 18.39f), 1.37f, new Vector2(.92f, .52f));
            room.Floor("Southeast specimen sorting bay", new Rect(22.68f, 15.45f, 3.35f, 2.48f), 3);
            room.Gather("M03_INDEX_CRYSTAL", GatherPosition, Crystal);

            room.Lamp("Index lectern light", new Vector2(14.6f, 18.5f), new Color(1f, .77f, .44f), 4.8f, .27f);
            room.Lamp("High crystal relay light", new Vector2(15f, 21.04f), new Color(.70f, .55f, 1f), 8.5f, .56f);
            room.Lamp("Specimen bay violet light", new Vector2(24.4f, 17.55f), new Color(.80f, .54f, 1f), 5.6f, .39f);
        }
    }
}
