using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace MistIsle.World
{
    internal sealed class DesignPackTidewindRiverCourt : MonoBehaviour
    {
        private const string GroupName = "Tidewind east-bank approach";
        private const int ContactOrder = -31874;
        private const int SlateOrder = -31868;
        private const int StepOrder = -29903;
        private static readonly Rect LookoutRisers = new Rect(59.02f, 36.28f, 3.96f, 2.03f);
        private static readonly WorldWaypoint EastBank = DesignPackWaypoints.Find("east-bridge");
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private Tilemap water;
        private Tilemap collision;
        private Material spriteLit;

        internal static void Attach(Transform mapRoot, Material spriteLit)
        {
            if (mapRoot.Find(GroupName) != null) return;
            var host = new GameObject(GroupName);
            host.transform.SetParent(mapRoot, false);
            host.AddComponent<DesignPackTidewindRiverCourt>().Build(mapRoot, spriteLit);
        }

        private void Build(Transform mapRoot, Material material)
        {
            water = mapRoot.Find("Water").GetComponent<Tilemap>();
            collision = mapRoot.Find("Collision").GetComponent<Tilemap>();
            spriteLit = material;
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");

            var groundContact = new DesignPackSurfaceMesh();
            if (BackedByShelf(47, 51, 32))
            {
                BuildRetainingFace(shader);
                groundContact.Disc(new Vector2(48.95f, 31.82f), new Vector2(2.57f, .67f),
                    new Color(.16f, .19f, .16f, .48f));
                BuildShelfPlanting(groundContact);
            }

            if (IsDryWalkable(LookoutRisers))
            {
                var steps = new DesignPackSurfaceMesh();
                steps.Rect(LookoutRisers, Color.white);
                Draw("Lower slate flight into the lookout steps", steps, shader, 14,
                    "MapDesignAdditions/CampHutStoneStairV1", StepOrder);
                groundContact.Disc(new Vector2(61f, 36.49f), new Vector2(2.1f, .66f),
                    new Color(.17f, .16f, .13f, .39f));
                Plant("West stair wildflowers", "Environment/FlowerBlue", new Vector2(58.69f, 37.89f), .67f);
                Plant("East stair wildflowers", "Environment/FlowerWhite", new Vector2(63.31f, 37.1f), .57f);
                Plant("East stair stones", "Environment/RockSmall", new Vector2(63.67f, 37.67f), .62f);
            }

            if (!groundContact.IsEmpty)
                Draw("Slate and rock contact shadows", groundContact, shader, 13, null, ContactOrder);
        }

        private bool BackedByShelf(int left, int right, int south)
        {
            for (int x = left; x < right; x++)
            {
                var foot = new Vector2(x + .5f, south + .5f);
                if (HasTile(water, foot) || !HasTile(collision, foot)) return false;
            }

            return true;
        }

        private bool IsDryWalkable(Rect rect)
        {
            if (!ClearsWaypoint(rect)) return false;
            for (int y = Mathf.FloorToInt(rect.yMin); y < Mathf.CeilToInt(rect.yMax); y++)
            {
                for (int x = Mathf.FloorToInt(rect.xMin); x < Mathf.CeilToInt(rect.xMax); x++)
                {
                    var cellCentre = new Vector2(x + .5f, y + .5f);
                    if (HasTile(water, cellCentre) || HasTile(collision, cellCentre)) return false;
                }
            }

            return true;
        }

        private void BuildRetainingFace(Shader shader)
        {
            // The toe broadens a little beyond the existing solid shelf and the crest tapers into it.
            Vector2[] toe =
            {
                new Vector2(46.63f, 31.68f), new Vector2(47.42f, 31.49f), new Vector2(48.48f, 31.43f),
                new Vector2(49.64f, 31.48f), new Vector2(50.52f, 31.56f), new Vector2(51.36f, 31.85f)
            };
            Vector2[] crest =
            {
                new Vector2(46.92f, 32.28f), new Vector2(47.5f, 33.99f), new Vector2(48.49f, 34.33f),
                new Vector2(49.57f, 34.42f), new Vector2(50.51f, 34f), new Vector2(51.06f, 32.62f)
            };
            var face = new DesignPackSurfaceMesh();
            var slate = new Color(.88f, .93f, .97f);
            for (int i = 0; i < toe.Length - 1; i++)
                face.Quad(toe[i], toe[i + 1], crest[i + 1], crest[i], slate);
            Draw("East-bank slate retaining face", face, shader, 6, "MapDesignAdditions/CoastalSlateFaceV1", SlateOrder);
        }

        private void BuildShelfPlanting(DesignPackSurfaceMesh groundContact)
        {
            Plant("West slate shoulder", "Environment/RockLarge", new Vector2(47.3f, 32.05f), 1.06f);
            Plant("East slate shoulder", "Environment/RockLarge", new Vector2(50.84f, 31.86f), 1.24f);
            Plant("East shoulder loose stone", "Environment/RockSmall", new Vector2(51.7f, 31.73f), .59f);
            Plant("Slate ledge low scrub", "MapDesignAdditions/ForestShrub", new Vector2(49.32f, 33.68f), 1.14f);
            Plant("Slate ledge blue flowers", "Environment/FlowerBlue", new Vector2(48.14f, 33.68f), .73f);
            Plant("Slate ledge white flowers", "Environment/FlowerWhite", new Vector2(50.32f, 33.76f), .58f);
            Plant("Lower slate blue flowers", "Environment/FlowerBlue", new Vector2(48.07f, 31.64f), .55f);
            Plant("Lower slate white flowers", "Environment/FlowerWhite", new Vector2(51.34f, 32f), .62f);
            Plant("Trail bank blue flowers", "Environment/FlowerBlue", new Vector2(52.38f, 29.98f), .53f);
            Plant("Trail bank white flowers", "Environment/FlowerWhite", new Vector2(53.12f, 30.16f), .51f);
            groundContact.Disc(new Vector2(51.34f, 31.83f), new Vector2(1.09f, .43f),
                new Color(.16f, .19f, .15f, .35f));
        }

        private bool HasTile(Tilemap map, Vector2 point)
            => map.HasTile(map.WorldToCell(transform.TransformPoint(point)));

        private static bool ClearsWaypoint(Rect rect)
        {
            const float clearance = 2.3f;
            Vector2 Closest(Vector2 point) => new Vector2(Mathf.Clamp(point.x, rect.xMin, rect.xMax),
                Mathf.Clamp(point.y, rect.yMin, rect.yMax));
            return (Closest(EastBank.LocalPosition) - EastBank.LocalPosition).sqrMagnitude >= clearance * clearance
                && (Closest(EastBank.LocalArrival) - EastBank.LocalArrival).sqrMagnitude >= clearance * clearance;
        }

        private void Plant(string name, string art, Vector2 foot, float height)
        {
            var sprite = Resources.Load<Sprite>("Art/" + art);
            if (sprite == null) throw new InvalidOperationException("Missing Tidewind trail art: " + art);
            float halfWidth = height * sprite.bounds.size.x / sprite.bounds.size.y * .5f;
            var bounds = new Rect(foot.x - halfWidth, foot.y, halfWidth * 2f, height);
            if (!ClearsWaypoint(bounds) || HasTile(water, foot)) return;
            DesignPackWorldBuilder.Prop(transform, name, sprite, foot, height, spriteLit);
        }

        private void Draw(string name, DesignPackSurfaceMesh surface, Shader shader, int mode, string art, int order)
        {
            var material = new Material(shader) { name = name };
            material.SetFloat("_Mode", mode);
            if (art != null)
            {
                var texture = Resources.Load<Texture2D>("Art/" + art);
                if (texture == null) throw new InvalidOperationException("Missing Tidewind surface art: " + art);
                material.SetTexture("_Stone", texture);
            }
            var mesh = surface.Create(name);
            owned.Add(material);
            owned.Add(mesh);
            var child = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(transform, false);
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = child.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
        }

        private void OnDestroy()
        {
            foreach (var item in owned)
                if (Application.isPlaying) Destroy(item);
                else DestroyImmediate(item);
        }
    }
}
