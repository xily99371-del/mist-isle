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

        internal static Light2D Build(DesignPackLighthouseScene scene, CoastalWorldLayout layout, Material spriteLit)
        {
            var stage = scene.StageRoot;
            BuildCliffWalk(scene, spriteLit);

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

        private static void BuildCliffWalk(DesignPackLighthouseScene scene, Material spriteLit)
        {
            Transform stage = scene.StageRoot;
            var shade = new DesignPackSurfaceMesh();
            var shadow = new Color(.16f, .22f, .32f, .54f);
            shade.Disc(new Vector2(58.75f, 32.24f), new Vector2(4.05f, 2.6f), shadow);
            shade.Disc(new Vector2(64f, 37.06f), new Vector2(6.95f, 2.47f), shadow);
            shade.Disc(new Vector2(68.55f, 40.65f), new Vector2(4.60f, 2.13f), shadow);
            scene.Draw(stage, "Contact shade where eastern ashlar and slate meet the mountain", shade, 13, -31030);

            var lookoutButtress = DesignPackWorldBuilder.PlaceArt(stage, "Natural buttress joining the lookout to the sea cliff",
                "MapDesignAdditions/CoastalSlateFaceV1", new Rect(66.15f, 37.57f, 5.95f, 5.31f), spriteLit, -31028);
            lookoutButtress.color = new Color(.82f, .87f, .94f);
            DesignPackWorldBuilder.PlaceArt(stage, "Lower slate ridge tied into the foot of the return stairs",
                "MapDesignAdditions/CoastalSlateFaceV1", new Rect(54.39f, 27.48f, 14.05f, 5.05f), spriteLit, -31028)
                .color = new Color(.83f, .88f, .97f);
            var descentCliff = DesignPackWorldBuilder.PlaceArt(stage, "Coped rock flank of the eastern descent",
                "MapDesignAdditions/LighthouseEastDescentCliffV1", new Rect(52.85f, 29.57f, 10.22f, 12.11f), spriteLit, -31027);
            descentCliff.color = new Color(.91f, .93f, .99f);

            // Match the paved center to the old return trail all the way to the lower stair.
            // The lookout can also be approached from the resonance terrace before the upper flight opens.
            var flags = new DesignPackSurfaceMesh();
            var sections = new (Vector2 West, Vector2 East)[] {
                (new Vector2(50.52f, 30.95f), new Vector2(53.6f, 30.95f)),
                (new Vector2(50.55f, 34.54f), new Vector2(54.00f, 33.77f)),
                (new Vector2(52.58f, 37.34f), new Vector2(56.40f, 36.51f)),
                (new Vector2(55.58f, 39.85f), new Vector2(58.82f, 39.08f)),
                (new Vector2(56.82f, 43.75f), new Vector2(60.34f, 43.62f))
            };
            for (int i = 1; i < sections.Length; i++)
            {
                float length = sections.Length - 1f;
                flags.Quad(sections[i - 1].West, sections[i - 1].East, sections[i].East, sections[i].West, Stone,
                    startV: (i - 1) / length, endV: i / length);
            }
            flags.Quad(new Vector2(52.73f, 36.28f), new Vector2(55.76f, 36.59f),
                new Vector2(56.10f, 38.46f), new Vector2(52.59f, 37.86f), Stone);
            scene.Draw(stage, "Continuous limestone walk between the eastern tiers", flags, 18, -31026);

            var archBed = new DesignPackSurfaceMesh();
            archBed.Quad(new Vector2(60.65f, 42.75f), new Vector2(68.55f, 42.04f),
                new Vector2(68.3f, 44.66f), new Vector2(61.28f, 45.37f), Tread);
            scene.Draw(stage, "Rear stone apron beneath the lookout arch", archBed, 18, -31025);
            DesignPackWorldBuilder.PlaceArt(stage, "Ashlar terrace and buttresses under the lookout",
                "MapDesignAdditions/LighthouseEastLookoutFoundationV1", new Rect(54.80f, 35.68f, 14.22f, 9.70f), spriteLit, -31024)
                .color = new Color(.96f, .96f, 1f);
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
