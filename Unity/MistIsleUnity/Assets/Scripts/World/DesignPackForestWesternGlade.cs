using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.World
{
    /// <summary>Stonework and seasonal growth along the existing west clearing and waterfall path.</summary>
    [DisallowMultipleComponent]
    internal sealed class DesignPackForestWesternGlade : MonoBehaviour
    {
        private const string HostName = "Western glade terrace and overlook";
        private const string Art = "MapDesignAdditions/";
        private readonly List<Object> owned = new List<Object>();
        private Material spriteLit;
        private GameObject regrowth;

        internal static void Attach(Transform mapRoot, Material spriteLit)
        {
            if (mapRoot.Find(HostName) != null) return;
            var host = new GameObject(HostName);
            host.transform.SetParent(mapRoot, false);
            var clearing = host.AddComponent<DesignPackForestWesternGlade>();
            clearing.spriteLit = spriteLit;
            clearing.Build(mapRoot);
        }

        private void Build(Transform mapRoot)
        {
            var contacts = new DesignPackSurfaceMesh();
            BuildClearing(contacts);
            BuildLookout(mapRoot, contacts);
            DrawContactShadows(contacts);
            BuildRegrowth();
        }

        private void BuildClearing(DesignPackSurfaceMesh contacts)
        {
            // The back of the low terrace meets the existing seed keeper's cache at (14.4, 45.5).
            var terrace = DesignPackWorldBuilder.PlaceArt(transform, "Seed keeper's mossy terrace", Art + "CampHutStoneStairV1",
                new Rect(12.72f, 43.83f, 3.30f, 1.70f), spriteLit, -29926);
            terrace.color = new Color(.86f, .90f, .80f);
            contacts.Disc(new Vector2(14.32f, 44.14f), new Vector2(2.24f, .92f), new Color(.21f, .25f, .14f, .45f));

            Prop(transform, "Rubble at the nursery steps", "Environment/RockSmall", new Vector2(12.62f, 43.98f), .72f);
            Prop(transform, "Mossy nursery rock", "Environment/RockLarge", new Vector2(16.25f, 46.40f), 1.16f);
            Prop(transform, "Lilac flowers near the nursery rock", "Environment/BushPink", new Vector2(15.63f, 46.53f), .82f);
            Prop(transform, "Leaf litter on the west turn", Art + "ForestShrub", new Vector2(10.8f, 42.6f), 1.16f);
            Prop(transform, "White bloom on the clearing margin", "Environment/FlowerWhite", new Vector2(18.55f, 41.75f), .74f);
        }

        private void BuildLookout(Transform mapRoot, DesignPackSurfaceMesh contacts)
        {
            var composition = mapRoot.GetComponentInChildren<DesignPackForestComposition>();
            var platform = composition?.transform.Find("Round stone waterfall overlook")?.GetComponent<SpriteRenderer>();
            // The steps reach the terrace, while the terrace's existing rim covers their last treads.
            if (platform != null) platform.sortingOrder = -29888;

            var breast = DesignPackWorldBuilder.PlaceArt(transform, "Slate supporting the overlook's east rim", Art + "CoastalSlateFaceV1",
                new Rect(23.84f, 54.10f, 3.08f, 1.27f), spriteLit, -29926);
            breast.color = new Color(.78f, .86f, .94f);
            contacts.Disc(new Vector2(25.28f, 54.18f), new Vector2(1.72f, .69f), new Color(.12f, .21f, .24f, .49f));
            contacts.Disc(new Vector2(27.72f, 55.53f), new Vector2(.82f, .51f), new Color(.11f, .22f, .22f, .34f));

            Prop(transform, "Loose stone below the overlook", "Environment/RockSmall", new Vector2(27.6f, 55.46f), .76f);
            Prop(transform, "Moist shelf ground cover", Art + "ForestShrub", new Vector2(28.1f, 56.34f), 1.08f);
            Prop(transform, "Moss on the lower trail shoulder", "Environment/RockSmall", new Vector2(19.85f, 47.02f), .73f);
            Prop(transform, "White flower on the lower trail shoulder", "Environment/FlowerWhite", new Vector2(20.1f, 47.32f), .58f);
        }

        private void BuildRegrowth()
        {
            regrowth = new GameObject("West glade in bloom after the Forest Seal");
            regrowth.transform.SetParent(transform, false);
            var plants = regrowth.transform;
            // Low growth on the edges leaves the record, cache, spores and middle of each approach visible.
            Prop(plants, "Nursery gold bloom", Art + "ForestGlowFlowers", new Vector2(13.02f, 44.51f), .95f);
            Prop(plants, "New nursery flower bed", "Environment/BushPink", new Vector2(15.85f, 45.69f), 1.15f);
            Prop(plants, "New leaves below the nursery trees", Art + "ForestShrub", new Vector2(13.23f, 46.42f), 1.08f);
            Prop(plants, "Flowers beside the clearing record", "Environment/FlowerWhite", new Vector2(17.17f, 43.64f), .84f);
            Prop(plants, "Gold flowers on the clearing margin", Art + "ForestGlowFlowers", new Vector2(18.98f, 42.18f), .96f);
            Prop(plants, "Violet bloom above the spray", "Environment/BushPink", new Vector2(22.12f, 59.37f), .96f);
            Prop(plants, "Gold bloom on the outer rim", Art + "ForestGlowFlowers", new Vector2(26.38f, 59.66f), .86f);
            Prop(plants, "White bloom on the slate shoulder", "Environment/FlowerWhite", new Vector2(27.36f, 56.32f), .80f);
            Prop(plants, "Leaves below the plunge pool", Art + "ForestGlowFlowers", new Vector2(21.10f, 47.40f), .76f);
            DesignPackLighthouseScene.PointLight(plants, "Warm light in the recovered nursery", new Vector2(15.88f, 44.88f),
                new Color(.84f, 1f, .68f), 3.65f, .18f);
            ApplyForestRecovery(false);
        }

        private void Prop(Transform parent, string name, string asset, Vector2 foot, float height)
        {
            if (DesignPackForestGeometry.Water(foot)) return;
            var sprite = Resources.Load<Sprite>("Art/" + asset);
            DesignPackWorldBuilder.Prop(parent, name, sprite, foot, height, spriteLit);
        }

        private void DrawContactShadows(DesignPackSurfaceMesh surface)
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            if (shader == null) return;
            var material = new Material(shader) { name = "West glade soft contact shadows" };
            material.SetFloat("_Mode", 13f);
            var mesh = surface.Create(material.name);
            owned.Add(material);
            owned.Add(mesh);
            var host = new GameObject(material.name, typeof(MeshFilter), typeof(MeshRenderer));
            host.transform.SetParent(transform, false);
            host.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = host.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = -30955;
        }

        internal void ApplyForestRecovery(bool restored)
        {
            if (regrowth != null) regrowth.SetActive(restored);
        }

        private void OnDestroy()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
        }
    }
}
