using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const string TideCourtArtRoot = "MapDesignAdditions/";
        private GameObject floodedBackwater, backwaterCoralArt;
        private SpriteRenderer reefLimestone;

        private void BuildTideCourt()
        {
            Transform court = Child(transform, "Tide arena, ferry apron and rock footings");
            BuildTideCourtFootings(court);
            BuildTideCourtApron(court);
            BuildTideCourtReturn(court);

            DesignPackWorldBuilder.PlaceArt(court, "Tidal crab seal in the raised limestone court", TideCourtArtRoot + "RuinsTideCourtV1",
                new Rect(59.72f, 40.39f, 15.12f, 10.56f), spriteLit, CourtOrder - 2);
        }

        private void BuildTideCourtFootings(Transform court)
        {
            // The ferry landing is lower than the main terrace. Only the outer south and east
            // abutments project far enough into the water to reveal the rock below the masonry.
            var wetSlate = new Color(.80f, .88f, .98f);
            var stone = new Color(.88f, .93f, .99f);
            TideCourtStone(court, "Dark bedrock beneath both raised arena levels", "CoastalSlateFaceV1",
                new Rect(61.06f, 36.38f, 14.15f, 5.73f), CourtOrder - 12, wetSlate);
            TideCourtStone(court, "West rock buttress below the backwater shelf", "TidewindHeadwaterLowerEastV1",
                new Rect(60.05f, 38.25f, 4.47f, 4.34f), CourtOrder - 10, wetSlate);
            TideCourtStone(court, "Wide layered rock supporting the western half of the court", "TidewindHeadwaterUpperWestV1",
                new Rect(62.62f, 35.77f, 6.54f, 6.36f), CourtOrder - 9, wetSlate);
            TideCourtStone(court, "Columnar rock supporting the eastern half of the court", "TidewindHeadwaterUpperEastV1",
                new Rect(68.06f, 36.45f, 5.24f, 6.48f), CourtOrder - 9, wetSlate);
            TideCourtStone(court, "Rock toe where the lower court returns into the canal", "TidewindHeadwaterLowerWestV1",
                new Rect(71.02f, 38.29f, 4.76f, 4.19f), CourtOrder - 10, wetSlate);
            TideCourtStone(court, "East arena retaining wall reaching its limestone rim", "RuinsCanalBankV1",
                new Rect(73.42f, 41.95f, 1.93f, 5.89f), CourtOrder - 7, stone);

            var halo = new SurfaceMesh();
            halo.Disc(new Vector2(62.13f, 38.13f), new Vector2(2.51f, 1.45f), new Color(.10f, .55f, .65f, .41f));
            halo.Disc(new Vector2(66.88f, 35.95f), new Vector2(3.30f, 1.59f), new Color(.10f, .57f, .67f, .50f));
            halo.Disc(new Vector2(72.03f, 37.07f), new Vector2(3.24f, 1.48f), new Color(.11f, .59f, .69f, .48f));
            Render(court, "Blue reflected light at the arena's rock toes", halo, contactShade, CourtOrder - 19);

            var foam = new SurfaceMesh();
            var brokenWater = new Color(.81f, .96f, 1f, .68f);
            foam.Quad(new Vector2(59.80f, 38.21f), new Vector2(63.59f, 36.82f),
                new Vector2(64.07f, 37.71f), new Vector2(60.25f, 39.11f), brokenWater, .21f, 1.09f);
            foam.Quad(new Vector2(63.65f, 35.15f), new Vector2(69.04f, 35.59f),
                new Vector2(69.04f, 36.52f), new Vector2(63.98f, 36.29f), brokenWater, .68f, 1.58f);
            foam.Quad(new Vector2(69.23f, 35.72f), new Vector2(73.42f, 37.02f),
                new Vector2(73.25f, 38.01f), new Vector2(68.91f, 36.69f), brokenWater, .33f, 1.27f);
            foam.Quad(new Vector2(73.51f, 37.88f), new Vector2(75.73f, 42.61f),
                new Vector2(75.11f, 43.11f), new Vector2(72.85f, 38.40f), brokenWater, .75f, 1.68f);
            Render(court, "Surf moving around the weathered arena footings", foam,
                CreateRuinsFoam("Breakers below the Tide Seal court"), CourtOrder - 13);
        }

        private void BuildTideCourtApron(Transform court)
        {
            var shade = new SurfaceMesh();
            shade.Disc(new Vector2(66.53f, 41.04f), new Vector2(5.54f, 1.66f), new Color(.12f, .23f, .32f, .54f));
            shade.Disc(new Vector2(61.24f, 42.81f), new Vector2(1.91f, 1.35f), new Color(.13f, .25f, .32f, .45f));
            Render(court, "Recess under the Tide Seal court and quay apron", shade, contactShade, CourtOrder - 8);

            var paving = new SurfaceMesh();
            var pale = new Color(.85f, .92f, .99f);
            paving.Quad(new Vector2(60.04f, 41.99f), new Vector2(62.22f, 41.42f),
                new Vector2(63.77f, 43.60f), new Vector2(60.91f, 44.12f), pale);
            paving.Quad(new Vector2(62.07f, 41.49f), new Vector2(65.77f, 40.52f),
                new Vector2(67.37f, 42.89f), new Vector2(63.62f, 43.63f), pale);
            paving.Quad(new Vector2(64.91f, 40.78f), new Vector2(68.97f, 39.79f),
                new Vector2(70.09f, 43.23f), new Vector2(66.46f, 43.72f), pale);
            var saltWorn = new Material(surfaces[2]) { name = "Salt-worn limestone below the Tide Seal court" };
            saltWorn.SetFloat("_Mode", 18f);
            owned.Add(saltWorn);
            Render(court, "Open backwater walk below the rising court stair", paving, saltWorn, CourtOrder - 5);

            TideCourtStone(court, "West rear stone terrace joined to the standing arch", "TidewindCacheTerraceV1",
                new Rect(61.37f, 47.75f, 4.61f, 2.62f), CourtOrder + 1, pale);
            TideCourtStone(court, "East rear stone terrace joined to the standing arch", "TidewindCacheTerraceV1",
                new Rect(69.04f, 47.92f, 4.62f, 2.50f), CourtOrder + 1, pale).flipX = true;
        }

        private SpriteRenderer TideCourtStone(Transform parent, string name, string art, Rect area, int order, Color tint)
        {
            var stone = DesignPackWorldBuilder.PlaceArt(parent, name, TideCourtArtRoot + art, area, spriteLit, order);
            stone.color = tint;
            return stone;
        }

        private void BuildBackwaterReef()
        {
            var reef = Child(transform, "Backwater reef below the Tide court stair");
            var limestone = new Rect(64.62f, 37.18f, 4.85f, 3.26f);
            reefLimestone = TideCourtStone(reef, "Tide-cut limestone shelf joined to the foot of the stair",
                "TidewindCacheTerraceV1", limestone, CourtOrder - 3, Color.white);
            TideCourtStone(reef, "Submerged coral in the western reef foot", "CanalSlateCoralV1",
                new Rect(64.26f, 37.18f, 1.79f, .69f), CourtOrder - 4, new Color(.67f, .78f, .87f));
            TideCourtStone(reef, "Slate toe below the eastern reef lip", "LighthouseSlateSkerryV1",
                new Rect(68.13f, 37.02f, 1.74f, 1.02f), CourtOrder - 4, new Color(.71f, .80f, .88f));
            AddBackwaterLandingSteps(reef);

            // These four canal cells retain their water underneath the exposed masonry.
            RectInt cells = DesignPackRuinsGeometry.BackwaterReefCells;
            floodedBackwater = Child(reef, "Flooded coral basin before the Tide Seal").gameObject;
            DesignPackWorldBuilder.Box(floodedBackwater.transform, "Deep water across the unrecovered reef",
                cells.center, cells.size);
            var wash = new SurfaceMesh();
            wash.Quad(new Vector2(65.06f, 38.15f), new Vector2(68.82f, 37.99f),
                new Vector2(69.07f, 39.35f), new Vector2(65.38f, 39.46f), new Color(.78f, .94f, 1f, .96f));
            Render(floodedBackwater.transform, "Sea wash across the flooded limestone",
                wash, CreateRuinsFoam("Breaking water over the unrecovered coral bed"), CourtOrder - 1);

            var rim = Child(solids, "Foundation-Backwater reef seaward rim").gameObject.AddComponent<EdgeCollider2D>();
            rim.points = new[] { new Vector2(65.03f, 39.05f), new Vector2(65.17f, 38.61f),
                new Vector2(65.52f, 38.20f), new Vector2(66.36f, 38.14f), new Vector2(67.56f, 38.12f),
                new Vector2(68.60f, 38.20f), new Vector2(68.86f, 38.54f), new Vector2(68.98f, 39.05f) };
            rim.edgeRadius = .035f;

            // The shelf meets solid bedrock on either side of the stair. Overlap the rim ends
            // so a sliding capsule cannot round the corners onto the vertical cliff artwork.
            var westShoulder = Child(solids, "Foundation-Backwater western cliff shoulder");
            westShoulder.gameObject.AddComponent<PolygonCollider2D>().points = new[] {
                new Vector2(63.99f, 38.66f), new Vector2(65.18f, 38.60f), new Vector2(65.09f, 39.05f),
                new Vector2(65.14f, 39.75f), new Vector2(64.28f, 39.68f) };
            var eastShoulder = Child(solids, "Foundation-Backwater eastern cliff shoulder");
            eastShoulder.gameObject.AddComponent<PolygonCollider2D>().points = new[] {
                new Vector2(68.85f, 38.53f), new Vector2(69.99f, 38.65f), new Vector2(69.89f, 39.69f),
                new Vector2(68.95f, 39.78f), new Vector2(68.92f, 39.06f) };
            backwaterCoralArt = transform.parent.Find("Objects/" + DesignPackRuinsGeometry.BackwaterCoral).gameObject;
        }

        private void AddBackwaterLandingSteps(Transform reef)
        {
            var source = Resources.Load<Sprite>("Art/MapDesignAdditions/LighthouseAshlarStairV1");
            Rect courses = source.rect;
            courses.height = Mathf.Round(courses.height * .29f);
            var wornSteps = Sprite.Create(source.texture, courses, new Vector2(.5f, 0f),
                source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            wornSteps.name = "Lower ashlar courses beneath the Tide court";
            owned.Add(wornSteps);

            var step = Child(reef, "Stair footing seated into the coral shelf");
            step.localPosition = new Vector3(67.20f, 39.46f);
            step.localScale = new Vector3(3.76f / wornSteps.bounds.size.x, 1.13f / wornSteps.bounds.size.y, 1f);
            var stone = step.gameObject.AddComponent<SpriteRenderer>();
            stone.sprite = wornSteps;
            stone.sharedMaterial = spriteLit;
            stone.color = new Color(.78f, .87f, .92f);
            stone.sortingOrder = CourtOrder - 2;
        }

        private void SetBackwaterReefExposed(bool exposed)
        {
            floodedBackwater.SetActive(!exposed);
            reefLimestone.color = exposed ? new Color(.84f, .90f, .87f) : new Color(.38f, .64f, .75f);
            // Harvest cooldown selects the individual sprite. Both stay below the water until the Tide Seal is earned.
            backwaterCoralArt.SetActive(exposed);
        }

        private void BuildTideCourtReturn(Transform court)
        {
            var shade = new SurfaceMesh();
            shade.Disc(new Vector2(67.15f, 51.5f), new Vector2(5.63f, .83f), new Color(.09f, .20f, .29f, .73f));
            var ferryMarker = new Vector2(62.99f, 44.03f);
            shade.Disc(ferryMarker + Vector2.up * .17f, new Vector2(.96f, .38f), new Color(.13f, .23f, .33f, .65f));
            Render(court, "Tide court waterworks and ferry marker contact shade", shade, contactShade, CourtOrder + 3);

            // The spillwall sits behind the surviving arch. Its trough ends at the existing
            // deep-water boundary, keeping the narrow rear service walk open at its old width.
            var spillwall = SpriteProp(court, "Closed spillwall behind the Tide court arch",
                TideCourtArtRoot + "RuinsTideCourtSpillwallV1", new Vector2(67.15f, 51.31f), 4.30f);
            spillwall.color = new Color(.81f, .89f, .97f);
            Light(court, "Light reflected from the spillwall basin", new Vector2(67.15f, 52.1f),
                new Color(.36f, .71f, .83f), 4.3f, .24f);

            var marker = SpriteProp(court, "Westbound ferry stone at the east quay",
                TideCourtArtRoot + "RuinsWestboundFerryMarkV1", ferryMarker, 1.29f);
            marker.color = new Color(.92f, .95f, 1f);
            Foundation("Westbound ferry stone", ferryMarker + Vector2.up * .15f, new Vector2(.63f, .34f));
        }
    }
}
