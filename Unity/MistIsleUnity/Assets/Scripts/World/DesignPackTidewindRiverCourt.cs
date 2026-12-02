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
        private static readonly Rect LookoutRisers = new Rect(59.34f, 36.36f, 3.32f, 2.20f);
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
                groundContact.Disc(new Vector2(48.95f, 31.82f), new Vector2(2.57f, .67f),
                    new Color(.16f, .19f, .16f, .48f));
                BuildShelfPlanting(groundContact);
            }

            if (IsDryWalkable(LookoutRisers))
            {
                BuildLookoutSteps();
                DesignPackWorldBuilder.Edge(collision.transform, "Foundation-Lookout west lower stair cheek",
                    new Vector2(59.48f, 36.52f), new Vector2(59.62f, 37.35f), DesignPackTidewindGeometry.LookoutWestStairJoin);
                DesignPackWorldBuilder.Edge(collision.transform, "Foundation-Lookout east lower stair cheek",
                    new Vector2(62.53f, 36.52f), new Vector2(62.40f, 37.35f), DesignPackTidewindGeometry.LookoutEastStairJoin);
                groundContact.Disc(new Vector2(61f, 36.49f), new Vector2(2.1f, .66f),
                    new Color(.17f, .16f, .13f, .39f));
                Plant("West stair wildflowers", "Environment/FlowerBlue", new Vector2(58.69f, 37.89f), .67f);
                Plant("East stair wildflowers", "Environment/FlowerWhite", new Vector2(63.31f, 37.1f), .57f);
                Plant("East stair stones", "Environment/RockSmall", new Vector2(63.67f, 37.67f), .62f);
            }

            BuildLeewardPocket(shader, groundContact);

            if (!groundContact.IsEmpty)
                Draw("Slate and rock contact shadows", groundContact, shader, 13, null, ContactOrder);
        }

        private void BuildLookoutSteps()
        {
            var deck = Resources.Load<Sprite>("Art/MapDesignAdditions/TidewindLookoutDeckV1");
            if (deck == null) throw new InvalidOperationException("Missing Tidewind lookout deck art.");
            Rect image = deck.rect;
            // The bottom three stone courses and cheeks of the original 1108×963 deck.
            var masonry = new Rect(image.x + image.width * (337f / 1108f), image.y,
                image.width * (429f / 1108f), image.height * (196f / 963f));
            var extension = Sprite.Create(deck.texture, masonry, new Vector2(.5f, 0f), deck.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            extension.name = "Tidewind lookout stone courses";
            owned.Add(extension);
            var steps = DesignPackWorldBuilder.Prop(transform, "Lower flight of the lookout stone stairs", extension,
                new Vector2(LookoutRisers.center.x, LookoutRisers.yMin), LookoutRisers.height, spriteLit);
            Vector3 scale = steps.transform.localScale;
            scale.x = LookoutRisers.width / extension.bounds.size.x;
            steps.transform.localScale = scale;
            // The lookout's original bottom tread covers the top of this extension.
            steps.GetComponent<SpriteRenderer>().sortingOrder = StepOrder;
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

        private void BuildLeewardPocket(Shader shader, DesignPackSurfaceMesh groundContact)
        {
            if (!BackedByShelf(59, 66, 23)) return;

            // Frame the existing lower trail between the shelter on the west and the dew meadow on the south.
            var face = new DesignPackSurfaceMesh();
            face.Rect(new Rect(58.7f, 22.38f, 7.72f, 2.87f), Color.white);
            Draw("Leeward meadow bluff", face, shader, 14, "MapDesignAdditions/CoastalSlateFaceV1", SlateOrder);
            groundContact.Disc(new Vector2(62.42f, 22.64f), new Vector2(4.03f, .91f),
                new Color(.15f, .18f, .14f, .5f));
            groundContact.Disc(new Vector2(58.58f, 21.58f), new Vector2(1.14f, .51f),
                new Color(.16f, .17f, .13f, .36f));

            Plant("Fallen slate at the western shoulder", "Environment/RockLarge", new Vector2(59.46f, 22.34f), 1.08f);
            Plant("Fallen slate at the eastern shoulder", "Environment/RockLarge", new Vector2(65.78f, 22.35f), 1.18f);
            Plant("Crest flowers above the shelter", "Environment/BushPink", new Vector2(60.42f, 24.28f), .89f);
            Plant("Crest scrub above the steep face", "MapDesignAdditions/ForestShrub", new Vector2(63.54f, 24.05f), 1.26f);
            Plant("Pale flowers in a slate crevice", "Environment/FlowerWhite", new Vector2(64.52f, 24.1f), .57f);
            Plant("Crest flowers where the slope falls away", "Environment/BushPink", new Vector2(65.22f, 23.66f), .72f);
            Plant("Boulders beside the leeward trail", "Environment/RockSmall", new Vector2(60.23f, 21.7f), .52f);
            Plant("Leeward blue flowers at the bluff's foot", "Environment/FlowerBlue", new Vector2(61.08f, 21.79f), .76f);
            Plant("Leeward white flowers at the bluff's foot", "Environment/FlowerWhite", new Vector2(62.19f, 21.45f), .54f);
            Plant("Leeward shrub under the eastern shoulder", "MapDesignAdditions/ForestShrub", new Vector2(64.78f, 21.47f), .96f);
            Plant("Low blooms behind the treasure route", "Environment/BushPink", new Vector2(66.12f, 20.56f), .66f);

            Plant("Loose slate at the meadow turn", "Environment/RockSmall", new Vector2(60.48f, 17.56f), .54f);
            Plant("White flowers leading off the main track", "Environment/FlowerWhite", new Vector2(60.91f, 16.94f), .62f);
            Plant("Low flowers on the opposite meadow edge", "Environment/BushPink", new Vector2(64.15f, 17.23f), .76f);
            Plant("Low slate on the south meadow boundary", "Environment/RockSmall", new Vector2(63.56f, 15.36f), .63f);
            Plant("White flowers below the dew pocket", "Environment/FlowerWhite", new Vector2(62.62f, 15.13f), .54f);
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
