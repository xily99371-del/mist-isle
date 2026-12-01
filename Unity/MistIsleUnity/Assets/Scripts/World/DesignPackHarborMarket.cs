using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The western coast's delivery shelter, supply counter and walkable market apron.</summary>
    [DisallowMultipleComponent]
    internal sealed class DesignPackHarborMarket : MonoBehaviour
    {
        private const string Art = "MapDesignAdditions/";
        private const string EnvironmentArt = "Environment/";
        private const int GroundOrder = -31396;
        private static readonly Color CoastalStone = new Color(.76f, .83f, .78f);
        internal static readonly Vector2[] ApproachTrail = {
            new Vector2(14.9f, 13.6f), new Vector2(15.5f, 16.4f), new Vector2(15.9f, 20f),
            new Vector2(14.6f, 22.55f), new Vector2(15.15f, 25.18f)
        };
        private readonly List<Object> owned = new List<Object>();
        private Material spriteLit;
        private Transform collision;

        internal static void Attach(Transform mapRoot, Material spriteLit)
        {
            var host = new GameObject("Western harbour supply market");
            host.transform.SetParent(mapRoot, false);
            var market = host.AddComponent<DesignPackHarborMarket>();
            market.spriteLit = spriteLit;
            market.collision = mapRoot.Find("Collision");
            market.Build();
        }

        private void Build()
        {
            var shade = new DesignPackSurfaceMesh();
            BuildSupplyHall(shade);
            BuildUnloadingShelter(shade);
            DrawGroundShade(shade);
        }

        private void BuildSupplyHall(DesignPackSurfaceMesh shade)
        {
            // The loading floor and central ramp stay below the traveler and clear in front of the solid counter.
            var foundation = new Rect(11.43f, 26.20f, 5.88f, 1.18f);
            Place("Slate footings beneath the west end of the counter", Art + "CoastalSlateFaceV1", foundation,
                GroundOrder - 3, CoastalStone);
            var deck = new Rect(11.60f, 22.12f, 11.30f, 5.98f);
            Place("Walkable timber market deck and south ramp", Art + "HarborMarketDeckV1", deck,
                GroundOrder, new Color(.99f, .96f, .89f));
            shade.Disc(new Vector2(16.75f, 24.0f), new Vector2(5.43f, 1.64f), new Color(.21f, .20f, .13f, .56f));
            BuildDeckRetainingWall();
            Body("West loading stair post", new Vector2(12.13f, 22.76f), new Vector2(.42f, .44f));
            Body("East loading stair post", new Vector2(16.16f, 22.84f), new Vector2(.36f, .40f));

            // The existing counter foundation at y27.05 sets occlusion. The canopy overhang is visual.
            var hall = new Rect(11.12f, 26.66f, 9.84f, 7.62f);
            Place("M00_SUPPLY_SHOP_Art", Art + "HarborMarketHallV2", hall, -2705, Color.white);
            shade.Disc(new Vector2(16.60f, 26.72f), new Vector2(5.03f, 1.11f), new Color(.22f, .14f, .09f, .53f));

            Cargo("Left freight barrels", "Barrel", new Vector2(11.54f, 26.86f), .94f, new Vector2(.55f, .40f));
            Cargo("Box of outbound coastal supplies", "Crate", new Vector2(21.33f, 26.79f), .84f, new Vector2(.62f, .43f));
            Cargo("Eastern empty freight barrel", "Barrel", new Vector2(22.10f, 27.01f), .82f, new Vector2(.50f, .36f));
            Place("West timber apron end under the shop canopy", EnvironmentArt + "RockSmall",
                new Rect(10.98f, 25.76f, 1.03f, .59f), GroundOrder + 4, CoastalStone);
            Place("Moss at the east end of the shop apron", Art + "ForestShrub",
                new Rect(21.78f, 25.50f, 1.16f, .99f), -2550, Color.white);
            var lamp = new Vector2(20.97f, 27.72f);
            Prop("Supply market's warm stock lamp", EnvironmentArt + "Lantern", lamp, 1.70f);
            DesignPackLighthouseScene.PointLight(transform, "Warm lamplight under the supply canopy", lamp + Vector2.up * .91f,
                new Color(1f, .80f, .51f), 5.40f, .24f);
        }

        private void BuildDeckRetainingWall()
        {
            var wall = new GameObject("Foundation-Southeast market deck retaining wall", typeof(PolygonCollider2D));
            wall.transform.SetParent(collision, false);
            // Follow the projected toe and coping of the painted wall. The south stair
            // ends at the first post, and the pavement connects to the deck behind the last.
            wall.GetComponent<PolygonCollider2D>().points = new[] {
                new Vector2(15.88f, 22.76f), new Vector2(17.52f, 22.77f), new Vector2(18.70f, 23.02f),
                new Vector2(20.93f, 24.18f), new Vector2(22.62f, 25.54f), new Vector2(22.68f, 27.25f),
                new Vector2(21.06f, 26.13f), new Vector2(18.53f, 24.41f), new Vector2(17.35f, 24.10f),
                new Vector2(15.82f, 24.17f)
            };
        }

        private void BuildUnloadingShelter(DesignPackSurfaceMesh shade)
        {
            // The separate blue shade on the blueprint is a working berth store, with no trade interaction.
            var outcrop = new Rect(8.52f, 16.95f, 5.59f, 1.14f);
            Place("Stone shoulder below the unloading shade", Art + "CoastalSlateFaceV1", outcrop,
                GroundOrder - 3, CoastalStone);
            var shelter = new Rect(8.79f, 17.48f, 4.41f, 3.92f);
            Place("Blue harbour unloading awning", Art + "HarborExchangeAwningV1", shelter, -1780, Color.white);
            // Each stone plinth meets the ground at a different depth beneath the canopy.
            Body("West post under the unloading awning", new Vector2(9.68f, 18.09f), new Vector2(.55f, .38f));
            Body("Front post under the unloading awning", new Vector2(11.90f, 17.70f), new Vector2(.55f, .40f));
            Body("East post under the unloading awning", new Vector2(12.93f, 18.26f), new Vector2(.50f, .42f));
            Body("Stacked cargo under the unloading awning", new Vector2(10.88f, 18.15f), new Vector2(1.42f, .45f));
            shade.Disc(new Vector2(11.05f, 17.72f), new Vector2(2.42f, .68f), new Color(.18f, .19f, .16f, .49f));

            Cargo("Crate at the harbour unloading steps", "Crate", new Vector2(13.52f, 17.12f), .86f, new Vector2(.54f, .34f));
            Cargo("Barrel below the unloading shade", "Barrel", new Vector2(12.79f, 16.45f), .73f, new Vector2(.47f, .32f));
            Cargo("Harbour delivery crate near the shore", "Crate", new Vector2(11.66f, 13.08f), .69f, new Vector2(.48f, .32f));
            Prop("Lantern holding the western approach", EnvironmentArt + "Lantern", new Vector2(13.79f, 14.8f), 1.34f);
            Prop("Grass rooted below the loading shade", Art + "ForestShrub", new Vector2(8.75f, 16.9f), 1.25f);
            Prop("Loading path flowers on the west slate", Art + "ForestGlowFlowers", new Vector2(10.56f, 15.63f), .69f);
            Prop("Bright salt flowers below the market terrace", Art + "ForestMeadowFlowerBankV1", new Vector2(11.18f, 22.77f), .82f);
            DesignPackLighthouseScene.PointLight(transform, "Amber freight and unloading light", new Vector2(12.43f, 18.87f),
                new Color(1f, .73f, .47f), 4.28f, .25f);
        }

        private void Cargo(string name, string asset, Vector2 point, float height, Vector2 size)
        {
            Prop(name, EnvironmentArt + asset, point, height);
            Body(name, point + Vector2.up * .16f, size);
        }

        private void Body(string name, Vector2 point, Vector2 size)
            => DesignPackWorldBuilder.Box(collision, "Foundation-" + name, point, size);

        private void Prop(string name, string key, Vector2 point, float height)
            => DesignPackWorldBuilder.Prop(transform, name, Resources.Load<Sprite>("Art/" + key), point, height, spriteLit);

        private void Place(string name, string key, Rect area, int order, Color color)
            => DesignPackWorldBuilder.PlaceArt(transform, name, key, area, spriteLit, order).color = color;

        private void DrawGroundShade(DesignPackSurfaceMesh shade)
        {
            var material = new Material(Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry"))
                { name = "Harbour market shade and sheltered contact shadows" };
            material.SetFloat("_Mode", 13);
            var mesh = shade.Create(material.name);
            owned.Add(material);
            owned.Add(mesh);
            var host = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(transform, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = GroundOrder - 4;
        }

        private void OnDestroy()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
        }
    }
}
