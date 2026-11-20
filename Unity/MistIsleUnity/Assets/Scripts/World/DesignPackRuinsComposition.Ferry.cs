using UnityEngine;
using UnityEngine.Rendering.Universal;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private static readonly Color MooringBlue = new Color(.40f, .90f, 1f);
        private Light2D westMooring;
        private Light2D eastMooring;

        private void BuildFerryQuays()
        {
            westMooring = BuildFerryQuay(true);
            eastMooring = BuildFerryQuay(false);

            var ledge = new SurfaceMesh();
            ledge.Quad(new Vector2(62.03f, 40.45f), new Vector2(65.94f, 39.96f),
                new Vector2(66.1f, 42.0f), new Vector2(62.46f, 42.35f), TideStone * .84f);
            var toe = new SurfaceMesh();
            toe.Quad(new Vector2(62.08f, 39.43f), new Vector2(65.95f, 38.86f),
                new Vector2(65.94f, 39.96f), new Vector2(62.03f, 40.45f), TideStone * .67f);
            Render(transform, "Low stone path along the east backwater", ledge, 2, CourtOrder - 4);
            Render(transform, "Water-darkened toe beneath the backwater path", toe, 6, CourtOrder - 7);

            var plants = new[] {
                (new Vector2(48.75f, 40.27f), .94f, false),
                (new Vector2(50.05f, 45.08f), 1.27f, true),
                (new Vector2(51.02f, 39.74f), 1.03f, true),
                (new Vector2(59.83f, 45.08f), 1.02f, false),
                (new Vector2(60.66f, 40.01f), 1.31f, true),
                (new Vector2(63.10f, 39.64f), 1.09f, false),
                (new Vector2(66.36f, 39.52f), .86f, true)
            };
            foreach (var (foot, height, slate) in plants)
            {
                string art = slate ? "CanalSlateCoralV1" : "CanalSeaweedCoralV1";
                var plant = SpriteProp(transform, "Coral braced against the canal masonry", "MapDesignAdditions/" + art, foot, height);
                plant.flipX = foot.x > 56f;
                plant.color = new Color(.84f, .91f, .97f);
            }
        }

        private Light2D BuildFerryQuay(bool west)
        {
            Rect quay = west ? DesignPackRuinsGeometry.FerryWestQuay : DesignPackRuinsGeometry.FerryEastQuay;
            float edge = west ? quay.xMax : quay.xMin;
            float bank = west ? -1f : 1f;
            Vector2 Point(float back, float y) => new Vector2(edge + back * bank, y);

            var face = new SurfaceMesh();
            face.Quad(Point(.08f, 39.76f), Point(3.22f, 40.18f), Point(3.35f, 41.98f), Point(.17f, 41.82f), TideStone * .68f);
            face.Quad(Point(-.52f, 40.23f), Point(.08f, 39.76f), Point(.17f, 41.82f), Point(-.22f, 42.02f), TideStone * .77f);
            var coping = new SurfaceMesh();
            coping.Quad(Point(-.08f, 41.76f), Point(3.44f, 41.94f), Point(3.49f, 42.24f), Point(.14f, 42.08f), Limestone);
            coping.Quad(Point(-.08f, 41.76f), Point(.17f, 42.08f), Point(.19f, 44.02f), Point(-.06f, 44.27f), TideStone);
            var paving = new SurfaceMesh();
            paving.Quad(Point(.16f, 42.01f), Point(3.42f, 42.10f), Point(3.78f, 44.58f), Point(.49f, 44.48f), Limestone * .89f);
            paving.Quad(Point(.1f, 42.0f), Point(.39f, 42.03f), Point(.63f, 44.42f), Point(.03f, 44.28f), Limestone * .94f);
            var shade = new SurfaceMesh();
            shade.Disc(Point(.72f, 40f), new Vector2(1.25f, .61f), new Color(.034f, .10f, .14f, .64f));
            Render(transform, "Quay contact with the water", shade, contactShade, CourtOrder - 11);
            Render(transform, "Deep ashlar face beneath the ferry quay", face, 6, CourtOrder - 8);
            Render(transform, "Weathered paving continuous with the bank", paving, 2, CourtOrder - 5);
            Render(transform, "Worn limestone coping and mooring edge", coping, 2, CourtOrder - 3);

            Vector2 marker = west ? new Vector2(48.35f, 44.55f) : new Vector2(61.95f, 44.55f);
            var pillar = SpriteProp(transform, "Canal quay marker built into the stone bank",
                "MapDesignAdditions/FerryMooringPierV1", marker, west ? 4.16f : 4.02f);
            pillar.flipX = !west;
            Foundation("Mooring marker stone foot", marker + Vector2.up * .26f, new Vector2(1.08f, .58f));
            return Light(transform, "Mooring signal showing the ferry position", marker + Vector2.up * 2.72f, MooringBlue, 3.55f, .16f);
        }

        internal void ShowFerrySignal(bool powered, bool moving, bool westDocked)
        {
            float pulse = .24f + .15f * (Mathf.Sin(Time.time * 6f) * .5f + .5f);
            float occupied = !powered ? .08f : moving ? pulse : .68f;
            float other = !powered ? .08f : moving ? pulse : .18f;
            westMooring.intensity = westDocked ? occupied : other;
            eastMooring.intensity = westDocked ? other : occupied;
        }

        internal static void AttachBackwaterShellLight(GameObject visual, Vector2 foot)
        {
            Transform root = visual.transform;
            var glow = Light(root, "Glint from the collectable backwater shells",
                root.InverseTransformPoint(foot + Vector2.up * .28f), MooringBlue, 1.55f, .26f);
            glow.transform.localScale = Vector3.one / Mathf.Max(.0001f, root.lossyScale.x);
        }

        internal Transform BuildFloatingDeck(Transform parent, out Transform wake)
        {
            Transform host = Child(parent, "Floating ashlar masonry deck");
            DesignPackWorldBuilder.PlaceArt(host, "Ferry deck with a tide spiral and hanging stone footings",
                "MapDesignAdditions/TideCanalFerryV1", new Rect(-2.28f, -1.65f, 4.56f, 2.78f), spriteLit, CourtOrder + 3);
            var shade = new SurfaceMesh();
            shade.Disc(new Vector2(0f, -.9f), new Vector2(2.65f, 1.24f), new Color(.032f, .12f, .18f, .72f));
            Render(parent, "Floating ferry contact shadow", shade, contactShade, CourtOrder - 2);

            wake = Child(parent, "Wake expanding behind the moving ferry");
            var foam = new SurfaceMesh();
            foam.Rect(new Rect(-5.35f, -2.2f, 4.13f, 2.97f), new Color(.75f, .97f, 1f, .81f));
            var wakeMaterial = new Material(surfaces[2].shader) { name = "Traveling wake with broken foam" };
            wakeMaterial.SetFloat("_Mode", 15f);
            owned.Add(wakeMaterial);
            Render(wake, "Animated wakes curling off the port and starboard stones", foam, wakeMaterial, CourtOrder - 1);
            wake.gameObject.SetActive(false);
            return host;
        }
    }
}
