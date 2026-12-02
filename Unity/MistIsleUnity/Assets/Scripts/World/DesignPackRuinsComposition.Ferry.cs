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
        private Transform floodedQuaySteps, drainedQuaySteps;

        private void BuildFerryQuays()
        {
            floodedQuaySteps = Child(transform, "High tide over the boarding steps");
            drainedQuaySteps = Child(transform, "Low water at the boarding steps");
            westMooring = BuildFerryQuay(true);
            eastMooring = BuildFerryQuay(false);
            ShowQuayWaterLevel(false);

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

        private (SpriteRenderer Pillar, Light2D Lamp) BuildFerryQuay(bool west)
        {
            Rect quay = west ? DesignPackRuinsGeometry.FerryWestQuay : DesignPackRuinsGeometry.FerryEastQuay;
            float edge = west ? quay.xMax : quay.xMin;
            float inland = west ? -1f : 1f;
            var shade = new SurfaceMesh();
            shade.Disc(new Vector2(edge + inland * .68f, 40.58f), new Vector2(1.32f, .45f), new Color(.034f, .10f, .14f, .56f));
            Render(transform, "Quay contact with the water", shade, contactShade, CourtOrder - 11);
            var masonry = DesignPackWorldBuilder.PlaceArt(transform,
                west ? "West salt-worn quay masonry" : "East salt-worn quay masonry",
                "MapDesignAdditions/TideCanalQuayAshlarV1",
                new Rect(west ? edge - 4.58f : edge - .12f, 40.48f, 4.70f, 3.91f), spriteLit, CourtOrder - 5);
            masonry.flipX = !west;
            masonry.color = new Color(.87f, .91f, .95f);
            BuildBoardingSteps(west, edge);

            Vector2 marker = west ? new Vector2(48.35f, 44.55f) : new Vector2(61.95f, 44.55f);
            var pillar = SpriteProp(transform, "Canal quay marker built into the stone bank",
                "MapDesignAdditions/FerryMooringPierV1", marker, west ? 4.16f : 4.02f);
            pillar.flipX = !west;
            Foundation("Mooring marker stone foot", marker + Vector2.up * .26f, new Vector2(1.08f, .58f));
            var lamp = Light(transform, west ? "West mooring signal" : "East mooring signal",
                marker + Vector2.up * 2.30f, MooringBlue, 3.55f, 0f);
            return (pillar, lamp);
        }

        private void BuildBoardingSteps(bool west, float edge)
        {
            string bank = west ? "West" : "East";
            float intoCanal = west ? 1f : -1f;
            float centre = edge - intoCanal * .75f;
            // The upper flags extend into the bank, leaving the bottom landing in contact with the side of the raft.
            var bounds = new Rect(west ? edge - 2.42f : edge - .24f, 42.04f, 2.66f, 2.04f);
            var stair = DesignPackWorldBuilder.PlaceArt(transform, bank + " ferry boarding stair",
                "MapDesignAdditions/TideCanalSideStairV1", bounds, spriteLit, CourtOrder);
            stair.flipX = !west;
            stair.color = new Color(.89f, .91f, .94f);

            // Match the two stone cheeks. The centre stays open to the dry landing and the canal keeps its deep-water collision.
            Foundation(bank + " quay north stair cheek", new Vector2(centre - intoCanal * .36f, 43.88f), new Vector2(.83f, .21f));
            Foundation(bank + " quay south stair cheek", new Vector2(centre + intoCanal * .14f, 42.16f), new Vector2(.85f, .22f));

            // The damp lower steps start at the same edge as the high-water wash on both mirrored quays.
            var source = stair.sprite;
            Rect full = source.rect;
            float offset = Mathf.Round(full.width * .56f);
            var lowerSteps = new Rect(full.x + offset, full.y, full.width - offset, full.height);
            var submerged = Sprite.Create(source.texture, lowerSteps, new Vector2(.5f, 0f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            submerged.name = "Submerged courses of the ferry stair";
            owned.Add(submerged);
            var wet = Child(floodedQuaySteps, bank + " submerged treads");
            wet.localPosition = stair.transform.localPosition + Vector3.right * (intoCanal * offset * bounds.width / full.width * .5f);
            wet.localScale = stair.transform.localScale;
            var stone = wet.gameObject.AddComponent<SpriteRenderer>();
            stone.sprite = submerged;
            stone.flipX = stair.flipX;
            stone.sharedMaterial = spriteLit;
            stone.color = new Color(.32f, .62f, .69f);
            stone.sortingOrder = CourtOrder + 1;

            FerryWash(floodedQuaySteps, bank + " foam at the high water mark",
                new Vector2(edge - intoCanal * .93f, 42.79f), 1.25f, .21f, new Color(.80f, .93f, 1f, .88f), CourtOrder + 2);
            FerryWash(drainedQuaySteps, bank + " wash at the exposed foot",
                new Vector2(edge - intoCanal * .08f, 42.62f), 1.13f, .16f, new Color(.76f, .90f, .94f, .77f), CourtOrder + 1);
        }

        private void FerryWash(Transform parent, string name, Vector2 centre, float span, float width, Color tint, int order)
        {
            var wash = DesignPackWorldBuilder.PlaceArt(parent, name, "MapDesignAdditions/LighthouseBreakerFoamV1",
                new Rect(0f, 0f, span, width), spriteLit, order);
            wash.transform.localPosition = new Vector3(centre.x + width * .5f, centre.y);
            wash.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wash.color = tint;
        }

        internal void ShowQuayWaterLevel(bool powered)
        {
            floodedQuaySteps.gameObject.SetActive(!powered);
            drainedQuaySteps.gameObject.SetActive(powered);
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
