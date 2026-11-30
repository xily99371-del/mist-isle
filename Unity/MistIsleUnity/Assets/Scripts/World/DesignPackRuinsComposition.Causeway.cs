using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildSouthCauseway()
        {
            var approaches = new SurfaceMesh();
            var westStone = new Color(.90f, .91f, .96f);
            var eastStone = new Color(.91f, .88f, .95f);
            approaches.Quad(new Vector2(41.94f, 28.5f), new Vector2(47.38f, 25.34f),
                new Vector2(49.11f, 28.38f), new Vector2(42.36f, 31.35f), westStone);
            approaches.Quad(new Vector2(61.81f, 25.55f), new Vector2(68.93f, 27.28f),
                new Vector2(68.17f, 30.2f), new Vector2(62.65f, 28.89f), eastStone);
            approaches.Quad(new Vector2(42.28f, 22.06f), new Vector2(45.66f, 21.91f),
                new Vector2(46.52f, 27.48f), new Vector2(43.56f, 28.32f), westStone);
            var landing = new Material(surfaces[2]) { name = "Worn limestone on either bank of the southern bridge" };
            landing.SetFloat("_Mode", 18f);
            owned.Add(landing);
            Render(transform, "Southern bridge approaches and the path to the old cache", approaches, landing, CourtOrder - 9);

            BuildCausewayFootings();
            DesignPackWorldBuilder.PlaceArt(transform, "South causeway with three open masonry spans",
                "MapDesignAdditions/RuinsSouthCausewayV1", new Rect(46.72f, 21.55f, 16.56f, 7.17f), spriteLit, CourtOrder - 4);

            var terrace = DesignPackWorldBuilder.PlaceArt(transform, "Dressed retaining stones beneath the old supply cache",
                "MapDesignAdditions/TidewindCacheTerraceV1", new Rect(41.54f, 18.93f, 4.96f, 3.92f), spriteLit, CourtOrder - 8);
            terrace.color = new Color(.87f, .90f, .99f);
            ArrivalStair("Stone stair down to the old supply cache", new Rect(42.40f, 22.69f, 3.32f, 2.57f), CourtOrder + 1);

            BuildOpenRuinsArch("Broken causeway arch", new Vector2(68.5f, 29.1f), 4.7f);
            BuildArchiveLandingTurn(landing);
            Pillar(transform, "West bridge threshold pier", new Vector2(47.7f, 28.76f), .79f, 3.68f, Limestone, false);
            Pillar(transform, "East bridge threshold pier", new Vector2(62.19f, 28.68f), .83f, 3.88f, Limestone, false);
            SpriteProp(transform, "Old supplies lantern", "Environment/Lantern", new Vector2(45.36f, 21.38f), 1.59f);
            ForecourtBorder("Moss on the west supply bluff", "MapDesignAdditions/ForestShrub", new Vector2(42.08f, 22.82f), 1.15f);
            ForecourtBorder("Shells below the old stone steps", "MapDesignAdditions/ShellBankV1", new Vector2(45.17f, 20.17f), .72f);
        }

        private void BuildCausewayFootings()
        {
            var underwash = new SurfaceMesh();
            foreach (float pier in new[] { 47.71f, 52.57f, 57.45f, 62.29f })
                underwash.Disc(new Vector2(pier, 21.75f), new Vector2(1.30f, .51f), new Color(.02f, .10f, .18f, .57f));
            Render(transform, "Contact shadows where the dressed piers meet the channel", underwash, contactShade, CourtOrder - 12);

            var west = DesignPackWorldBuilder.PlaceArt(transform, "Western pier bonded into the natural bank",
                "MapDesignAdditions/TidewindHeadwaterLowerWestV1", new Rect(45.1f, 21.25f, 4.36f, 4.55f), spriteLit, CourtOrder - 10);
            var east = DesignPackWorldBuilder.PlaceArt(transform, "Eastern pier bonded into the natural bank",
                "MapDesignAdditions/TidewindHeadwaterLowerEastV1", new Rect(61.67f, 21.22f, 4.60f, 4.88f), spriteLit, CourtOrder - 10);
            west.color = east.color = new Color(.83f, .91f, 1f);
        }

        private void BuildArchiveLandingTurn(Material landing)
        {
            var flags = new SurfaceMesh();
            var weathered = new Color(.89f, .87f, 1f);
            flags.Quad(new Vector2(62.58f, 26.78f), new Vector2(68.68f, 27.24f),
                new Vector2(69.28f, 29.08f), new Vector2(62.76f, 28.74f), weathered);
            flags.Quad(new Vector2(67.13f, 27.97f), new Vector2(69.56f, 28.34f),
                new Vector2(69.72f, 31.56f), new Vector2(67.21f, 31.76f), weathered);
            flags.Quad(new Vector2(67.85f, 30.43f), new Vector2(70.89f, 30.12f),
                new Vector2(74.22f, 33.39f), new Vector2(72.72f, 34.16f), weathered);
            Render(transform, "Archive approach turns through the stone arch's real opening", flags, landing, CourtOrder - 3);
            ForecourtBorder("Lilac quartz on the way up from the southern bridge", "MapDesignAdditions/CrystalClusterV1",
                new Vector2(66.97f, 28.72f), .83f);
            ForecourtBorder("Pale blooms at the archive approach turn", "Environment/FlowerWhite", new Vector2(70.39f, 32.8f), .85f);
        }
    }
}
