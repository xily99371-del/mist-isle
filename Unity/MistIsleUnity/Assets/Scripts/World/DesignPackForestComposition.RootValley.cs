using UnityEngine;

namespace MistIsle.World
{
    public sealed partial class DesignPackForestComposition
    {
        private const int ValleyFaceOrder = -31007;
        private const int ValleyCrestOrder = ValleyFaceOrder + 1;
        private const int RootValleyRockMode = 12;
        private const int RootValleyWaterMode = 13;
        private const int RootValleyMossMode = 14;
        private const float ValleyArtStart = 24.20f;
        private const float ValleyArtEnd = 47.80f;
        private const int ValleySections = 52;

        internal static GameObject BuildRootBridgeArt(Transform blockage, Transform parent, Vector2 center, Material lit)
        {
            // The two broken roots grow from the banks and leave the stream visible between them.
            var west = DesignPackWorldBuilder.PlaceArt(blockage, "Torn roots still anchored to the west rim", "Environment/Log",
                new Rect(-4.40f, -.65f, 2.56f, 1.26f), lit, -29912);
            var east = DesignPackWorldBuilder.PlaceArt(blockage, "Torn roots still anchored to the east rim", "Environment/Log",
                new Rect(2.33f, -.44f, 2.27f, 1.18f), lit, -29912);
            west.color = new Color(.81f, .85f, .74f);
            east.color = new Color(.89f, .90f, .77f);
            east.flipX = true;

            // The approved bridge deck sits at the original crossing height. The extra span buries both ends in the ledges.
            var span = DesignPackWorldBuilder.PlaceArt(parent, "OpenGate-" + DesignPackForestGeometry.RootBridge,
                "MapDesignAdditions/RootBridgeV1", new Rect(center.x - 4.72f, center.y - 2.67f, 9.44f, 4.78f),
                lit, -29900);
            span.color = new Color(.94f, .98f, .90f);
            span.gameObject.AddComponent<DesignPackRootBridgeReveal>();
            return span.gameObject;
        }

        private void BuildRootValley()
        {
            var faces = new Batch();
            var moss = new Batch();
            AddRootValleyBank(faces, moss, -1);
            AddRootValleyBank(faces, moss, 1);
            BuildRootValleyWater();
            Render("Root valley carved slate walls", faces, RootValleyRockMode, ValleyFaceOrder);
            Render("Root valley moss along the continuous rim", moss, RootValleyMossMode, ValleyCrestOrder);

            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            PlaceValleyRock(lit, "Western bridge abutment under the roots", "TidewindHeadwaterLowerEastV1",
                new Rect(53.38f, 33.57f, 3.89f, 3.99f));
            PlaceValleyRock(lit, "Eastern bridge abutment under the roots", "TidewindHeadwaterLowerWestV1",
                new Rect(62.67f, 33.54f, 4.18f, 4.00f));
            PlaceValleyRock(lit, "Slate buttress holding the northern west bank", "TidewindHeadwaterUpperWestV1",
                new Rect(54.51f, 39.22f, 3.91f, 3.82f));
            PlaceValleyRock(lit, "Slate buttress holding the northern east bank", "TidewindHeadwaterUpperEastV1",
                new Rect(63.83f, 38.93f, 3.68f, 3.95f));
            PlaceValleyRock(lit, "Rooted sill at the bend of the lower stream", "ForestEastSpringHeadV1",
                new Rect(55.12f, 29.49f, 5.16f, 3.08f));

            var footing = new Batch();
            var stone = new Color(.71f, .77f, .64f, .86f);
            var edge = new Color(stone.r, stone.g, stone.b, 0f);
            footing.Quad(new Vector2(52.70f, 36.19f), new Vector2(56.93f, 35.76f),
                new Vector2(56.90f, 38.16f), new Vector2(52.55f, 37.68f));
            footing.TintLast(edge, stone, stone, edge);
            footing.Quad(new Vector2(63.10f, 35.78f), new Vector2(66.95f, 36.01f),
                new Vector2(67.20f, 37.79f), new Vector2(63.11f, 38.17f));
            footing.TintLast(stone, edge, edge, stone);
            Render("Weathered bridge landings continuous with the bank paths", footing, 5, -30987);

            var fall = new Batch();
            AddCascade(fall, new Vector2(57.68f, 31.56f), new Vector2(57.49f, 29.07f), 2.16f, 2.46f);
            Render("Root valley stream dropping below its slate sill", fall, 10, ValleyCrestOrder + 2);
            var spray = new Batch();
            spray.Rect(new Rect(55.88f, 28.22f, 3.36f, 1.82f));
            spray.TintLast(new Color(.77f, .94f, 1f, .58f));
            Render("Root valley splash below the sill", spray, 4, ValleyCrestOrder + 3);
            AddMeadowLight(transform, "Bounce of the gorge water under the bridge", new Vector2(59.8f, 35.88f),
                new Color(.47f, .81f, .87f), 5.2f, .18f);

            // Put the cheek edges on the high parts of the shoulders outside the authored 7 by 3 gate footprint.
            DesignPackWorldBuilder.Edge(collision.transform, "West root valley lower cliff lip",
                new Vector2(54.84f, 33.05f), new Vector2(55.55f, 33.93f), new Vector2(56.04f, 35.18f));
            DesignPackWorldBuilder.Edge(collision.transform, "East root valley lower cliff lip",
                new Vector2(63.08f, 33.00f), new Vector2(63.56f, 34.03f), new Vector2(63.61f, 35.20f));
            DesignPackWorldBuilder.Edge(collision.transform, "West root valley upper cliff lip",
                new Vector2(56.25f, 38.90f), new Vector2(56.94f, 40.12f), new Vector2(57.31f, 41.42f));
            DesignPackWorldBuilder.Edge(collision.transform, "East root valley upper cliff lip",
                new Vector2(63.66f, 38.88f), new Vector2(64.12f, 40.21f), new Vector2(64.56f, 41.47f));
        }

        private static void AddRootValleyBank(Batch faces, Batch moss, int side)
        {
            var stone = side < 0 ? new Color(.89f, .99f, .97f) : new Color(.76f, .89f, .95f);
            float Taper(float y) => Mathf.SmoothStep(0f, 1f, Mathf.Min((y - ValleyArtStart) / 1.5f, (ValleyArtEnd - y) / 1.6f));

            (Vector2 Crest, Vector2 Toe, Vector2 Turf) Section(float y)
            {
                var (center, halfWidth) = DesignPackForestGeometry.RootValleySection(y);
                float shelf = Mathf.PerlinNoise(y * .48f, side + 2f);
                float x = center + side * (halfWidth + .07f + (shelf - .5f) * .33f);
                float reach = Mathf.Min(1.64f, halfWidth * .45f) * (.81f + shelf * .34f);
                var crest = new Vector2(x, y);
                return (crest, crest + new Vector2(-side * reach, -.55f - shelf * .57f) * Taper(y),
                    crest + new Vector2(side * (.38f + shelf * .41f), .08f) * Taper(y));
            }

            var previous = Section(ValleyArtStart);
            for (int i = 1; i <= ValleySections; i++)
            {
                float y = Mathf.Lerp(ValleyArtStart, ValleyArtEnd, (float)i / ValleySections);
                var next = Section(y);
                faces.Quad(previous.Toe, next.Toe, next.Crest, previous.Crest);
                faces.TintLast(new Color(stone.r, stone.g, stone.b, .83f * Taper(previous.Crest.y)),
                    new Color(stone.r, stone.g, stone.b, .83f * Taper(y)), stone, stone);
                moss.Quad(previous.Crest, next.Crest, next.Turf, previous.Turf);
                moss.TintLast(new Color(.93f, 1f, .88f, Taper(previous.Crest.y)),
                    new Color(.93f, 1f, .88f, Taper(y)), Color.white, Color.white);
                previous = next;
            }
        }

        private void BuildRootValleyWater()
        {
            var channel = new Batch();
            float bottom = ValleyArtStart;
            var previous = DesignPackForestGeometry.RootValleySection(bottom);
            for (int i = 1; i <= ValleySections; i++)
            {
                float top = Mathf.Lerp(ValleyArtStart, ValleyArtEnd, (float)i / ValleySections);
                var next = DesignPackForestGeometry.RootValleySection(top);
                channel.Quad(new Vector2(previous.Center - previous.HalfWidth, bottom),
                    new Vector2(previous.Center + previous.HalfWidth, bottom),
                    new Vector2(next.Center + next.HalfWidth, top), new Vector2(next.Center - next.HalfWidth, top));
                float EndOpacity(float y) => Mathf.SmoothStep(0f, 1f, Mathf.Min(y - ValleyArtStart, ValleyArtEnd - y));
                channel.TintLast(new Color(1f, 1f, 1f, EndOpacity(bottom)), new Color(1f, 1f, 1f, EndOpacity(top)));
                previous = next;
                bottom = top;
            }
            Render("Shallows and deep current below the root valley ledges", channel, RootValleyWaterMode, ValleyFaceOrder - 2);
        }

        private void PlaceValleyRock(Material lit, string name, string art, Rect rect)
        {
            var rock = DesignPackWorldBuilder.PlaceArt(transform, name, "MapDesignAdditions/" + art, rect, lit, ValleyCrestOrder + 1);
            rock.color = new Color(.86f, .95f, .91f);
        }
    }
}
