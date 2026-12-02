using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseSummit
    {
        private const string Art = "MapDesignAdditions/";
        private const int CourtOrder = -30995;
        private static readonly Rect DaisArea = new Rect(29.40f, 56.86f, 21.20f, 8.03f);
        private static readonly Color SaltedStone = new Color(.95f, .92f, .99f);
        private static readonly Color Slate = new Color(.75f, .82f, .94f);

        internal static bool HasDressedCliffFace(int x, int y) => y == 57 && x >= 18 && x < 62;

        internal static void Build(DesignPackLighthouseScene scene, Material spriteLit)
        {
            BuildHighBedrock(scene.StageRoot, spriteLit);
            BuildForecourt(scene, spriteLit);
            BuildSummitDais(scene, spriteLit);
        }

        internal static void BuildReturnEntranceGuides(Transform restored, Material spriteLit)
        {
            Transform approach = new GameObject("Summit return approach").transform;
            approach.SetParent(restored, false);
            var lantern = Resources.Load<Sprite>("Art/" + Art + "ForestSouthLanternPierV1");
            var lampColor = new Color(1f, .83f, .60f);

            // The threshold lamps already light the upper landing after the fourth trial.
            AddLamp("Forecourt east-turn lamp below the stair", new Vector2(43.72f, 55.78f), 1.54f);
            AddLamp("Forecourt lamp leading to the eastern descent", new Vector2(49.95f, 54.83f), 1.54f);

            void AddLamp(string name, Vector2 foot, float height)
            {
                DesignPackWorldBuilder.Prop(approach, name, lantern, foot, height, spriteLit);
                DesignPackLighthouseScene.PointLight(approach, "Return lantern on weathered limestone",
                    foot + Vector2.up * (height * .73f), lampColor, 3.4f, .38f);
            }
        }

        private static void BuildHighBedrock(Transform stage, Material spriteLit)
        {
            Place(stage, spriteLit, "High northern outcrop behind the lighthouse", "CoastalSlateFaceV1",
                new Rect(21.57f, 60.86f, 36.86f, 7.36f), new Color(.69f, .77f, .92f), CourtOrder - 18);
            Place(stage, spriteLit, "Broken west end of the northern cliff crown", "TidewindHeadwaterLowerEastV1",
                new Rect(18.62f, 60.54f, 5.94f, 4.87f), Slate, CourtOrder - 18);
            Place(stage, spriteLit, "Broken east end of the northern cliff crown", "TidewindHeadwaterLowerWestV1",
                new Rect(55.59f, 60.60f, 5.72f, 5.09f), Slate, CourtOrder - 18);
            Place(stage, spriteLit, "Western buttress rising from the sea to the summit", "TidewindHeadwaterUpperWestV1",
                new Rect(24.30f, 58.82f, 9.18f, 8.25f), Slate, CourtOrder - 17);
            Place(stage, spriteLit, "Eastern buttress rising from the sea to the summit", "TidewindHeadwaterUpperEastV1",
                new Rect(47.55f, 58.54f, 8.56f, 8.34f), Slate, CourtOrder - 17);
            Place(stage, spriteLit, "West face of the final ascent cut in cliff rock", "CoastalSlateFaceV1",
                new Rect(17.64f, 55.30f, 19.24f, 4.71f), Slate, CourtOrder - 13);
            Place(stage, spriteLit, "East face of the final ascent cut in cliff rock", "CoastalSlateFaceV1",
                new Rect(43.10f, 55.54f, 18.92f, 4.57f), Slate, CourtOrder - 13).flipX = true;

            Plant(stage, spriteLit, "Windswept west oak rooted above the sea", "ForestOak", new Vector2(25.92f, 64.38f), 5.4f,
                new Color(.78f, .87f, .94f), CourtOrder - 16);
            Plant(stage, spriteLit, "West cliff fir on the back rise", "ForestFir", new Vector2(31.68f, 66.23f), 5.45f,
                new Color(.72f, .83f, .97f), CourtOrder - 16);
            Plant(stage, spriteLit, "Tall fir above the eastern summit shelf", "ForestFir", new Vector2(51.20f, 66.13f), 5.82f,
                new Color(.71f, .83f, .93f), CourtOrder - 16);
            Plant(stage, spriteLit, "Amber oak clinging to the east summit buttress", "ForestAmberOak", new Vector2(55.28f, 63.99f), 4.68f,
                new Color(.83f, .88f, .96f), CourtOrder - 16);
            Plant(stage, spriteLit, "Pale blossom on the western cliff crown", "ForestRoseOak", new Vector2(23.57f, 62.39f), 3.9f,
                new Color(.81f, .88f, .97f), CourtOrder - 15);
            Plant(stage, spriteLit, "Juniper low on the east cliff's ledge", "ForestShrub", new Vector2(50.70f, 62.62f), 1.34f,
                SaltedStone, CourtOrder - 14);
        }

        private static void BuildForecourt(DesignPackLighthouseScene scene, Material spriteLit)
        {
            var stage = scene.StageRoot;
            var shadow = new DesignPackSurfaceMesh();
            shadow.Disc(new Vector2(39.98f, 51.36f), new Vector2(9.22f, 1.28f), new Color(.22f, .26f, .36f, .42f));
            shadow.Disc(new Vector2(39.97f, 55.02f), new Vector2(3.82f, .83f), new Color(.22f, .25f, .34f, .48f));
            scene.Draw(stage, "Depth where the upper courts meet the stair flights", shadow, 13, CourtOrder - 12);

            Place(stage, spriteLit, "West forecourt dressed ledge over the gate", "TidewindCacheTerraceV1",
                new Rect(29.85f, 50.72f, 8.12f, 3.17f), SaltedStone, CourtOrder - 10);
            Place(stage, spriteLit, "East forecourt dressed ledge over the gate", "TidewindCacheTerraceV1",
                new Rect(42.01f, 50.72f, 8.17f, 3.22f), SaltedStone, CourtOrder - 10).flipX = true;

            var paving = new DesignPackSurfaceMesh();
            var frontWest = new Vector2(33.10f, 51.78f);
            var frontEast = new Vector2(46.90f, 51.81f);
            var midWest = new Vector2(30.17f, 53.12f);
            var midEast = new Vector2(50.05f, 53.07f);
            var rearWest = new Vector2(32.16f, 55.74f);
            var rearEast = new Vector2(48.04f, 55.80f);
            var flags = new Color(.93f, .92f, .96f);
            paving.Quad(frontWest, frontEast, midEast, midWest, flags, startV: 0f, endV: .34f);
            paving.Quad(midWest, midEast, rearEast, rearWest, flags, startV: .34f, endV: 1f);
            scene.Draw(stage, "Weathered forecourt flags meeting the two cliff shoulders", paving, 18, CourtOrder - 9);

            var engraving = new DesignPackSurfaceMesh();
            engraving.Disc(new Vector2(40f, 53.61f), new Vector2(4.25f, 1.82f), new Color(.88f, .87f, .92f));
            scene.Draw(stage, "Worn keeper's compass worked into the forecourt paving", engraving, 3, CourtOrder - 8);

            // The upper tread ends behind the ring's stone lip, between its existing stair cheeks.
            var stair = new Rect(36.12f, 54.34f, 7.76f, 3.08f);
            Place(stage, spriteLit, "Limestone stair bonded to the summit threshold", "LighthouseAshlarStairV1",
                stair, Color.white, CourtOrder - 5);
            BuildAshlarStairEdges(scene.SolidRoot, "summit stair", stair, lowerLandingIsOpen: true);
        }

        internal static void BuildAshlarStairEdges(Transform parent, string name, Rect stair,
            bool lowerLandingIsOpen = false, bool upperWestLandingIsOpen = false)
        {
            // The summit's lower treads meet the forecourt at the same level.
            // Start the cheek above the old turn from the forecourt toward the east path.
            Vector2[] profile = lowerLandingIsOpen
                ? new[] { new Vector2(.139f, .54f), new Vector2(.258f, .99f) }
                : new[] { new Vector2(.027f, .015f), new Vector2(.029f, .163f),
                    new Vector2(.058f, .235f), new Vector2(.258f, .99f) };
            var west = new Vector2[profile.Length];
            var east = new Vector2[profile.Length];
            for (int i = 0; i < profile.Length; i++)
            {
                float y = stair.yMin + stair.height * profile[i].y;
                west[i] = new Vector2(stair.xMin + stair.width * profile[i].x, y);
                east[i] = new Vector2(stair.xMax - stair.width * profile[i].x, y);
            }
            if (upperWestLandingIsOpen)
            {
                // The return flight meets its upper landing from the west.
                float y = stair.yMin + stair.height * .837f;
                west[^1] = Vector2.Lerp(west[^2], west[^1], Mathf.InverseLerp(west[^2].y, west[^1].y, y));
            }
            DesignPackWorldBuilder.Edge(parent, "West " + name + " cheek", west);
            DesignPackWorldBuilder.Edge(parent, "East " + name + " cheek", east);
        }

        private static void BuildSummitDais(DesignPackLighthouseScene scene, Material spriteLit)
        {
            var stage = scene.StageRoot;
            BuildSummitRetainingWings(scene);
            var shade = new DesignPackSurfaceMesh();
            shade.Disc(new Vector2(40f, 57.14f), new Vector2(9.77f, 1.22f), new Color(.18f, .22f, .34f, .48f));
            scene.Draw(stage, "Summit stone resting on the visible cliff shoulders", shade, 13, CourtOrder - 7);

            Place(stage, spriteLit, "Walkable summit ring and carved lighthouse compass", "LighthouseSummitDaisV1",
                DaisArea, Color.white, CourtOrder - 4);
            Place(stage, spriteLit, "Footing connecting the west cloister to exposed rock", "TidewindCacheTerraceV1",
                new Rect(27.90f, 59.68f, 7.61f, 2.63f), SaltedStone, CourtOrder - 6);
            Place(stage, spriteLit, "Footing connecting the east cloister to exposed rock", "TidewindCacheTerraceV1",
                new Rect(44.45f, 59.71f, 7.67f, 2.63f), SaltedStone, CourtOrder - 6).flipX = true;

            var towerContact = new DesignPackSurfaceMesh();
            towerContact.Disc(new Vector2(40.16f, 61.86f), new Vector2(4.26f, 1.32f), new Color(.21f, .23f, .35f, .56f));
            scene.Draw(stage, "Deep soft contact beneath the lighthouse's cut stone base", towerContact, 13, CourtOrder - 3);
            Place(stage, spriteLit, "Cut stone platform carrying the lighthouse", "WayfinderPlinthV1",
                new Rect(36.28f, 61.10f, 7.44f, 2.33f), new Color(.88f, .86f, .96f), CourtOrder - 2);
        }

        private static void BuildSummitRetainingWings(DesignPackLighthouseScene scene)
        {
            // The lower courses follow the underside of the existing ring. Both runs end outside the axial stair throat.
            var arc = new[]
            {
                new Vector2(29.58f, 59.54f), new Vector2(31.33f, 58.63f), new Vector2(33.36f, 57.91f),
                new Vector2(35.35f, 57.42f), new Vector2(37.15f, 57.07f)
            };
            float[] depth = { .47f, .84f, 1.06f, 1.18f, .99f };
            // Rows in the original 394 px painting delimit the visible lower edge of its masonry.
            float[] sampleX = { 29.58f, 30.2f, 31.33f, 32.1f, 33.36f, 34.4f, 35.35f, 36.1f, 37.15f };
            int[] westRows = { 273, 304, 341, 352, 370, 378, 385, 389, 392 };
            int[] eastRows = { 272, 306, 338, 354, 370, 378, 386, 389, 392 };
            var original = Resources.Load<Sprite>("Art/" + Art + "LighthouseSummitDaisV1");
            Rect pixels = original.rect;
            var stone = new DesignPackSurfaceMesh();
            var stoneUv = new List<Vector2>();
            var shadow = new DesignPackSurfaceMesh();
            foreach (int side in new[] { -1, 1 })
            {
                var toe = new Vector2[arc.Length];
                for (int i = 0; i < arc.Length; i++)
                {
                    var crown = side < 0 ? arc[i] : new Vector2(80f - arc[i].x, arc[i].y + .04f);
                    toe[i] = crown - Vector2.up * depth[i];
                }

                int[] sourceRows = side < 0 ? westRows : eastRows;
                var previous = FromPaintedEdge(0, 0);
                for (int i = 1; i < sampleX.Length; i++)
                {
                    var current = FromPaintedEdge(i, (i - 1) / 2);
                    stone.Quad(previous.Foot, current.Foot, current.Lip, previous.Lip, Color.white);
                    stoneUv.Add(previous.LowerUv);
                    stoneUv.Add(current.LowerUv);
                    stoneUv.Add(current.UpperUv);
                    stoneUv.Add(previous.UpperUv);
                    previous = current;
                }
                // Match the visible footing to the tested collider without filling the open center tread.
                DesignPackWorldBuilder.Edge(scene.SolidRoot, side < 0 ? "West summit retaining wing" : "East summit retaining wing", toe);
                shadow.Disc(new Vector2(40f + side * 6.05f, 56.67f), new Vector2(3.30f, .70f),
                    new Color(.19f, .21f, .32f, .51f));

                (Vector2 Foot, Vector2 Lip, Vector2 LowerUv, Vector2 UpperUv) FromPaintedEdge(int index, int interval)
                {
                    float interpolation = Mathf.InverseLerp(arc[interval].x, arc[interval + 1].x, sampleX[index]);
                    Vector2 foot = Vector2.Lerp(toe[interval], toe[interval + 1], interpolation);
                    float column = Mathf.InverseLerp(DaisArea.xMin, DaisArea.xMax, foot.x);
                    float bottom = (393.5f - sourceRows[index]) / 394f;
                    var lip = new Vector2(foot.x, DaisArea.yMin + DaisArea.height * bottom + .18f);
                    float sourceBand = Mathf.Clamp((lip.y - foot.y) / DaisArea.height, .045f, .15f);
                    return (foot, lip, AtlasUv(column, bottom), AtlasUv(column, bottom + sourceBand));
                }
            }

            const string footingName = "Original summit ashlar bonded to the two retaining feet";
            var mesh = stone.Create(footingName);
            mesh.SetUVs(0, stoneUv);
            scene.TrackAsset(mesh);
            var material = new Material(Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry")) { name = footingName };
            material.SetFloat("_Mode", 14);
            material.SetTexture("_Stone", original.texture);
            scene.TrackAsset(material);
            var foundation = new GameObject(footingName, typeof(MeshFilter), typeof(MeshRenderer));
            foundation.transform.SetParent(scene.StageRoot, false);
            foundation.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = foundation.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = CourtOrder - 8;
            scene.Draw(scene.StageRoot, "Contact shade at the foot of the summit retaining wings", shadow, 13, CourtOrder - 7);

            Vector2 AtlasUv(float x, float y) => new Vector2((pixels.x + x * pixels.width) / original.texture.width,
                (pixels.y + y * pixels.height) / original.texture.height);
        }

        private static SpriteRenderer Place(Transform parent, Material lit, string name, string asset, Rect area, Color tint, int order)
        {
            var sprite = DesignPackWorldBuilder.PlaceArt(parent, name, Art + asset, area, lit, order);
            sprite.color = tint;
            return sprite;
        }

        private static void Plant(Transform parent, Material lit, string name, string asset, Vector2 foot, float height, Color tint, int order)
        {
            var sprite = Resources.Load<Sprite>("Art/" + Art + asset);
            var plant = DesignPackWorldBuilder.Prop(parent, name, sprite, foot, height, lit).GetComponent<SpriteRenderer>();
            plant.color = tint;
            plant.sortingOrder = order;
        }
    }
}
