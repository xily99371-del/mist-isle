using UnityEngine;
using UnityEngine.Rendering.Universal;
using SurfaceMesh = MistIsle.World.DesignPackSurfaceMesh;

namespace MistIsle.World
{
    public sealed partial class DesignPackRuinsComposition
    {
        private static readonly Color MooringBlue = new Color(.40f, .90f, 1f);
        private static readonly Color DormantMooring = new Color(.59f, .61f, .68f);
        private static readonly Color WaitingMooring = new Color(.82f, .88f, .95f);
        private (SpriteRenderer Pillar, Light2D Lamp) westMooring;
        private (SpriteRenderer Pillar, Light2D Lamp) eastMooring;
        private SpriteRenderer ferryStonework;

        private void BuildFerryQuays()
        {
            var weathered = new Material(surfaces[2]) { name = "Worn quay paving bonded into the bank" };
            weathered.SetFloat("_Mode", 18f);
            owned.Add(weathered);
            westMooring = BuildFerryQuay(true, weathered);
            eastMooring = BuildFerryQuay(false, weathered);

            BuildEastCanalBanks();
            BuildCentralCanalWash();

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

        private (SpriteRenderer Pillar, Light2D Lamp) BuildFerryQuay(bool west, Material weathered)
        {
            Rect quay = west ? DesignPackRuinsGeometry.FerryWestQuay : DesignPackRuinsGeometry.FerryEastQuay;
            float edge = west ? quay.xMax : quay.xMin;
            float bank = west ? -1f : 1f;
            Vector2 Point(float back, float y) => new Vector2(edge + back * bank, y);

            var face = new SurfaceMesh();
            face.Quad(Point(.12f, 40.56f), Point(3.22f, 40.93f), Point(3.35f, 41.98f), Point(.17f, 41.82f), TideStone * .71f);
            face.Quad(Point(-.27f, 40.83f), Point(.12f, 40.56f), Point(.17f, 41.82f), Point(-.22f, 42.02f), TideStone * .79f);
            var coping = new SurfaceMesh();
            coping.Quad(Point(-.08f, 41.76f), Point(3.44f, 41.94f), Point(3.49f, 42.24f), Point(.14f, 42.08f), Limestone);
            coping.Quad(Point(-.08f, 41.76f), Point(.17f, 42.08f), Point(.19f, 44.02f), Point(-.06f, 44.27f), TideStone);
            var paving = new SurfaceMesh();
            paving.Quad(Point(.16f, 42.01f), Point(3.42f, 42.10f), Point(3.78f, 44.58f), Point(.49f, 44.48f), Limestone * .89f);
            paving.Quad(Point(.1f, 42.0f), Point(.39f, 42.03f), Point(.63f, 44.42f), Point(.03f, 44.28f), Limestone * .94f);
            var shade = new SurfaceMesh();
            shade.Disc(Point(.68f, 40.58f), new Vector2(1.32f, .45f), new Color(.034f, .10f, .14f, .56f));
            Render(transform, "Quay contact with the water", shade, contactShade, CourtOrder - 11);
            Render(transform, "Low bonded ashlar face set back from the ferry", face, weathered, CourtOrder - 8);
            Render(transform, "Weathered paving continuous with the bank", paving, weathered, CourtOrder - 5);
            Render(transform, "Worn limestone coping and mooring edge", coping, 2, CourtOrder - 3);

            Vector2 marker = west ? new Vector2(48.35f, 44.55f) : new Vector2(61.95f, 44.55f);
            var pillar = SpriteProp(transform, "Canal quay marker built into the stone bank",
                "MapDesignAdditions/FerryMooringPierV1", marker, west ? 4.16f : 4.02f);
            pillar.flipX = !west;
            Foundation("Mooring marker stone foot", marker + Vector2.up * .26f, new Vector2(1.08f, .58f));
            var lamp = Light(transform, west ? "West mooring signal" : "East mooring signal",
                marker + Vector2.up * 2.30f, MooringBlue, 3.55f, 0f);
            return (pillar, lamp);
        }

        internal void ShowFerrySignal(bool powered, bool moving, bool westDocked)
        {
            float pulse = .38f + .34f * (.5f + .5f * Mathf.Sin(Time.time * 6f));
            float dockedLamp = powered ? moving ? pulse : .94f : 0f;
            float farLamp = powered ? moving ? 1.10f - pulse : .25f : 0f;
            Color near = powered ? Color.white : DormantMooring;
            Color far = powered ? moving ? Color.white : WaitingMooring : DormantMooring;
            westMooring.Pillar.color = westDocked ? near : far;
            eastMooring.Pillar.color = westDocked ? far : near;
            westMooring.Lamp.intensity = westDocked ? dockedLamp : farLamp;
            eastMooring.Lamp.intensity = westDocked ? farLamp : dockedLamp;
            ferryStonework.color = powered ? Color.white : new Color(.67f, .72f, .79f);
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
            ferryStonework = DesignPackWorldBuilder.PlaceArt(host, "Ferry deck with a tide spiral and hanging stone footings",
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
