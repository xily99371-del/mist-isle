using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal static class DesignPackLighthouseEastLookout
    {
        private static readonly Color Stone = new Color(.89f, .85f, .80f);
        private static readonly Color Tread = new Color(.97f, .93f, .88f);
        private static readonly Color DeepCourse = new Color(.64f, .65f, .76f);

        internal static Light2D Build(DesignPackLighthouseScene scene, CoastalWorldLayout layout)
        {
            var stage = scene.StageRoot;
            var approach = new DesignPackSurfaceMesh();
            var southWest = new Vector2(53.6f, 36.43f);
            var northWest = new Vector2(53.28f, 37.91f);
            var lowerJoint = new Vector2(56.45f, 37.41f);
            var upperJoint = new Vector2(56.02f, 39.24f);
            approach.Quad(southWest, lowerJoint, upperJoint, northWest, Stone);
            approach.Quad(lowerJoint, new Vector2(60.1f, 38.34f),
                new Vector2(60.16f, 40.02f), upperJoint, Tread);
            scene.Draw(stage, "Stone path rising from the resonance branch", approach, 2, -31031);

            var foot = new DesignPackSurfaceMesh();
            foot.Quad(new Vector2(58.15f, 39.34f), new Vector2(61.42f, 38.23f),
                new Vector2(61.52f, 39.41f), new Vector2(58.4f, 40.29f), DeepCourse);
            foot.Quad(new Vector2(61.42f, 38.23f), new Vector2(65.21f, 38.51f),
                new Vector2(65.25f, 39.72f), new Vector2(61.52f, 39.41f), DeepCourse);
            foot.Quad(new Vector2(65.21f, 38.51f), new Vector2(68.45f, 40.46f),
                new Vector2(68.1f, 41.73f), new Vector2(65.25f, 39.72f), DeepCourse);
            scene.Draw(stage, "Long masonry footing beneath the sea lookout", foot, 6, -31029);

            var platform = new DesignPackSurfaceMesh();
            platform.Quad(new Vector2(58.4f, 39.71f), new Vector2(61.52f, 39.14f),
                new Vector2(61.75f, 43.29f), new Vector2(58.75f, 42.83f), Stone);
            platform.Quad(new Vector2(61.52f, 39.14f), new Vector2(65.25f, 39.49f),
                new Vector2(65.93f, 43.88f), new Vector2(61.75f, 43.29f), Tread);
            platform.Quad(new Vector2(65.25f, 39.49f), new Vector2(68.1f, 41.25f),
                new Vector2(67.9f, 44.05f), new Vector2(65.93f, 43.88f), Stone);
            platform.Quad(new Vector2(61.75f, 43.29f), new Vector2(65.93f, 43.88f),
                new Vector2(66.97f, 45.7f), new Vector2(61.34f, 45.10f), Stone);
            scene.Draw(stage, "Capped limestone lookout platform", platform, 2, -31028);
            var entryStair = scene.SpriteProp("Weathered stone steps onto the east platform",
                "MapDesignAdditions/CampHutStoneStairV1", new Vector2(58.37f, 38.26f), 2.10f);
            entryStair.sortingOrder = -30998;
            entryStair.color = new Color(.95f, .95f, 1f);

            // The walkable apron stays between the lower stair, chest and survey instrument.
            var survey = layout.Interactions.Single(point => point.Id == DesignPackLighthouseGeometry.EastLookout);
            Vector2 recorder = stage.InverseTransformPoint(survey.transform.position);
            scene.SpriteProp("Old brass beacon survey instrument", "MapDesignAdditions/LighthouseEastScopeV1", recorder, 2.51f);
            survey.RegisterInteractionBody(scene.Foundation("East lookout instrument pedestal",
                recorder + Vector2.up * .12f, new Vector2(1.26f, .43f)));
            var railing = new Vector2(65.19f, 42.53f);
            var rail = scene.SpriteProp("Stone seaside balustrade", "MapDesignAdditions/LighthouseEastParapetV1", railing, 2.29f);
            scene.Foundation("Stone seaside balustrade wall", railing + Vector2.up * .27f,
                new Vector2(rail.bounds.size.x * .89f, .43f));

            var arch = scene.SpriteProp("East lookout high arches", "MapDesignAdditions/LighthouseCloisterArchV1",
                new Vector2(64.18f, 44.41f), 5.65f);
            arch.color = new Color(.94f, .91f, .97f);
            PlantFooting(scene, new Vector2(61.79f, 44.61f));
            PlantFooting(scene, new Vector2(66.63f, 44.47f));
            PlantFooting(scene, new Vector2(67.54f, 40.97f));
            PlantFooting(scene, new Vector2(61.1f, 38.87f));
            PlantFooting(scene, new Vector2(56.45f, 36.80f));

            DesignPackLighthouseScene.PointLight(stage, "Cool water bounced against the lookout stone",
                new Vector2(66.4f, 41.3f), new Color(.47f, .75f, .95f), 5.2f, .26f);
            return DesignPackLighthouseScene.PointLight(stage, "A warm return light in the lookout rail",
                railing + new Vector2(-1.5f, 1.75f), new Color(1f, .79f, .47f), 4.4f, .48f);
        }

        internal static void BuildReturnLandings(DesignPackLighthouseScene scene, Transform shortcut, Material spriteLit)
        {
            var westCut = DesignPackWorldBuilder.PlaceArt(shortcut, "West bedrock carrying the return stair",
                "MapDesignAdditions/TidewindHeadwaterUpperWestV1", new Rect(53.83f, 45.62f, 4.1f, 5.58f), spriteLit, -30980);
            westCut.color = DeepCourse;
            var eastCut = DesignPackWorldBuilder.PlaceArt(shortcut, "East bedrock carrying the return stair",
                "MapDesignAdditions/TidewindHeadwaterUpperEastV1", new Rect(59.24f, 45.45f, 4.08f, 5.69f), spriteLit, -30980);
            eastCut.color = DeepCourse;

            var landings = new DesignPackSurfaceMesh();
            landings.Quad(new Vector2(56.60f, 43.52f), new Vector2(60.24f, 43.38f),
                new Vector2(61.43f, 45.84f), new Vector2(55.65f, 45.84f), Tread);
            landings.Quad(new Vector2(56.60f, 51.49f), new Vector2(60.45f, 51.55f),
                new Vector2(60.0f, 53.86f), new Vector2(53.90f, 54.16f), Tread);
            scene.Draw(shortcut, "Weathered stone landings merging with the east cliff paths", landings, 18, -30981);

            var joints = new DesignPackSurfaceMesh();
            joints.Disc(new Vector2(58.49f, 45.08f), new Vector2(3.03f, .74f), new Color(.27f, .27f, .38f, .55f));
            joints.Disc(new Vector2(58.50f, 51.84f), new Vector2(1.95f, .47f), new Color(.31f, .28f, .35f, .36f));
            scene.Draw(shortcut, "Contact shade along the east stair's upper and lower stone joints", joints, 13, -30977);
        }

        private static void PlantFooting(DesignPackLighthouseScene scene, Vector2 point)
        {
            scene.SpriteProp("Rounded stone under cliff flowers", "Environment/RockSmall", point, .58f);
            scene.SpriteProp("Lavender rooted in the lookout masonry", "MapDesignAdditions/ForestGlowFlowers",
                point + new Vector2(.45f, -.02f), .94f);
            scene.SpriteProp("White cliff flowers in the joints", "Environment/FlowerWhite",
                point + new Vector2(-.62f, .10f), .67f);
        }
    }
}
