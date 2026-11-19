using UnityEngine;

namespace MistIsle.World
{
    public sealed partial class DesignPackForestComposition
    {
        private void BuildEastBank()
        {
            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            BuildEastSpringWater();

            PropOnForestFloor("The spring emerges from mossy rock and living roots",
                "MapDesignAdditions/ForestEastSpringHeadV1", new Vector2(86.17f, 26.42f), 3.08f, lit);
            DesignPackWorldBuilder.Box(collision.transform, "Foundation-West spring grotto",
                new Vector2(83.41f, 26.89f), new Vector2(2.58f, 1.15f));
            DesignPackWorldBuilder.Box(collision.transform, "Foundation-East spring grotto",
                new Vector2(88.88f, 26.94f), new Vector2(2.65f, 1.16f));

            foreach (var (foot, height, flowerOffset) in new[] {
                (new Vector2(77.45f, 26.91f), .45f, new Vector2(-.26f, .06f)),
                (new Vector2(80.21f, 25.84f), .72f, new Vector2(.32f, -.19f)),
                (new Vector2(82.47f, 25.00f), .54f, new Vector2(.46f, .09f)),
                (new Vector2(83.75f, 22.61f), 1.15f, new Vector2(-.38f, -.18f)),
                (new Vector2(88.61f, 22.30f), .59f, new Vector2(.38f, -.03f)),
                (new Vector2(90.55f, 24.62f), .86f, new Vector2(-.42f, -.20f))
            })
            {
                var rock = PropOnForestFloor("Rounded stone embedded along the spring bank",
                    height < .8f ? "Environment/RockSmall" : "Environment/RockLarge", foot, height, lit);
                rock.color = new Color(.83f, .90f, .97f);
                var flowers = PropOnForestFloor("Wildflowers rooted in the east reach", FlowerBank, foot + flowerOffset,
                    .45f + height * .27f, lit);
                flowers.flipX = flowerOffset.x < 0;
            }
            AddMeadowLight(transform, "Reflected spring light", DesignPackForestGeometry.EastSpringBasin + Vector2.up * .9f,
                new Color(.54f, .87f, 1f), 4.2f, .30f);
            BuildReturnTerrace();
        }

        private void BuildEastSpringWater()
        {
            Rect spill = DesignPackForestGeometry.EastSpringSpill;
            var curtain = new Batch();
            curtain.Quad(new Vector2(spill.xMin + .06f, spill.yMin), new Vector2(spill.xMax - .02f, spill.yMin),
                new Vector2(spill.xMax - .20f, spill.yMax), new Vector2(spill.xMin + .17f, spill.yMax));
            Render("Flowing narrow curtain through the stone riverhead", curtain, 2, -30987);

            var rings = new Batch();
            Vector2 pool = DesignPackForestGeometry.EastSpringBasin;
            rings.Rect(new Rect(pool.x - 1.36f, pool.y - .26f, 2.72f, 1.28f));
            Render("Springwater ripples at the base of the cascade", rings, 4, -30986);
        }

        private void BuildReturnTerrace()
        {
            Rect stair = DesignPackForestGeometry.SouthThreshold;
            var banks = new Batch();
            var caps = new Batch();
            Tier(banks, caps, new[] {
                new Vector2(77.68f, 43.42f), new Vector2(79.13f, 43.28f), new Vector2(stair.xMin, 43.47f)
            }, 1.27f);
            Tier(banks, caps, new[] {
                new Vector2(stair.xMax, 43.48f), new Vector2(86.74f, 43.26f), new Vector2(88.15f, 43.39f)
            }, 1.30f);
            Render("Connected stair cheek walls built into the south court scarp", banks, 9, -30990);
            Render("Mossy caps of the south steps", caps, 9, -30989);
        }

        internal static void AttachEastDewLight(GameObject visual, Vector2 foot)
        {
            var glow = AddMeadowLight(visual.transform, "Gatherable east spring dew light", Vector2.zero,
                new Color(.63f, .94f, 1f), 1.55f, .34f);
            glow.transform.position = foot + Vector2.up * .53f;
            glow.transform.localScale = Vector3.one / Mathf.Max(.0001f, visual.transform.lossyScale.x);
        }
    }
}
