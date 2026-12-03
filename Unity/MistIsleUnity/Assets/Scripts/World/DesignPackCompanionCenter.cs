using System;
using System.Collections.Generic;
using MistIsle.Creatures;
using MistIsle.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed class DesignPackCompanionCenter : MonoBehaviour
    {
        internal const string RoomId = "camp-companion-center";
        internal const string DoorIn = "M00_STORAGE", DoorOut = "M00_CENTER_EXIT";
        internal const string Care = "M00_CENTER_CARE", Storage = "M00_CENTER_STORAGE";
        internal const string Mentor = "M00_CENTER_TRAINING", Register = "M00_CENTER_REGISTER";
        private const string TidewindGrassYoung = "MapDesignAdditions/TidewindGrassSeedPickedV1";
        private const string TidewindGrassRipe = "MapDesignAdditions/TidewindGrassSeedReadyV1";
        internal static readonly string[] PlotIds = { "M00_CENTER_PLOT_A", "M00_CENTER_PLOT_B", "M00_CENTER_PLOT_C" };
        internal static readonly Rect Bounds = new Rect(1312f, 0f, 32f, 25f);
        private static readonly Vector2 Entry = new Vector2(16f, 1.16f);
        private static readonly Vector2 Spawn = new Vector2(16f, 2.57f);
        private static readonly Rect ReceptionStairs = new Rect(12.55f, 9.73f, 6.9f, 3.45f);
        private static readonly Vector2[] PlotFeet = { new Vector2(24.3f, 3.7f), new Vector2(27.15f, 6.75f), new Vector2(23.9f, 9.04f) };
        private static readonly Vector2[] ResidentFeet = { new Vector2(7.1f, 7.1f), new Vector2(4.4f, 6.55f), new Vector2(9.3f, 6.1f),
            new Vector2(6.13f, 8.25f), new Vector2(8.52f, 8.63f), new Vector2(4.55f, 8.55f) };

        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly (GameObject growingBerries, GameObject ripeBerries, GameObject growingHerbs, GameObject ripeHerbs,
            GameObject growingGrass, GameObject ripeGrass)[] growth
            = new (GameObject, GameObject, GameObject, GameObject, GameObject, GameObject)[PlotIds.Length];
        private readonly SpriteRenderer[] residents = new SpriteRenderer[ResidentFeet.Length];
        private GameObject wovenMat;
        private Material spriteLit;
        private Transform solids;

        internal static DesignPackExit DoorFrom(string room)
        {
            const string camp = DesignPackTravelerHut.CampRoom;
            if (room != camp && room != RoomId) return null;
            if (!DesignPackCatalog.TryGetInteraction(DoorIn, out var node)) throw new InvalidOperationException("Companion center has no entrance.");
            Vector2 campDoor = node.ApproachPosition;
            return room == camp
                ? DesignPackExit.CampDoor(DoorIn, camp, RoomId, DoorOut, campDoor, Bounds.min + Spawn, Vector2.up)
                : DesignPackExit.CampDoor(DoorOut, RoomId, camp, DoorIn, Bounds.min + Entry, campDoor + Vector2.down * .9f, Vector2.down);
        }

        internal static void Attach(Transform parent, CoastalWorldLayout layout, Material material, Action<string, string> onInteract)
        {
            var host = new GameObject("Courtyard — 海岸伙伴中心");
            host.transform.SetParent(parent, false);
            host.transform.position = Bounds.min;
            var center = host.AddComponent<DesignPackCompanionCenter>();
            center.spriteLit = material;
            center.solids = new GameObject("Courtyard foundations").transform;
            center.solids.SetParent(host.transform, false);
            layout.AddRoom(RoomId, "海岸伙伴中心", Bounds.min + Spawn, Bounds);
            center.BuildGround();
            center.BuildHall();
            center.BuildGarden();
            center.BuildShelter();
            center.BuildBorders();
            AddStation("center-door", DoorOut, "返回海岸营地", Entry);
            AddStation("center-station", Care, "接待厅 · 恢复伙伴体力", new Vector2(16f, 15.87f));
            AddStation("center-station", Storage, "栖息庭 · 寄存与接回伙伴", new Vector2(8.5f, 4.33f));
            AddStation("center-station", Mentor, "训练台 · 潮息护航", new Vector2(23.32f, 13.49f));
            AddStation("center-station", Register, "收藏册 · 领取收集奖励", new Vector2(8.5f, 13.48f));
            for (int i = 0; i < PlotFeet.Length; i++)
            {
                var plot = AddStation("center-station", PlotIds[i], "苗圃 " + (i + 1) + " · 播种或采收", PlotFeet[i] + Vector2.down * .25f);
                // Both paved approaches activate the same plot. The trough remains solid to the traveler.
                var rear = new GameObject("Nursery access from the north path") { layer = plot.gameObject.layer };
                rear.transform.SetParent(plot.transform, false);
                rear.transform.localPosition = Vector2.up * 1.98f;
                var reach = rear.AddComponent<CircleCollider2D>();
                reach.isTrigger = true;
                reach.radius = .61f;
            }

            WorldInteraction AddStation(string kind, string id, string prompt, Vector2 point)
                => DesignPackWorldBuilder.Interaction(host.transform, layout, kind, id, prompt, point, .61f, onInteract);
        }

        private void BuildGround()
        {
            var material = new Material(Resources.Load<Shader>("Art/MapDesignAdditions/CoastalComposition"))
                { name = "Courtyard short turf and coastal slate" };
            material.SetFloat("_SurfaceMode", 5f);
            material.SetVector("_MapSize", new Vector4(Bounds.width, Bounds.height, 0, 0));
            material.SetTexture("_GrassTex", DesignPackCoastalComposition.RequiredGroundTexture("CampShortTurfV1"));
            material.SetTexture("_SandTex", DesignPackCoastalComposition.RequiredGroundTexture("CampPackedSandV1"));
            material.SetTexture("_CampPavingTex", DesignPackCoastalComposition.RequiredGroundTexture("CompanionCenterCourtyardSlateV1"));
            owned.Add(material);
            const int samples = 4;
            int width = (int)Bounds.width * samples, height = (int)Bounds.height * samples;
            var mask = new Texture2D(width, height, TextureFormat.RGBA32, false, true) {
                name = "Painted shelter and garden walks", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var points = new Color32[width * height];
            var terrace = Rect.MinMaxRect(5.5f, ReceptionStairs.yMax - .81f, 26.5f, 16.8f);
            var hallSill = Rect.MinMaxRect(14.55f, 15.85f, 17.45f, 18.36f);
            var landing = Rect.MinMaxRect(ReceptionStairs.xMin + .55f, ReceptionStairs.yMin - .68f,
                ReceptionStairs.xMax - .55f, ReceptionStairs.yMin + .32f);
            var nurseryFork = Rect.MinMaxRect(17.87f, 6.25f, 21.65f, 7.72f);
            var paths = new[] {
                (new[] { new Vector2(16, 0), new Vector2(16, 5.5f), new Vector2(15.7f, 9.2f), new Vector2(16, 15.6f) }, 1f, 2.05f),
                (new[] { new Vector2(5.5f, 4.45f), new Vector2(8.7f, 4.58f), new Vector2(12.1f, 5.62f), new Vector2(16, 5.5f),
                    new Vector2(19.6f, 5.86f), new Vector2(22.3f, 5.74f), new Vector2(24.3f, 5.61f), new Vector2(27.15f, 5.89f) }, .72f, 1.62f),
                (new[] { new Vector2(15.7f, 9.2f), new Vector2(19.25f, 8.8f), new Vector2(22.8f, 8.28f),
                    new Vector2(23.9f, 8.45f), new Vector2(24.13f, 7.39f), new Vector2(24.3f, 5.61f) }, .56f, 1.42f),
                (new[] { new Vector2(20.76f, 5.82f), new Vector2(21.73f, 4.31f), new Vector2(22.04f, 3.06f),
                    new Vector2(24.3f, 3.06f) }, .53f, 1.34f),
                (new[] { new Vector2(24.13f, 7.39f), new Vector2(25.0f, 8.51f), new Vector2(27.15f, 8.66f) }, .25f, .78f)
            };
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                var p = new Vector2((x + .5f) / samples, (y + .5f) / samples);
                float path = 0f;
                foreach (var (walk, inner, outer) in paths) for (int i = 1; i < walk.Length; i++)
                {
                    Vector2 tangent = walk[i] - walk[i - 1];
                    Vector2 projection = walk[i - 1] + tangent * Mathf.Clamp01(Vector2.Dot(p - walk[i - 1], tangent) / tangent.sqrMagnitude);
                    path = Mathf.Max(path, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, Vector2.Distance(projection, p))));
                }
                path = Mathf.Max(path, RoundedCoverage(p, nurseryFork, 1.04f));
                float upperPaving = Mathf.Max(RoundedCoverage(p, terrace, 1.04f), RoundedCoverage(p, hallSill, .42f));
                float lowerPaving = RoundedCoverage(p, landing, .84f);
                float mainApproach = (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.42f, 1.35f, Mathf.Abs(p.x - Entry.x))))
                    * Mathf.InverseLerp(4.35f, 8.7f, p.y);
                float walkCoverage = Mathf.Max(path, Mathf.Max(upperPaving, lowerPaving));
                float stone = Mathf.Max(lowerPaving, path * mainApproach * .68f);
                points[y * width + x] = new Color32((byte)(walkCoverage * 255f), (byte)(upperPaving * 255f), (byte)(stone * 255f), 255);
            }
            mask.SetPixels32(points);
            mask.Apply(false, true);
            owned.Add(mask);
            material.SetTexture("_SurfaceData", mask);
            var surface = new DesignPackSurfaceMesh();
            surface.Rect(new Rect(0f, 0f, Bounds.width, Bounds.height), Color.white);
            var mesh = surface.Create("Walkable stone and grass courtyard");
            owned.Add(mesh);
            var floor = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            floor.transform.SetParent(transform, false);
            floor.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = floor.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -31995;
        }

        private static float RoundedCoverage(Vector2 point, Rect inner, float edge)
        {
            var nearest = new Vector2(Mathf.Clamp(point.x, inner.xMin, inner.xMax), Mathf.Clamp(point.y, inner.yMin, inner.yMax));
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, edge, Vector2.Distance(nearest, point)));
        }

        private void BuildHall()
        {
            const string slate = "MapDesignAdditions/CoastalSlateFaceV1";
            DesignPackWorldBuilder.PlaceArt(transform, "West terrace rock wall", slate, new Rect(1.65f, 9.6f, 11.95f, 2.95f), spriteLit, -31000);
            DesignPackWorldBuilder.PlaceArt(transform, "East terrace rock wall", slate, new Rect(18.4f, 9.58f, 11.95f, 2.97f), spriteLit, -31000).flipX = true;
            DesignPackWorldBuilder.PlaceArt(transform, "Walkable stairs to the reception terrace", "MapDesignAdditions/CampHutStoneStairV1",
                ReceptionStairs, spriteLit, -30990);
            Solid("West terrace", new Vector2(7.32f, 11.17f), new Vector2(12.65f, 1.4f));
            Solid("East terrace", new Vector2(24.67f, 11.17f), new Vector2(12.65f, 1.4f));
            DesignPackWorldBuilder.PlaceArt(transform, "Bell pavilion", "MapDesignAdditions/CoastalPartnerHallV1",
                new Rect(4.42f, 14.38f, 23.16f, 10.56f), spriteLit, -1510);
            Solid("West pavilion wing", new Vector2(9.49f, 15.45f), new Vector2(9.6f, 1.04f));
            Solid("East pavilion wing", new Vector2(22.51f, 15.45f), new Vector2(9.6f, 1.04f));
            Solid("Pavilion rear wall", new Vector2(16f, 17.55f), new Vector2(23.2f, .88f));
            Solid("Pavilion west return", new Vector2(4.78f, 16.6f), new Vector2(.9f, 2.11f));
            Solid("Pavilion east return", new Vector2(27.22f, 16.6f), new Vector2(.9f, 2.11f));
            Art("Reception paving", "MapDesignAdditions/IslandSealPlatform", new Vector2(16f, 14.24f), 2.77f, -30980);
            Art("Collection ledger", "MapDesignAdditions/TravelerHutDeskV1", new Vector2(8.5f, 13.77f), 2.01f);
            Solid("Ledger desk", new Vector2(8.52f, 14.35f), new Vector2(1.99f, .55f));
            Art("Training equipment", "Environment/CampSupply", new Vector2(23.32f, 13.8f), 2.05f);
            Solid("Training workbench", new Vector2(23.33f, 14.34f), new Vector2(1.9f, .52f));
            foreach (float x in new[] { 5.8f, 12.0f, 20f, 26.4f })
                Art("Pavilion flower pot", "MapDesignAdditions/ForestGlowFlowers", new Vector2(x, 13.12f), 1.09f);
            Light("Bell pavilion entrance glow", new Vector2(16, 16.3f), new Color(1f, .75f, .47f), 5.3f, .47f);
            Light("Mentoring bench lantern", new Vector2(23.65f, 14.35f), new Color(1f, .81f, .52f), 3.55f, .24f);
        }

        private void BuildGarden()
        {
            for (int i = 0; i < PlotFeet.Length; i++)
            {
                Vector2 p = PlotFeet[i];
                Art("Nursery trough " + (i + 1), "MapDesignAdditions/CoastalNurseryTroughV1", p, 2.02f);
                Solid("Nursery trough legs " + (i + 1), p + Vector2.up * .7f, new Vector2(3.04f, 1.41f));
                int plantOrder = Mathf.RoundToInt(-p.y * 100f) + 1;
                var growingBerries = Art("Growing seedlings", "MapDesignAdditions/ForestShrub",
                    p + Vector2.up * .98f, .83f, plantOrder).gameObject;
                var ripeBerries = Art("Ripe flowering berries", "Environment/BushPink",
                    p + Vector2.up * .89f, 1.34f, plantOrder + 1).gameObject;
                growingBerries.SetActive(false);
                ripeBerries.SetActive(false);
                growth[i] = (growingBerries, ripeBerries, ForestHerbDisplay(p, plantOrder, false), ForestHerbDisplay(p, plantOrder, true),
                    TidewindGrassDisplay(p, plantOrder, false), TidewindGrassDisplay(p, plantOrder, true));
                Art("Watering barrel", "Environment/Barrel", p + new Vector2(2.02f, .52f), 1.18f);
                Solid("Watering barrel", p + new Vector2(2.02f, .72f), new Vector2(.68f, .43f));
            }
        }

        private GameObject ForestHerbDisplay(Vector2 foot, int sortingOrder, bool ripe)
        {
            var display = new GameObject(ripe ? "Mature forest herbs" : "Growing forest herbs");
            display.transform.SetParent(transform, false);
            var shoots = ripe ? new[]
            {
                (new Vector2(-.70f, 1.14f), .93f, "Environment/FlowerBlue"),
                (new Vector2(.62f, 1.22f), .92f, "Environment/FlowerBlue"),
                (new Vector2(-.06f, .91f), .62f, "Environment/FlowerWhite")
            } : new[]
            {
                (new Vector2(-.37f, 1.07f), .43f, "MapDesignAdditions/ForestShrub"),
                (new Vector2(.38f, .92f), .40f, "Environment/FlowerBlue")
            };
            for (int i = 0; i < shoots.Length; i++)
            {
                var (offset, height, art) = shoots[i];
                var shoot = DesignPackWorldBuilder.Prop(display.transform, "Forest herb", Sprite(art), foot + offset, height, spriteLit);
                shoot.GetComponent<SpriteRenderer>().sortingOrder = sortingOrder + i;
            }
            display.SetActive(false);
            return display;
        }

        private void BuildShelter()
        {
            Art("Resting companions' awning", "Environment/Tent", new Vector2(6.83f, 8.6f), 3.76f);
            Solid("Shelter supports", new Vector2(6.83f, 9.54f), new Vector2(3f, .61f));
            Art("Keeper's check-in desk", "MapDesignAdditions/TravelerHutDeskV1", new Vector2(8.52f, 4.64f), 1.67f);
            Solid("Check-in desk", new Vector2(8.52f, 5.04f), new Vector2(1.48f, .45f));
            foreach (var foot in new[] { new Vector2(3.72f, 5.7f), new Vector2(6.55f, 5.43f), new Vector2(10.57f, 5.85f) })
            {
                Art("Enclosure rail", "Environment/FenceTimber", foot, 1.17f);
                Solid("Enclosure rail", foot + Vector2.up * .14f, new Vector2(2.6f, .22f));
            }
            wovenMat = Art("Woven tidewind companion mat", "MapDesignAdditions/CompanionWovenMatV1",
                ResidentFeet[0] - Vector2.up * .43f, .91f, -30970).gameObject;
            wovenMat.SetActive(false);
            for (int i = 0; i < residents.Length; i++)
            {
                var resident = new GameObject("Resting companion " + (i + 1), typeof(SpriteRenderer));
                resident.transform.SetParent(transform, false);
                residents[i] = resident.GetComponent<SpriteRenderer>();
                residents[i].sharedMaterial = spriteLit;
                residents[i].sortingOrder = Mathf.RoundToInt(-ResidentFeet[i].y * 100f);
            }
        }

        private GameObject TidewindGrassDisplay(Vector2 foot, int sortingOrder, bool ripe)
        {
            var display = new GameObject(ripe ? "Mature tidewind grass" : "Growing tidewind grass");
            display.transform.SetParent(transform, false);
            Sprite sprite = Sprite(ripe ? TidewindGrassRipe : TidewindGrassYoung);
            for (int i = 0; i < 3; i++)
            {
                var offset = new Vector2((i - 1) * .70f, i == 1 ? 1.06f : 1.21f);
                float height = ripe ? .91f : .28f;
                var shoot = DesignPackWorldBuilder.Prop(display.transform, "Tidewind grass", sprite, foot + offset, height, spriteLit)
                    .GetComponent<SpriteRenderer>();
                shoot.flipX = i == 0;
                shoot.sortingOrder = sortingOrder + (i == 1 ? 2 : 0);
            }
            display.SetActive(false);
            return display;
        }

        private void BuildBorders()
        {
            Solid("Courtyard west edge", new Vector2(.63f, 12.5f), new Vector2(.78f, 25f));
            Solid("Courtyard east edge", new Vector2(31.37f, 12.5f), new Vector2(.78f, 25f));
            Solid("Courtyard south edge", new Vector2(16f, .4f), new Vector2(32f, .64f));
            Solid("Hall's sheltered north slope", new Vector2(16f, 19.17f), new Vector2(32f, 2.4f));
            foreach (var foot in new[] { new Vector2(2.1f, 2.4f), new Vector2(4.4f, 2.6f), new Vector2(2.8f, 11.9f), new Vector2(3.2f, 16.15f),
                new Vector2(4.4f, 19f), new Vector2(7.1f, 20.2f), new Vector2(24.9f, 20.36f), new Vector2(28.4f, 18.85f),
                new Vector2(30.01f, 15.1f), new Vector2(29.1f, 8.79f), new Vector2(30, 4.1f), new Vector2(28.1f, 2.22f) })
            {
                Art("Coastal shelter trees", DesignPackForestSanctuary.TreeKey(foot), foot, 4.8f + Mathf.Sin(foot.x) * .6f);
                Solid("Tree trunk", foot + Vector2.up * .24f, new Vector2(.84f, .5f));
                Art("Coastal shelter shrubs", "MapDesignAdditions/ForestShrub", foot + new Vector2(.93f, -.46f), 1.23f);
                Art("Shelter flowerbank", "MapDesignAdditions/ForestGlowFlowers", foot + new Vector2(-.88f, -.21f), .81f);
            }
            foreach (float x in new[] { 12.85f, 19.15f })
            {
                Art("Courtyard gate lantern", "Environment/Lantern", new Vector2(x, 1.4f), 1.85f);
                Art("Stair lantern", "Environment/Lantern", new Vector2(x, 9.43f), 1.74f);
                Light("Stair lamplight", new Vector2(x, 10.46f), new Color(1f, .78f, .48f), 3.28f, .28f);
            }
        }

        internal void Refresh(IReadOnlyList<CompanionNurseryPlot> plots, IReadOnlyList<CreatureInstance> stored,
            IReadOnlyDictionary<string, CreatureSpecies> catalog, bool matPlaced)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            wovenMat.SetActive(matPlaced);
            for (int i = 0; i < growth.Length; i++)
            {
                CompanionNurseryPlot plot = null;
                foreach (var candidate in plots) if (candidate.index == i) { plot = candidate; break; }
                var crop = plot?.Crop;
                bool growing = plot != null && plot.readyAtUtc > now;
                bool ripe = plot != null && !growing;
                growth[i].growingBerries.SetActive(growing && crop == CompanionNurseryCrop.Berries);
                growth[i].ripeBerries.SetActive(ripe && crop == CompanionNurseryCrop.Berries);
                growth[i].growingHerbs.SetActive(growing && crop == CompanionNurseryCrop.ForestHerbs);
                growth[i].ripeHerbs.SetActive(ripe && crop == CompanionNurseryCrop.ForestHerbs);
                growth[i].growingGrass.SetActive(growing && crop == CompanionNurseryCrop.TidewindGrass);
                growth[i].ripeGrass.SetActive(ripe && crop == CompanionNurseryCrop.TidewindGrass);
            }
            for (int i = 0; i < residents.Length; i++)
            {
                var renderer = residents[i];
                Sprite sprite = null;
                if (i < stored.Count && catalog.ContainsKey(stored[i].speciesId))
                    sprite = CreatureWorldPixels.Idle(stored[i].speciesId);
                if (renderer.sprite == sprite) continue;
                renderer.sprite = sprite;
                if (sprite == null) continue;
                Rect visible = ActorVisualSizing.GetVisibleLocalBounds(sprite);
                float scale = 1.18f / visible.height;
                renderer.transform.localScale = Vector3.one * scale;
                renderer.transform.localPosition = (Vector3)ResidentFeet[i] - new Vector3(visible.center.x, visible.yMin) * scale;
            }
        }

        private SpriteRenderer Art(string name, string key, Vector2 point, float height, int? order = null)
        {
            var renderer = DesignPackWorldBuilder.Prop(transform, name, Sprite(key), point, height, spriteLit).GetComponent<SpriteRenderer>();
            if (order.HasValue) renderer.sortingOrder = order.Value;
            return renderer;
        }

        private static Sprite Sprite(string key) => Resources.Load<Sprite>("Art/" + key)
            ?? throw new InvalidOperationException("Missing companion center art " + key);

        private void Solid(string name, Vector2 point, Vector2 size)
            => DesignPackWorldBuilder.Box(solids, "Foundation-" + name, point, size);

        private void Light(string name, Vector2 point, Color color, float radius, float intensity)
        {
            var host = new GameObject(name, typeof(Light2D));
            host.transform.SetParent(transform, false);
            host.transform.localPosition = point;
            var light = host.GetComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
        }

        private void OnDestroy()
        {
            foreach (var asset in owned)
                if (asset != null) { if (Application.isPlaying) Destroy(asset); else DestroyImmediate(asset); }
        }
    }
}
