using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The inhabited western shelf and the columned route above it on M04.</summary>
    internal static class DesignPackLighthouseCloister
    {
        private const string Arch = "MapDesignAdditions/LighthouseCloisterArchV1";
        private const string StoneSteps = "MapDesignAdditions/CampHutStoneStairV1";
        private const string Parapet = "MapDesignAdditions/LighthouseEastParapetV1";
        private static readonly Color Limestone = new Color(.89f, .85f, .79f);
        private static readonly Color VeinedStone = new Color(.75f, .77f, .88f);
        private static readonly Color MossedSlate = new Color(.60f, .67f, .78f);
        private static readonly Color Lavender = new Color(.95f, .89f, 1f);

        internal static void Build(DesignPackLighthouseScene scene)
        {
            BuildRestShelf(scene);
            BuildWesternColonnade(scene);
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
            var edge = new DesignPackSurfaceMesh();
            edge.Quad(new Vector2(12.83f, 25.63f), new Vector2(16.39f, 25.47f), shelterRim, westRim, MossedSlate);
            edge.Quad(new Vector2(16.39f, 25.47f), new Vector2(17.52f, 26.17f), trailRim, shelterRim, VeinedStone);
            edge.Quad(new Vector2(21.89f, 26.50f), new Vector2(24.54f, 26.33f), eastRim, stairRim, MossedSlate);
            scene.Draw(stage, "Halfway camp cliff shelf and side retaining stone", edge, 6, -31033);

            var pavement = new DesignPackSurfaceMesh();
            var rearOfShelter = new Vector2(16.57f, 31.57f);
            pavement.Quad(westRim, shelterRim, rearOfShelter, new Vector2(14.31f, 31.25f), Limestone);
            pavement.Quad(shelterRim, trailRim, new Vector2(17.88f, 31.75f), rearOfShelter, Limestone);
            pavement.Quad(trailRim, stairRim, new Vector2(21.28f, 31.67f), new Vector2(17.88f, 31.75f), Limestone);
            pavement.Quad(stairRim, eastRim, new Vector2(24.03f, 31.67f), new Vector2(21.28f, 31.67f), Limestone);
            pavement.Quad(new Vector2(17.14f, 26.06f), new Vector2(22.19f, 26.13f), stairRim, trailRim, Limestone);
            pavement.Quad(new Vector2(19.55f, 31.71f), new Vector2(24.03f, 31.67f),
                new Vector2(24.67f, 34.08f), new Vector2(21.12f, 33.12f), Limestone);
            scene.Draw(stage, "Continuous ashlar from shelter to cloister stairs", pavement, 2, -31031);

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
            // Joined floor bays lead from the cliff cache through the big central span onto the old north-west route.
            var paving = new DesignPackSurfaceMesh();
            paving.Quad(new Vector2(10.86f, 36.77f), new Vector2(16.4f, 36.02f),
                new Vector2(16.7f, 42.35f), new Vector2(10.07f, 42.00f), VeinedStone);
            paving.Quad(new Vector2(16.4f, 36.02f), new Vector2(23.2f, 35.92f),
                new Vector2(23.78f, 43.23f), new Vector2(16.7f, 42.35f), Limestone);
            paving.Quad(new Vector2(23.2f, 35.92f), new Vector2(29.45f, 37.4f),
                new Vector2(29.95f, 42.75f), new Vector2(23.78f, 43.23f), VeinedStone);
            scene.Draw(scene.StageRoot, "Joined stone bays of the western forecourt", paving, 2, -31031);

            var stringcourse = new DesignPackSurfaceMesh();
            stringcourse.Quad(new Vector2(10.22f, 39.68f), new Vector2(16.56f, 39.73f),
                new Vector2(16.58f, 40.31f), new Vector2(10.12f, 40.25f), VeinedStone);
            stringcourse.Quad(new Vector2(23.86f, 40.35f), new Vector2(29.87f, 40.34f),
                new Vector2(29.89f, 41.04f), new Vector2(23.80f, 41.04f), VeinedStone);
            scene.Draw(scene.StageRoot, "Retaining stone beneath the outer arch bays", stringcourse, 6, -31030);

            PlaceArch(scene, "Western gallery seaward arch", new Vector2(12.92f, 40.98f), 4.65f, VeinedStone);
            PlaceArch(scene, "Western forecourt processional arch", new Vector2(20.23f, 40.76f), 6.17f, Lavender);
            PlaceArch(scene, "Western gallery landward arch", new Vector2(27.03f, 41.32f), 5.11f, Limestone);

            var portico = new DesignPackSurfaceMesh();
            portico.Quad(new Vector2(17.55f, 38.55f), new Vector2(22.96f, 38.55f),
                new Vector2(23.27f, 40.85f), new Vector2(17.23f, 40.85f), new Color(.94f, .90f, .86f));
            scene.Draw(scene.StageRoot, "Pale limestone through the central cloister", portico, 2, -31030);

            var recordLight = new Vector2(21.69f, 39.02f);
            scene.SpriteProp("Forecourt record lamp", "Environment/Lantern", recordLight, 1.46f);
            DesignPackLighthouseScene.PointLight(scene.StageRoot, "Lamplight across the record and arches",
                recordLight + Vector2.up * .77f, new Color(1f, .79f, .54f), 5.3f, .36f);
            DesignPackLighthouseScene.PointLight(scene.StageRoot, "Reflected sea light behind the cloister",
                new Vector2(13.82f, 41.88f), new Color(.45f, .78f, 1f), 6.4f, .26f);

            foreach (Vector2 point in new[] {
                new Vector2(10.45f, 38.26f), new Vector2(12.14f, 37.02f), new Vector2(16.58f, 36.74f),
                new Vector2(15.31f, 41.75f), new Vector2(25.34f, 37.18f), new Vector2(28.79f, 39.6f),
                new Vector2(24.38f, 42.3f), new Vector2(29.93f, 42.1f)
            })
                Plant(scene, point, .8f + .24f * Mathf.Abs(Mathf.Sin(point.x)));
        }

        private static void PlaceArch(DesignPackLighthouseScene scene, string name, Vector2 foot, float height, Color tint)
        {
            var arch = scene.SpriteProp(name, Arch, foot, height);
            arch.color = tint;
            float width = arch.bounds.size.x;
            scene.Foundation(name + " west plinth", foot + new Vector2(-width * .35f, .44f),
                new Vector2(width * .20f, .70f));
            scene.Foundation(name + " east plinth", foot + new Vector2(width * .35f, .44f),
                new Vector2(width * .20f, .70f));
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
