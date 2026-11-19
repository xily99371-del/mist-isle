using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        internal static void AttachCrystalGlow(GameObject visual, Vector2 worldFoot, float intensity)
        {
            Vector2 lightCentre = visual.transform.InverseTransformPoint(worldFoot + Vector2.up * .43f);
            var glow = Light(visual.transform, "Violet light among the crystals", lightCentre,
                new Color(.68f, .48f, 1f), 1.45f, intensity);
            glow.transform.localScale = Vector3.one / Mathf.Max(.01f, visual.transform.lossyScale.x);
        }

        private void BuildCrystalHabitat()
        {
            if (!DesignPackCatalog.TryGetInteraction(DesignPackRuinsGeometry.CrystalHabitat, out var node)
                || !DesignPackEncounterZone.TryGetWorldBounds(node, out Rect bounds)) return;

            var centre = bounds.center - (Vector2)transform.position;
            var floor = new SurfaceMesh();
            floor.Disc(centre + new Vector2(.16f, -.24f), new Vector2(5.23f, 3.08f),
                new Color(.95f, .92f, 1f));
            floor.Disc(new Vector2(88.12f, 29.05f), new Vector2(4.15f, 1.9f),
                new Color(.90f, .92f, 1f));
            var gravel = new Material(surfaces[2]) { name = "Fragmented grey slate and old archive flags" };
            gravel.SetFloat("_UseCrystalGravel", 1f);
            gravel.SetTexture("_CrystalGravel", Resources.Load<Texture2D>("Art/DesignPack/Tiles/TidalRuins/Tile_050"));
            owned.Add(gravel);
            Render(transform, "Crystal habitat rock and old paving transition", floor, gravel, CourtOrder - 5);

            var face = new SurfaceMesh();
            var footShadow = new SurfaceMesh();
            // The rock face follows the existing south shelf. Its ends taper into the old bank.
            Vector2[] crest = { new Vector2(92.6f, 25.66f), new Vector2(94.53f, 24.81f),
                new Vector2(96.9f, 24.42f), new Vector2(99.07f, 24.88f), new Vector2(101.42f, 25.75f), new Vector2(103.08f, 27.07f) };
            for (int i = 1; i < crest.Length; i++)
            {
                float previousDepth = i == 1 ? .36f : 1.68f;
                float depth = i == crest.Length - 1 ? .40f : 1.72f;
                face.Quad(crest[i - 1] - Vector2.up * previousDepth, crest[i] - Vector2.up * depth,
                    crest[i], crest[i - 1], CrystalStone * .90f);
            }
            Render(transform, "Violet slate supporting the archive's south shore", face, 6, CourtOrder - 11);

            BedCrystal("Main crystal bed", new Vector2(100.84f, 31.18f), 3.47f, true, footShadow);
            BedCrystal("West spire tucked above the footpath", new Vector2(96.21f, 31.66f), 2.63f, true, footShadow);
            BedCrystal("Low purple shards at the south step", new Vector2(95.72f, 27.34f), 1.42f, false, footShadow);
            BedCrystal("Quartz facing the channel", new Vector2(98.79f, 26.31f), 2.17f, false, footShadow);
            BedCrystal("Fractured crystal beside the east opening", new Vector2(102.57f, 27.28f), 1.78f, true, footShadow);
            Render(transform, "Crystal and rocky contact shadows", footShadow, contactShade, CourtOrder - 4);

            ForecourtBorder("A broken stone at the mouth of the crystal route", "Environment/RockSmall", new Vector2(94.25f, 28.54f), .59f);
            ForecourtBorder("Low moss beside the crystal path", "MapDesignAdditions/ForestShrub", new Vector2(97.43f, 28.64f), .80f);
            ForecourtBorder("Flowers in a sheltered stone joint", "MapDesignAdditions/ForestGlowFlowers", new Vector2(99.16f, 31.34f), .72f);
            ForecourtBorder("Lichen on the east slope", "MapDesignAdditions/ForestShrub", new Vector2(103.29f, 28.17f), .92f);
            ForecourtBorder("Low growth beyond the eastern opening", "MapDesignAdditions/ForestShrub", new Vector2(104.26f, 30.95f), 1.03f);
            ForecourtBorder("Slate boulders below the bypass", "Environment/RockLarge", new Vector2(104.83f, 32.01f), 1.36f);
            ForecourtBorder("Fractured slate above the harvest", "Environment/RockLarge", new Vector2(85.8f, 29.69f), .93f);
            ForecourtBorder("Cool flowers by the harvest ledge", "Environment/FlowerBlue", new Vector2(84.0f, 28.72f), .73f);
            Light(transform, "Reflected light in the largest crystal bed", new Vector2(100.89f, 32.17f), new Color(.70f, .50f, 1f), 4.65f, .25f);
            Light(transform, "Soft violet light in the low quartz", new Vector2(98.8f, 26.88f), new Color(.64f, .50f, 1f), 2.55f, .14f);
        }

        private void BedCrystal(string name, Vector2 foot, float height, bool solid, SurfaceMesh shade)
        {
            if (Wet(Mathf.FloorToInt(foot.x), Mathf.FloorToInt(foot.y))) return;
            var baseRock = SpriteProp(transform, name + " slate bedding", "Environment/RockLarge",
                foot + new Vector2(-height * .20f, -.16f), height * .47f);
            baseRock.color = new Color(.68f, .70f, .83f);
            var crystals = SpriteProp(transform, name, "MapDesignAdditions/CrystalClusterV1", foot, height);
            crystals.flipX = foot.x < 100f;
            crystals.color = new Color(.94f, .91f, 1f);
            if (solid)
                Foundation(name + " real rock foot", foot + Vector2.up * .23f, new Vector2(height * .47f, .49f));
            shade.Disc(foot + new Vector2(.07f, .03f),
                new Vector2(height * .68f, height * .27f), new Color(.10f, .085f, .19f, .65f));
        }
    }
}
