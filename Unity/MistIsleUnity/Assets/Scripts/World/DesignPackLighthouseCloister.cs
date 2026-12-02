using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The inhabited western shelf and the columned route above it on M04.</summary>
    internal static class DesignPackLighthouseCloister
    {
        private const string Art = "MapDesignAdditions/";
        private const string StoneSteps = Art + "CampHutStoneStairV1";
        private const string Parapet = Art + "LighthouseEastParapetV1";
        private const string Arcade = Art + "LighthouseWestArcadeV1";
        private const string ProcessionStair = Art + "LighthouseWestProcessionStairV1";
        private const string KeeperLectern = Art + "LighthouseWestKeeperLecternV1";
        private const string RelayCrystal = Art + "CrystalClusterV1";
        private static readonly Color Limestone = new Color(.89f, .85f, .79f);
        private static readonly Color VeinedStone = new Color(.75f, .77f, .88f);
        private static readonly Color MossedSlate = new Color(.60f, .67f, .78f);
        private static readonly Color Lavender = new Color(.95f, .89f, 1f);
        internal static readonly Vector2[] CampToWestCloister = {
            DesignPackLighthouseGeometry.HalfwayCampTrail[6], new Vector2(22.55f, 33.08f),
            new Vector2(22.90f, 35.10f), new Vector2(23.61f, 36.47f), DesignPackLighthouseGeometry.WestCloisterTrail[3]
        };

        internal static GameObject Build(DesignPackLighthouseScene scene)
        {
            BuildRestShelf(scene);
            BuildWesternColonnade(scene);
            return BuildWesternRelay(scene);
        }

        private static void BuildRestShelf(DesignPackLighthouseScene scene)
        {
            // The camp terrace opens to the lower trail south of the hearth.
            // Its eastern stair climbs above the tier wall into the cloister.
            var stage = scene.StageRoot;
            var westRim = new Vector2(13.55f, 27.42f);
            var shelterRim = new Vector2(16.68f, 27.22f);
            var trailRim = new Vector2(17.81f, 27.50f);
            var stairRim = new Vector2(21.29f, 27.59f);
            var eastRim = new Vector2(24.62f, 27.85f);
            var material = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var cliffSill = DesignPackWorldBuilder.PlaceArt(stage, "Halfway camp retaining edge and open south approach",
                Art + "LighthouseCampCliffSillV1", new Rect(12.05f, 24.82f, 12.45f, 3.73f), material, -30985);
            cliffSill.color = new Color(.87f, .88f, .98f);
            scene.Foundation("Eastern lip of the halfway camp terrace", new Vector2(23.95f, 26.78f), new Vector2(1.13f, .48f));

            var pavement = new DesignPackSurfaceMesh();
            var rearOfShelter = new Vector2(16.57f, 31.57f);
            pavement.Quad(westRim, shelterRim, rearOfShelter, new Vector2(14.31f, 31.25f), Limestone);
            pavement.Quad(shelterRim, trailRim, new Vector2(17.88f, 31.75f), rearOfShelter, Limestone);
            pavement.Quad(trailRim, stairRim, new Vector2(21.28f, 31.67f), new Vector2(17.88f, 31.75f), Limestone);
            pavement.Quad(stairRim, eastRim, new Vector2(24.03f, 31.67f), new Vector2(21.28f, 31.67f), Limestone);
            pavement.Quad(new Vector2(17.14f, 26.06f), new Vector2(22.19f, 26.13f), stairRim, trailRim, Limestone);
            pavement.Quad(new Vector2(19.55f, 31.71f), new Vector2(24.03f, 31.67f),
                new Vector2(24.67f, 34.08f), new Vector2(21.12f, 33.12f), Limestone);
            var waypoint = DesignPackWaypoints.Find("midway").LocalPosition;
            pavement.Quad(new Vector2(14.00f, 30.96f), rearOfShelter,
                waypoint + new Vector2(2.18f, .52f), waypoint + new Vector2(-2.18f, .52f), Limestone);
            scene.Draw(stage, "Continuous ashlar from shelter to cloister stairs", pavement, 2, -30984);

            var steps = scene.SpriteProp("Stone stair through the halfway camp cliff", StoneSteps, new Vector2(22.85f, 27.53f), 2.58f);
            steps.sortingOrder = -30975;
            steps.color = new Color(.94f, .95f, 1f);
            scene.Foundation("Halfway stair west cheek", new Vector2(20.87f, 27.70f), new Vector2(.52f, .40f));
            scene.Foundation("Halfway stair east cheek", new Vector2(24.65f, 28.17f), new Vector2(.58f, .58f));

            var parapetFoot = new Vector2(15.11f, 25.92f);
            var rockRail = scene.SpriteProp("Shelter's seaward stone windbreak", Parapet, parapetFoot, 2.12f);
            rockRail.color = new Color(.95f, .94f, .99f);
            scene.Foundation("Shelter's seaward stone windbreak", new Vector2(15.0f, 26.69f), new Vector2(3.46f, .43f));

            var shelter = new Vector2(16.38f, 29.24f);
            var tent = scene.SpriteProp("Halfway camp shelter", "Environment/Tent", shelter, 3.48f);
            scene.Foundation("Stone-set halfway shelter", shelter + new Vector2(0, .48f),
                new Vector2(tent.bounds.size.x * .59f, .81f));
            var supplies = new Vector2(15.13f, 29.63f);
            scene.SpriteProp("Shelter water barrel", "Environment/Barrel", supplies, 1.08f);
            scene.Foundation("Shelter water barrel", supplies + Vector2.up * .13f, new Vector2(.52f, .33f));
            var seat = new Vector2(19.88f, 30.62f);
            scene.SpriteProp("Rest seat above the campfire", "Environment/FireSeat", seat, .83f);
            scene.Foundation("Rest seat above the campfire", seat + Vector2.up * .13f, new Vector2(.72f, .32f));
            var lantern = new Vector2(17.74f, 31.55f);
            scene.SpriteProp("Lamplight beside the halfway rest path", "Environment/Lantern", lantern, 1.65f);
            DesignPackLighthouseScene.PointLight(stage, "Shelter lamp on weathered paving",
                lantern + Vector2.up * .89f, new Color(1f, .75f, .46f), 4.0f, .35f);

            Plant(scene, new Vector2(14.29f, 30.9f), .96f);
            Plant(scene, new Vector2(13.42f, 27.26f), .86f);
            Plant(scene, new Vector2(17.37f, 32.21f), .92f);
            Plant(scene, new Vector2(24.90f, 27.17f), .81f);
        }

        private static void BuildWesternColonnade(DesignPackLighthouseScene scene)
        {
            var material = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            BuildProcessionPaving(scene);
            BuildCampStair(scene, material);
            BuildUpperArcade(scene, material);

            var lectern = new Vector2(20.40f, 38.98f);
            scene.SpriteProp("Keeper's carved forecourt lectern", KeeperLectern, lectern, 2.18f);
            scene.Foundation("Keeper's lecture stand foot", lectern + Vector2.up * .37f, new Vector2(1.00f, .55f));
            var previousRecord = scene.StageRoot.parent.Find("Triggers/story-M04_FORECOURT/Readable world record");
            if (previousRecord != null) previousRecord.gameObject.SetActive(false);

            var cacheBase = DesignPackWorldBuilder.PlaceArt(scene.StageRoot, "Dressed stone shelf beneath the west cache",
                Art + "CoastalSlateFaceV1", new Rect(13.22f, 37.65f, 2.36f, .66f), material, -30975);
            cacheBase.color = new Color(.79f, .83f, .92f);
            scene.SpriteProp("West cache's lamplit alcove", "Environment/Lantern", new Vector2(12.96f, 38.20f), 1.45f);
            DesignPackLighthouseScene.PointLight(scene.StageRoot, "Lamplight across the carved forecourt record",
                lectern + new Vector2(-.22f, 1.02f), new Color(1f, .80f, .54f), 5.15f, .31f);
            DesignPackLighthouseScene.PointLight(scene.StageRoot, "Reflected sea light inside the western arcade",
                new Vector2(13.70f, 43.58f), new Color(.48f, .79f, 1f), 5.90f, .28f);

            foreach (Vector2 point in new[] {
                new Vector2(10.85f, 38.30f), new Vector2(11.69f, 36.89f), new Vector2(13.11f, 36.65f),
                new Vector2(16.72f, 39.23f), new Vector2(11.25f, 42.17f), new Vector2(21.64f, 42.28f),
                new Vector2(22.14f, 39.52f), new Vector2(25.60f, 38.83f), new Vector2(29.32f, 36.84f),
                new Vector2(31.92f, 33.19f)
            })
                Plant(scene, point, .78f + .23f * Mathf.Abs(Mathf.Sin(point.x)));
        }

        private static void BuildProcessionPaving(DesignPackLighthouseScene scene)
        {
            // Both terraces have a dressed cap over a textured load-bearing face and meet the old plaza ramp.
            var stage = scene.StageRoot;
            var fromPlaza = new Vector2(37.82f, 32.12f);
            var plazaCrest = new Vector2(38.59f, 34.84f);
            var eastBend = new Vector2(32.61f, 33.03f);
            var eastCrest = new Vector2(33.74f, 36.13f);
            var lane = new Vector2(27.40f, 34.25f);
            var laneCrest = new Vector2(28.52f, 37.75f);
            var frontTurn = new Vector2(23.02f, 35.30f);
            var turnCrest = new Vector2(24.96f, 39.25f);
            var frontCache = new Vector2(13.43f, 36.37f);
            var westCrest = new Vector2(13.08f, 39.37f);

            var paving = new DesignPackSurfaceMesh();
            paving.Quad(eastBend, fromPlaza, plazaCrest, eastCrest, Limestone);
            paving.Quad(lane, eastBend, eastCrest, laneCrest, Limestone);
            paving.Quad(frontTurn, lane, laneCrest, turnCrest, Limestone);
            paving.Quad(frontCache, frontTurn, turnCrest, westCrest, Limestone);
            paving.Quad(new Vector2(11.38f, 36.92f), frontCache, westCrest, new Vector2(10.98f, 38.64f), Limestone);
            paving.Quad(westCrest, turnCrest, new Vector2(21.37f, 41.27f), new Vector2(13.59f, 41.15f), Limestone);
            scene.Draw(stage, "Connected ashlar of the western processional walk", paving, 2, -31015);

            Retain(scene, "West promenade retaining courses beyond the camp stair", .87f,
                new Vector2(11.38f, 36.92f), frontCache, new Vector2(18.06f, 35.83f), new Vector2(22.03f, 35.40f));
            Retain(scene, "West promenade retaining courses toward the plaza", .87f,
                new Vector2(25.16f, 34.78f), lane, eastBend, fromPlaza);
            Retain(scene, "Outcrop carrying the raised western arcade", 1.42f,
                new Vector2(10.58f, 42.28f), new Vector2(13.09f, 42.11f), new Vector2(16.81f, 42.22f));
            Retain(scene, "The arcade's inner buttress retaining course", 1.17f,
                new Vector2(19.10f, 42.24f), new Vector2(21.04f, 42.34f), new Vector2(22.04f, 42.69f));
        }

        private static void BuildCampStair(DesignPackLighthouseScene scene, Material material)
        {
            var stage = scene.StageRoot;
            var landings = new DesignPackSurfaceMesh();
            landings.Quad(new Vector2(20.82f, 32.11f), new Vector2(24.02f, 32.16f),
                new Vector2(24.42f, 33.58f), new Vector2(21.16f, 33.57f), Limestone);
            landings.Quad(new Vector2(22.48f, 36.03f), new Vector2(24.77f, 36.03f),
                new Vector2(25.15f, 37.16f), new Vector2(22.32f, 37.09f), Limestone);
            scene.Draw(stage, "Weathered landings at the camp-to-cloister stair", landings, 18, -31007);

            var shadows = new DesignPackSurfaceMesh();
            shadows.Disc(new Vector2(22.51f, 33.15f), new Vector2(2.18f, .59f), new Color(.22f, .23f, .31f, .45f));
            scene.Draw(stage, "Contact shade below the camp-to-cloister stair", shadows, 13, -31006);
            var stair = DesignPackWorldBuilder.PlaceArt(stage, "Camp-to-cloister limestone stair", ProcessionStair,
                new Rect(20.69f, 32.89f, 4.67f, 3.60f), material, -30966);
            stair.color = new Color(.91f, .91f, .97f);

            StairCheek(scene, "Camp-to-cloister stair west cheek",
                new Vector2(20.87f, 33.05f), new Vector2(21.46f, 33.05f),
                new Vector2(22.76f, 36.30f), new Vector2(22.34f, 36.25f));
            StairCheek(scene, "Camp-to-cloister stair east cheek",
                new Vector2(23.61f, 33.05f), new Vector2(24.08f, 33.09f),
                new Vector2(25.17f, 36.26f), new Vector2(24.61f, 36.30f));
            var collision = stage.parent.Find("Collision");
            DesignPackWorldBuilder.Edge(collision, "Foundation-Camp stair joined west retaining foot",
                new Vector2(20.28f, 34.81f), new Vector2(21.35f, 34.69f), new Vector2(22.02f, 34.56f));
            DesignPackWorldBuilder.Edge(collision, "Foundation-Camp stair joined east retaining foot",
                new Vector2(24.17f, 34.20f), new Vector2(25.16f, 33.94f), new Vector2(26.27f, 33.68f));
        }

        private static void Retain(DesignPackLighthouseScene scene, string name, float depth, params Vector2[] crest)
        {
            var foundation = new DesignPackSurfaceMesh();
            var cap = new DesignPackSurfaceMesh();
            for (int i = 1; i < crest.Length; i++)
            {
                Vector2 left = crest[i - 1];
                Vector2 right = crest[i];
                foundation.Quad(left - Vector2.up * (depth * .96f), right - Vector2.up * depth,
                    right, left, i % 2 == 0 ? MossedSlate : VeinedStone);
                cap.Quad(left - Vector2.up * .13f, right - Vector2.up * .13f, right + Vector2.up * .13f,
                    left + Vector2.up * .13f, Limestone);
            }
            scene.Draw(scene.StageRoot, name, foundation, 6, -31016);
            scene.Draw(scene.StageRoot, name + " weathered coping", cap, 2, -31014);
        }

        private static void BuildUpperArcade(DesignPackLighthouseScene scene, Material material)
        {
            var stage = scene.StageRoot;
            var landing = new DesignPackSurfaceMesh();
            landing.Quad(new Vector2(10.60f, 42.28f), new Vector2(16.40f, 42.12f),
                new Vector2(16.61f, 44.81f), new Vector2(12.37f, 44.49f), Limestone);
            landing.Quad(new Vector2(16.40f, 42.12f), new Vector2(21.98f, 42.36f),
                new Vector2(21.09f, 44.74f), new Vector2(16.61f, 44.81f), Limestone);
            scene.Draw(stage, "Raised stone landing through both western bays", landing, 2, -31011);

            var contact = new DesignPackSurfaceMesh();
            var slateShadow = new Color(.24f, .22f, .34f, .47f);
            contact.Disc(new Vector2(16.07f, 42.57f), new Vector2(6.0f, .73f), slateShadow);
            contact.Disc(new Vector2(18.36f, 39.43f), new Vector2(2.2f, .86f), slateShadow);
            scene.Draw(stage, "Soft contact shadows of the western arcade and stair", contact, 13, -30993);

            var stair = DesignPackWorldBuilder.PlaceArt(stage, "Walkable western processional stair", ProcessionStair,
                new Rect(16.42f, 39.22f, 4.10f, 3.62f), material, -30962);
            stair.flipX = true;
            stair.color = new Color(.97f, .95f, .99f);
            StairCheek(scene, "Seaward stair buttress", new Vector2(17.56f, 39.24f), new Vector2(17.96f, 39.29f),
                new Vector2(17.15f, 42.77f), new Vector2(16.72f, 42.63f));
            StairCheek(scene, "Landward stair buttress", new Vector2(19.95f, 39.26f), new Vector2(20.37f, 39.30f),
                new Vector2(19.14f, 42.65f), new Vector2(18.72f, 42.74f));

            var arcadeFoot = new Vector2(16.05f, 42.57f);
            var arcade = scene.SpriteProp("Two-bay western lighthouse arcade", Arcade, arcadeFoot, 5.92f);
            arcade.color = new Color(.97f, .96f, 1f);
            float width = arcade.bounds.size.x;
            foreach (float pier in new[] { -.288f, .018f, .326f })
                scene.Foundation("Western arcade solid pier", arcadeFoot + new Vector2(width * pier, .29f),
                    new Vector2(width * .111f, .59f));
            scene.Foundation("Arcade low seaward return", new Vector2(10.92f, 42.86f), new Vector2(1.17f, .48f));
            scene.Foundation("Arcade low inner return", new Vector2(21.20f, 42.86f), new Vector2(.91f, .48f));

            var guard = new Vector2(14.66f, 44.50f);
            scene.SpriteProp("Seaward railing on the upper lookout shelf", Parapet, guard, 2.05f).color = new Color(.94f, .93f, .99f);
            scene.Foundation("Upper lookout's low seaward parapet", guard + new Vector2(0f, .30f), new Vector2(3.62f, .49f));
            Plant(scene, new Vector2(12.38f, 44.11f), .75f);
            Plant(scene, new Vector2(20.95f, 44.31f), .85f);
        }

        private static void StairCheek(DesignPackLighthouseScene scene, string name, params Vector2[] outline)
        {
            var host = new GameObject("Foundation-" + name, typeof(PolygonCollider2D));
            host.transform.SetParent(scene.StageRoot.parent.Find("Collision"), false);
            host.GetComponent<PolygonCollider2D>().SetPath(0, outline);
        }

        private static GameObject BuildWesternRelay(DesignPackLighthouseScene scene)
        {
            Vector2 marker = DesignPackLighthouseGeometry.WestRelayMarker;
            var towerFoot = marker + Vector2.up * .15f;
            var relay = scene.SpriteProp("Keeper's fixed west relay stone", Art + "IslandStoneColumnV1", towerFoot, 2.24f);
            relay.color = new Color(.87f, .84f, .94f);
            scene.Foundation("West relay tower foot", marker + Vector2.up * .42f, new Vector2(.88f, .45f));
            var crystalFoot = towerFoot + Vector2.up * 2.11f;
            var sleeping = scene.SpriteProp("West relay dormant crystal", RelayCrystal, crystalFoot, .78f);
            sleeping.color = new Color(.49f, .47f, .58f);

            var active = new GameObject("Restored west cloister relay");
            active.transform.SetParent(scene.StageRoot, false);
            var charged = DesignPackWorldBuilder.Prop(active.transform, "West relay restored bright crystal", sleeping.sprite, crystalFoot,
                .78f, sleeping.sharedMaterial).GetComponent<SpriteRenderer>();
            charged.sortingOrder = sleeping.sortingOrder + 1;
            charged.color = new Color(.91f, .78f, 1f);
            DesignPackLighthouseScene.PointLight(active.transform, "Light from the restored west relay",
                crystalFoot + Vector2.up * .37f, new Color(.76f, .60f, 1f), 5.1f, .52f);
            active.SetActive(false);
            return active;
        }

        private static void Plant(DesignPackLighthouseScene scene, Vector2 foot, float height)
        {
            if (scene.Wet(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y))) return;
            scene.SpriteProp("Violet flowers rooted in cliff masonry", "Environment/BushPink", foot, height);
            scene.SpriteProp("Pale flowers at the edge of the cloister", "Environment/FlowerWhite",
                foot + new Vector2(.60f, -.15f), height * .65f);
            scene.SpriteProp("Slate underlying the flower bank", "Environment/RockSmall",
                foot + new Vector2(-.38f, -.09f), height * .46f).color = Lavender;
        }
    }
}
