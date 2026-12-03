using UnityEngine;

namespace MistIsle.World
{
    internal sealed partial class DesignPackTidewindScene
    {
        private const int EastMasonryOrder = -29920;
        private const int EastWeatheredPaving = 14;
        private const string RuinArt = "MapDesignAdditions/";
        private static readonly Rect CacheTerrace = new Rect(65.275f, 16.63f, 5.45f, 5.209f);
        private static readonly Color WornAshlar = new Color(.93f, .89f, .85f);
        private static readonly Color SandWornStone = new Color(1f, .88f, .76f);
        private static readonly Color EastSlate = new Color(.72f, .80f, .86f);
        private static readonly Color EastShadow = new Color(.18f, .21f, .22f, .49f);

        private void BuildEastRuins()
        {
            // The existing masonry pass mixes real coastal stone texels into the soil at worn edges.
            var paving = new Material(surfaces[2]) { name = "Warm worn stones on the eastern ruin road" };
            paving.SetFloat("_UseCrystalGravel", 1f);
            paving.SetTexture("_CrystalGravel", Sprite("DesignPack/Tiles/Coastal/Tile_026").texture);
            owned.Add(paving);
            surfaces.Add(EastWeatheredPaving, paving);
            var contact = new DesignPackSurfaceMesh();
            BuildEastCauseway(contact);
            BuildShortcutSteps(contact);
            BuildEastStairRockFoot(contact);
            BuildCacheNiche(contact);
            Draw("Tidewind east ruin contact and course shadows", contact, 13, EastMasonryOrder + 2);
        }

        private void BuildEastCauseway(DesignPackSurfaceMesh contact)
        {
            // The masonry follows the existing west-to-east road, with the old southern bypass remaining open.
            var deck = new DesignPackSurfaceMesh();
            var eastSouth = new Vector2(79.88f, 26.21f);
            deck.Disc(new Vector2(68.95f, 28.18f), new Vector2(2.97f, 1.63f), SandWornStone);
            deck.Disc(new Vector2(75.30f, 28.76f), new Vector2(7.36f, 3.85f), WornAshlar);
            Draw("Worn flagstones in the soil of the eastern ruin approach", deck, EastWeatheredPaving, EastMasonryOrder);

            var toes = new DesignPackSurfaceMesh();
            AddRuinShelfFace(toes, new Vector2(70.92f, 26.48f), new Vector2(74.62f, 26.14f), .77f);
            AddRuinShelfFace(toes, new Vector2(77.40f, 26.18f), eastSouth, .96f);
            AddRuinShelfFace(toes, new Vector2(71.36f, 30.29f), new Vector2(74.03f, 30.66f), 1.38f);
            AddRuinShelfFace(toes, new Vector2(74.03f, 30.66f), new Vector2(78.59f, 31.24f), 1.38f);
            Draw("Load-bearing slate shoulders and interrupted southern wall", toes, 6, EastMasonryOrder - 1);
            var flank = DesignPackWorldBuilder.PlaceArt(transform, "Broken cliff toe joining the east ruin shoulder",
                RuinArt + "TidewindHeadwaterLowerEastV1", new Rect(77.60f, 31.38f, 2.40f, 2.74f),
                spriteLit, EastMasonryOrder - 1);
            flank.color = new Color(.86f, .91f, .96f);

            var gateway = new Vector2(75.48f, 29.18f);
            var arch = Place("Tidewind monumental eastern ruins gateway", RuinArt + "TidewindRuinGatewayV1", gateway, 5.04f);
            arch.color = new Color(.93f, .95f, 1f);
            float width = arch.bounds.size.x;
            var plinths = new[] {
                (Name: "West main pier", Center: -.353f, Width: .195f, Depth: .66f),
                (Name: "East main pier", Center: .136f, Width: .184f, Depth: .66f),
                (Name: "Outer aisle pier", Center: .410f, Width: .144f, Depth: .58f),
                (Name: "Sill below the small arch", Center: .282f, Width: .155f, Depth: .43f)
            };
            foreach (var plinth in plinths)
            {
                var foot = gateway + new Vector2(width * plinth.Center, .37f);
                float halfWidth = width * plinth.Width * .5f;
                Collider("Eastern ruins " + plinth.Name, foot, new Vector2(halfWidth * 2f, plinth.Depth));
                contact.Disc(foot, new Vector2(halfWidth + .16f, .46f), EastShadow);
            }
            // Its wide opening gives a through lane while the southbound path still skirts the lower plinth.
            Place("East trail stone at the first ashlar course", "Environment/RockSmall", new Vector2(69.09f, 26.26f), .70f);
            Place("Crumbling masonry at the foot of the east ramp", "Environment/RockLarge", new Vector2(72.52f, 25.60f), 1.10f);
            Place("Lichen shelter at the ruined west pier", RuinArt + "ForestShrub", new Vector2(71.88f, 29.60f), 1.14f);
            Place("Flowers rooted at the north ruin wall", RuinArt + "ForestMeadowFlowerBankV1", new Vector2(73.49f, 31.75f), .83f);
            Place("White coast bloom below the broken pier", "Environment/FlowerWhite", new Vector2(77.92f, 25.20f), .73f);
            Place("Old stone under the broken arch", "Environment/RockSmall", new Vector2(78.75f, 30.45f), .76f);
            DesignPackLighthouseScene.PointLight(transform, "Reflected sea light inside the eastern stone gateway",
                new Vector2(74.52f, 31.55f), new Color(.59f, .76f, 1f), 5.1f, .23f);
        }

        private void BuildShortcutSteps(DesignPackSurfaceMesh contact)
        {
            var terrace = new DesignPackSurfaceMesh();
            terrace.Disc(new Vector2(68.38f, 21.74f), new Vector2(2.28f, .47f), SandWornStone);
            terrace.Disc(new Vector2(68.65f, 25.71f), new Vector2(1.99f, .95f), SandWornStone);
            Draw("Sand-worn stone landings at both ends of the crystal shortcut", terrace, EastWeatheredPaving, EastMasonryOrder);
            var stair = DesignPackWorldBuilder.PlaceArt(transform, "Walkable stone steps beneath the collapsed shortcut",
                RuinArt + "TidewindRuinedStoneStairV1", new Rect(65.74f, 21.66f, 5.08f, 4.28f),
                spriteLit, EastMasonryOrder + 3);
            stair.color = new Color(.94f, .94f, .98f);
            contact.Disc(new Vector2(68.31f, 21.73f), new Vector2(2.17f, .22f), EastShadow);
            // Trace the inside faces of the stepped stone cheeks. The two landings stay open.
            DesignPackWorldBuilder.Edge(solids, "Foundation-West stone-stair retaining cheek",
                new Vector2(66.67f, 21.74f), new Vector2(66.95f, 22.38f), new Vector2(67.19f, 23.10f),
                new Vector2(67.47f, 23.84f), new Vector2(67.76f, 24.55f), new Vector2(67.96f, 25.13f),
                new Vector2(68.00f, 25.37f));
            DesignPackWorldBuilder.Edge(solids, "Foundation-East stone-stair retaining cheek",
                new Vector2(68.96f, 21.74f), new Vector2(69.04f, 22.31f), new Vector2(69.24f, 23.08f),
                new Vector2(69.49f, 23.80f), new Vector2(69.69f, 24.50f), new Vector2(69.90f, 25.14f),
                new Vector2(69.95f, 25.37f));
            Place("Fractured stone outside the east stair base", "Environment/RockSmall", new Vector2(70.63f, 21.57f), .68f);
            Place("White blooms rooted at the west stair cheek", "Environment/FlowerWhite", new Vector2(65.78f, 21.72f), .68f);
        }

        private void BuildEastStairRockFoot(DesignPackSurfaceMesh contact)
        {
            Rect shelf = DesignPackTidewindGeometry.EastStairShelf;
            var face = DesignPackWorldBuilder.PlaceArt(transform, "Rock toes at the foot of the east stair shelf",
                RuinArt + "CoastalSlateFaceV1", new Rect(shelf.xMin, shelf.yMin - .39f, shelf.width, 2.34f),
                spriteLit, EastMasonryOrder + 3);
            face.color = new Color(.92f, .94f, 1f);
            var cheek = DesignPackWorldBuilder.PlaceArt(transform, "Rock foot carrying the east stair cheek",
                RuinArt + "TidewindHeadwaterLowerEastV1", new Rect(70.52f, 22.16f, 1.90f, 2.07f),
                spriteLit, EastMasonryOrder + 2);
            cheek.color = new Color(.90f, .92f, .94f);
            cheek.flipX = true;
            contact.Disc(new Vector2(73.55f, 22.66f), new Vector2(2.31f, .31f), EastShadow);
            Place("Slate fragments sunk into the trail verge", "Environment/RockSmall", new Vector2(72.28f, 22.57f), .58f);
            Place("Rockrose at the foot of the east shelf", "Environment/FlowerWhite", new Vector2(74.62f, 22.61f), .55f);
        }

        private void BuildCacheNiche(DesignPackSurfaceMesh contact)
        {
            var foundation = DesignPackWorldBuilder.PlaceArt(transform, "Stone terrace from the cache to the crystal stair",
                RuinArt + "TidewindCacheNorthTerraceV1", CacheTerrace, spriteLit, EastMasonryOrder + 1);
            foundation.color = new Color(.94f, .95f, .94f);
            // Render the north lip beneath the lowest tread and leave the old chest interaction and foot area unchanged.
            contact.Disc(new Vector2(68, 16.79f), new Vector2(2.31f, .27f), EastShadow);
        }

        private static void AddRuinShelfFace(DesignPackSurfaceMesh wall, Vector2 left, Vector2 right, float depth)
            => wall.Quad(left - Vector2.up * depth, right - Vector2.up * (depth * .86f), right, left, EastSlate);

        private static bool EastRuinArchitectureAt(Vector2 point)
            => new Rect(70.06f, 25.30f, 9.94f, 7.40f).Contains(point)
                || new Rect(65.15f, 21.31f, 5.93f, 4.35f).Contains(point)
                || new Rect(64.95f, 15.95f, 6.25f, 2.95f).Contains(point);
    }
}
