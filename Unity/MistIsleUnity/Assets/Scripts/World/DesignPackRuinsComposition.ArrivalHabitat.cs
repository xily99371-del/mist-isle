using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private void BuildArrivalSnailHabitat()
        {
            if (!DesignPackCatalog.TryGetInteraction("M03_CRYSTAL_SNAIL_SIGHTING", out var sighting)) return;
            var foot = sighting.Position - (Vector2)transform.position;
            var gravel = new Material(surfaces[2]) { name = "Old flags scattered with small quartz chips" };
            gravel.SetFloat("_UseCrystalGravel", 1f);
            gravel.SetTexture("_CrystalGravel", Resources.Load<Texture2D>("Art/DesignPack/Tiles/TidalRuins/Tile_050"));
            owned.Add(gravel);

            var bed = new SurfaceMesh();
            bed.Disc(foot + new Vector2(-.45f, 1.00f), new Vector2(2.72f, 1.92f), new Color(.95f, .94f, 1f));
            Render(transform, "Weathered stone around the crystal snail shelter", bed, gravel, CourtOrder - 4);

            var shade = new SurfaceMesh();
            shade.Disc(foot + new Vector2(-.69f, 2.07f), new Vector2(2.51f, .64f), new Color(.22f, .21f, .34f, .53f));
            shade.Disc(foot + new Vector2(.45f, 1.76f), new Vector2(.83f, .33f), new Color(.21f, .20f, .33f, .46f));
            Render(transform, "Contact beneath the snail shelter rock", shade, contactShade, CourtOrder - 3);

            // Keep the raised scenery behind the common northbound walk. The wild sprite stays on the open slate.
            PlaceArrivalHabitatProp("Low bedrock backing the crystal snail shelter", "MapDesignAdditions/CoastalSlateFaceV1",
                foot + new Vector2(-.96f, 2.09f), new Vector2(4.78f, 1.44f), new Color(.86f, .89f, .99f), 0);
            PlaceArrivalHabitatProp("Weathered slate at the shell's sheltered approach", "MapDesignAdditions/TidewindHeadwaterLowerWestV1",
                foot + new Vector2(-1.92f, 1.41f), new Vector2(1.37f, 1.36f), new Color(.91f, .94f, 1f), 1);
            PlaceArrivalHabitatProp("Small lilac quartz beneath the slate lip", "MapDesignAdditions/CrystalClusterV1",
                foot + new Vector2(-1.06f, 1.86f), new Vector2(1.00f, .92f), new Color(.88f, .89f, 1f), 2);
            PlaceArrivalHabitatProp("Quartz at the east end of the snail shelter", "MapDesignAdditions/CrystalClusterV1",
                foot + new Vector2(.66f, 1.97f), new Vector2(1.28f, 1.24f), new Color(.92f, .87f, 1f), 2).flipX = true;
            PlaceArrivalHabitatProp("Pebble and moss at the slate edge", "Environment/RockSmall",
                foot + new Vector2(.88f, 1.48f), new Vector2(.69f, .39f), new Color(.77f, .81f, .96f), 3);
            PlaceArrivalHabitatProp("Pale cliff flowers beside the snail shelter", "Environment/FlowerWhite",
                foot + new Vector2(-2.07f, 1.27f), new Vector2(.64f, .53f), Color.white, 3);
            Light(transform, "Faint lilac reflection from the west quartz", foot + new Vector2(-.68f, 2.41f),
                new Color(.69f, .61f, 1f), 2.02f, .16f);
        }

        private SpriteRenderer PlaceArrivalHabitatProp(string name, string resource, Vector2 foot, Vector2 size, Color tint, int layer)
        {
            Rect area = new Rect(foot.x - size.x * .5f, foot.y, size.x, size.y);
            var prop = DesignPackWorldBuilder.PlaceArt(transform, name, resource, area, spriteLit, CourtOrder + 3 + layer);
            prop.color = tint;
            return prop;
        }
    }
}
