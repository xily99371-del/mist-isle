using UnityEngine;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private const int TempleBankOrder = -31886;
        private static readonly Color TempleSlate = new Color(.85f, .91f, .97f);

        private void BuildTideTempleWestBank()
        {
            RectInt extent = DesignPackRuinsGeometry.DressedTempleWestWater;
            var cliff = new SurfaceMesh();
            var shoulder = new SurfaceMesh();
            var wash = new SurfaceMesh();

            Vector2? previous = null;
            for (int row = extent.yMin; row < extent.yMax; row++)
            {
                int edge = TempleWestWaterEdge(row);
                if (edge < 0)
                {
                    previous = null;
                    continue;
                }

                // Carry the stone across each tile boundary, with shorter bevels where the shoreline turns.
                var south = new Vector2(edge - .06f, row + .20f);
                var north = new Vector2(edge - .06f, row + .80f);
                if (previous is Vector2 end)
                {
                    var bend = Vector2.Lerp(end, south, .5f);
                    float footWidth = Mathf.Min(.52f, Mathf.Abs(south.x - end.x) * .26f);
                    bend.x -= footWidth;
                    AddCourse(end, bend);
                    AddCourse(bend, south);
                }
                AddCourse(south, north);
                previous = north;
            }

            Render(transform, "Tidal wash beneath the west temple bank", wash,
                TempleBankMaterial(5, 21, "Temple shaded surf under the slate"), TempleBankOrder - 1);
            Render(transform, "Continuous sea cliff under the temple's west bank", cliff,
                TempleBankMaterial(6, 19, "Temple weathered grey-blue cliff stone"), TempleBankOrder);
            Render(transform, "Water-worn flags along the west temple bank", shoulder,
                TempleBankMaterial(2, 20, "Temple eroded paving above the west sea cliff"), TempleBankOrder + 1);

            PlaceTempleBankRock(48.34f, new Vector2(2.28f, 2.33f), "TidewindHeadwaterLowerWestV1");
            PlaceTempleBankRock(51.27f, new Vector2(2.02f, 1.96f), "TidewindHeadwaterLowerEastV1");
            PlaceTempleBankRock(54.20f, new Vector2(2.47f, 2.52f), "TidewindHeadwaterUpperWestV1");
            PlaceTempleBankRock(57.56f, new Vector2(2.29f, 2.33f), "TidewindHeadwaterLowerWestV1");
            PlaceTempleBankRock(60.80f, new Vector2(2.42f, 2.51f), "TidewindHeadwaterUpperEastV1");
            PlaceTempleBankRock(63.12f, new Vector2(1.82f, 1.94f), "TidewindHeadwaterLowerEastV1");

            void AddCourse(Vector2 a, Vector2 b)
            {
                Vector2 footA = Foot(a);
                Vector2 footB = Foot(b);
                float y = (a.y + b.y) * .5f;
                float opacity = Mathf.SmoothStep(0f, 1f,
                    Mathf.Min(y - extent.yMin, extent.yMax - y) / 1.08f);
                Color stone = TempleSlate;
                stone.a = opacity;
                cliff.Quad(footA, footB, b, a, stone);
                var flags = new Color(.96f, .96f, .94f, opacity);
                shoulder.Quad(a, b, b + new Vector2(.43f, .05f), a + new Vector2(.43f, .05f), flags);
                var sea = new Color(.53f, .78f, .89f, opacity);
                wash.Quad(footA + Vector2.right * .08f, footB + Vector2.right * .08f,
                    footB + new Vector2(-.82f, -.24f), footA + new Vector2(-.82f, -.24f), sea);
            }

            static Vector2 Foot(Vector2 crown)
            {
                float strata = Mathf.PerlinNoise(crown.y * .48f, .73f);
                return crown + new Vector2(-.63f - strata * .97f, -.51f - strata * .88f);
            }
        }

        private int TempleWestWaterEdge(int row)
        {
            RectInt extent = DesignPackRuinsGeometry.DressedTempleWestWater;
            for (int x = extent.xMin; x < extent.xMax; x++)
                if (Deep(x - 1) && !Deep(x)) return x;
            return -1;

            bool Deep(int column) => Wet(column, row) &&
                !DesignPackRuinsGeometry.TideShallows.Contains(new Vector2(column + .5f, row + .5f));
        }

        private void PlaceTempleBankRock(float y, Vector2 size, string asset)
        {
            int edge = TempleWestWaterEdge(Mathf.FloorToInt(y));
            if (edge < 0) return;
            var rock = DesignPackWorldBuilder.PlaceArt(transform, "Exposed slate at the base of the temple island",
                "MapDesignAdditions/" + asset, new Rect(edge - size.x + .27f, y - size.y * .65f, size.x, size.y),
                spriteLit, TempleBankOrder + 2);
            rock.color = TempleSlate;
        }

        private Material TempleBankMaterial(int source, int mode, string name)
        {
            var material = new Material(surfaces[source]) { name = name };
            material.SetFloat("_Mode", mode);
            owned.Add(material);
            return material;
        }

        private void BuildTemplePodiumFooting()
        {
            var faces = new SurfaceMesh();
            // The central flight occupies the gap between the two stone wings.
            BuildWing(new Vector2(19.11f, 58.83f), new Vector2(22.04f, 58.77f), new Vector2(26.69f, 58.90f));
            BuildWing(new Vector2(30.32f, 58.90f), new Vector2(34.53f, 58.81f), new Vector2(37.86f, 58.92f));
            Render(transform, "Load-bearing rock under both halves of the temple podium", faces, 6, CourtOrder - 4);

            void BuildWing(Vector2 left, Vector2 middle, Vector2 right)
            {
                var toe = new Vector2(.04f, -.30f);
                Color facing = new Color(.70f, .77f, .88f);
                faces.Quad(left + new Vector2(-.05f, -.20f), middle + toe, middle + Vector2.up * .14f, left, facing);
                faces.Quad(middle + toe, right + new Vector2(.07f, -.20f), right, middle + Vector2.up * .14f, facing);
            }
        }

        private void BuildTempleStair(string name, Rect area, Color tint)
        {
            var shoulders = new SurfaceMesh();
            var joins = new SurfaceMesh();
            var tread = DesignPackWorldBuilder.PlaceArt(transform, name, "MapDesignAdditions/CampHutStoneStairV1",
                area, spriteLit, CourtOrder + 2);
            tread.color = tint;

            foreach (float side in new[] { -1f, 1f })
            {
                // Only the solid rock cheeks are blocked. Both landing ends remain open.
                Vector2 lowerCheek = Point(.36f, .15f);
                Vector2 middleCheek = Point(.32f, .46f);
                Vector2 upperCheek = Point(.27f, .82f);
                string suffix = side < 0f ? " west cheek" : " east cheek";
                DesignPackWorldBuilder.Edge(solids, name + suffix, lowerCheek, middleCheek, upperCheek);

                Vector2 apron = Point(.60f, .27f);
                Vector2 deck = Point(.60f, .91f);
                Vector2 lower = new Vector2(side * .18f, -.27f);
                shoulders.Quad(lowerCheek + new Vector2(side * .05f, -.28f), apron + lower, deck + lower, upperCheek,
                    TempleSlate);
                joins.Quad(upperCheek, deck + lower, deck + new Vector2(side * .18f, .20f),
                    Point(.26f, .99f), tint);

                Vector2 Point(float width, float rise) => new Vector2(area.center.x + side * area.width * width,
                    area.yMin + area.height * rise);
            }

            Render(transform, name + " stepped stone bearing into the court", shoulders, 6, CourtOrder - 1);
            Render(transform, name + " worn landing stones", joins, 2, CourtOrder);
        }
    }
}
