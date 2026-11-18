using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The crystal wing's reading aisles and elevated index gallery.</summary>
    internal static class DesignPackArchiveInterior
    {
        internal static readonly Vector2 RecordPosition = new Vector2(15f, 16.72f);
        internal static readonly Vector2 GatherPosition = new Vector2(24.08f, 16.85f);

        private const string Additions = "MapDesignAdditions/";
        private const string Column = Additions + "IslandStoneColumnV1";
        private const string Crystal = Additions + "CrystalClusterV1";
        private const string ArchiveArt = Additions + "CrystalArchiveFacadeV1";
        private static readonly Color TerraceStone = new Color(.74f, .70f, .80f);
        private static readonly Color TerraceReturn = new Color(.59f, .55f, .67f);
        private static readonly Color TerraceCoping = new Color(.84f, .80f, .87f);

        internal static void Build(DesignPackRuinsInterior room)
        {
            BuildTerrace(room);
            FurnishGalleries(room);
            BuildIndex(room);
        }

        private static void BuildTerrace(DesignPackRuinsInterior room)
        {
            room.Floor("Archive arrival flagstones", new Rect(13.28f, 2.35f, 3.44f, 11.58f), 1);
            room.Floor("Archive transverse aisle", new Rect(2.65f, 5.28f, 24.7f, 2.4f), 1);
            room.Floor("Warm limestone reading court", new Rect(3f, 7.68f, 9.9f, 5.83f), 3);
            room.Floor("Instrument gallery paving", new Rect(17.12f, 7.68f, 9.92f, 5.83f), 2);
            room.Floor("Raised crystal index floor", new Rect(2.6f, 14.16f, 24.8f, 7.37f), 2);
            room.Floor("Raised aisle from west stair", new Rect(7.52f, 14.16f, 2.75f, 5.93f), 1);
            room.Floor("Raised aisle from east stair", new Rect(19.87f, 14.16f, 2.76f, 5.93f), 1);

            BuildRetainingFace(room, "West bookcase terrace face", new Rect(2.14f, 13.58f, 5.18f, .55f));
            BuildRetainingFace(room, "Center crystal terrace face", new Rect(10.45f, 13.58f, 9.26f, .55f));
            BuildRetainingFace(room, "East instrument terrace face", new Rect(22.78f, 13.58f, 5.08f, .55f));

            foreach (float stair in new[] { 8.9f, 21.25f })
            {
                var approach = new Rect(stair - 1.42f, 12.7f, 2.84f, 1.68f);
                room.Stairs("Archive walkable stone stair", approach, 1);
                room.Box("Archive stair west cheek", new Vector2(approach.xMin + .20f, 13.27f), new Vector2(.34f, .66f));
                room.Box("Archive stair east cheek", new Vector2(approach.xMax - .20f, 13.27f), new Vector2(.34f, .66f));
            }
        }

        private static void BuildRetainingFace(DesignPackRuinsInterior room, string name, Rect wall)
        {
            room.Box(name, wall.center, wall.size);
            room.SurfaceShade(name + " reflected at the foot of the terrace",
                new Vector2(wall.center.x, wall.yMin - .54f), new Vector2(wall.width * .58f, .45f),
                new Color(.25f, .20f, .32f, .27f), -31733);
            room.Masonry(name + " ashlar courses",
                new Rect(wall.xMin, wall.yMin - .50f, wall.width, .83f), TerraceStone, -31732);
            room.Masonry(name + " recessed lower course",
                new Rect(wall.xMin, wall.yMin - .50f, wall.width, .18f), TerraceReturn, -31731);
            room.Masonry(name + " continuous dressed coping",
                new Rect(wall.xMin, wall.yMax - .24f, wall.width, .24f), TerraceCoping, -31730);
        }

        private static void FurnishGalleries(DesignPackRuinsInterior room)
        {
            var facade = Resources.Load<Sprite>("Art/" + ArchiveArt);
            if (facade == null) throw new System.InvalidOperationException("Missing authored crystal archive art.");
            var caseMaterial = new Material(Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry"))
                { name = "Lit cutout of the original wooden bookcase" };
            caseMaterial.SetTexture("_Stone", facade.texture);
            caseMaterial.SetFloat("_Mode", 14);
            room.Own(caseMaterial);
            var freestandingShelves = new[]
            {
                Shelf(room, facade, "West aisle shelf face", new Rect(303f, 193f, 257f, 369f)),
                Shelf(room, facade, "East aisle shelf face", new Rect(1235f, 191f, 260f, 372f))
            };
            var bayReturn = Cutout(room, facade, "Dressed stone return from the archive facade", new[]
            {
                (245f,249f,312f), (275f,253f,312f), (308f,265f,308f), (482f,265f,307f),
                (508f,259f,309f), (534f,249f,314f), (578f,247f,315f)
            });
            var recessedShelves = RecessedShelves(room, facade);
            (Vector2 foot, float height, int shelf)[] cases =
            {
                (new Vector2(5.45f, 11.53f), 3.13f, 1), (new Vector2(11.88f, 11.53f), 2.90f, 0),
                (new Vector2(25.42f, 11.73f), 2.57f, 0)
            };

            BuildLibraryWall(room, caseMaterial, recessedShelves);
            foreach (var entry in cases)
            {
                float height = entry.height + .38f;
                var shelf = recessedShelves[entry.shelf];
                float halfWidth = shelf.bounds.size.x * height * .5f;
                BuildTerraceBookcase(room, entry.foot, halfWidth);
                room.CutoutProp("Archive arched bookcase", shelf, caseMaterial, entry.foot, height,
                    new Vector2(entry.height * .66f, .65f));
            }
            BuildAisleBay(room, "West lending shelves", caseMaterial, bayReturn,
                (new Vector2(5.2f, 8.45f), 2.95f, freestandingShelves[0]),
                (new Vector2(7.55f, 8.45f), 2.62f, freestandingShelves[1]));
            BuildAisleBay(room, "East specimen shelves", caseMaterial, bayReturn,
                (new Vector2(22.6f, 8.35f), 2.75f, freestandingShelves[0]),
                (new Vector2(24.95f, 8.35f), 2.63f, freestandingShelves[1]));

            foreach (var foot in new[] { new Vector2(4f, 5.5f), new Vector2(12.85f, 5.76f),
                new Vector2(17.2f, 5.76f), new Vector2(26f, 5.5f), new Vector2(3.67f, 17.35f),
                new Vector2(26.34f, 17.35f), new Vector2(12.25f, 19.04f), new Vector2(17.75f, 19.04f) })
            {
                float height = foot.y > 15f ? 4.94f : 4.92f;
                room.Prop("Archive — load-bearing gallery pier", Column, foot, height,
                    new Vector2(.78f, .53f));
            }

            var readingDesk = new Vector2(6.72f, 6.42f);
            room.Prop("Archive — conservation workbench", Additions + "TravelerHutDeskV1", readingDesk, 1.92f,
                new Vector2(1.8f, .68f));
            room.ArchiveLabel(DesignPackRuinsInterior.ReadingLedger, "西廊借阅簿", readingDesk + Vector2.down * .48f);
            room.Prop("Archive — mapping crates", "Environment/Crate", new Vector2(3.67f, 8.0f), .92f, new Vector2(.70f, .44f));
            room.Prop("Archive — survey lamp", "Environment/Lantern", new Vector2(11.34f, 5.91f), 1.32f);
            room.Prop("Archive — relay crystal in the instrument gallery", Crystal, new Vector2(18.06f, 11.28f), 2.32f,
                new Vector2(1.54f, .87f));
            room.Prop("Archive — sealed specimen crate", "Environment/Crate", new Vector2(26.1f, 6.89f), .9f, new Vector2(.66f, .42f));
            room.ArchiveLabel(DesignPackRuinsInterior.SpecimenLabel, "东廊晶样标签", new Vector2(24.93f, 7.25f));
            room.Prop("Archive — accession crate", "Environment/Crate", new Vector2(5.25f, 4.03f), .76f, new Vector2(.63f, .42f));
            room.Prop("Archive — preservation barrel", "Environment/Barrel", new Vector2(4.36f, 3.91f), 1.04f, new Vector2(.68f, .48f));

            room.Lamp("Reading aisle reflected lamplight", new Vector2(6.8f, 8.77f), new Color(.98f,.92f,.85f), 6.4f, .18f);
            room.Lamp("Arrival aisle lamplight", new Vector2(11.36f, 6.78f), new Color(1f,.85f,.70f), 5.9f, .28f);
            room.Lamp("Instrument gallery reflected light", new Vector2(20.52f, 10.71f), new Color(.87f,.81f,1f), 7.2f, .25f);
        }

        private static void BuildTerraceBookcase(DesignPackRuinsInterior room, Vector2 foot, float halfWidth)
        {
            const float copingTop = 14.13f;
            float shoulder = halfWidth + .19f;
            room.SurfaceShade("Soft return behind the inset terrace shelf",
                new Vector2(foot.x + .05f, copingTop - .23f), new Vector2(shoulder * 1.2f, 1.18f),
                new Color(.28f, .23f, .37f, .30f), -30758);
            room.Masonry("Inset shelf buttress joined to the terrace",
                new Rect(foot.x - shoulder, foot.y - .04f, shoulder * 2f, copingTop - foot.y - .05f),
                TerraceStone, -30757);
            room.Masonry("Shadowed right return of the shelf buttress",
                new Rect(foot.x + halfWidth - .05f, foot.y + .04f, .24f, copingTop - foot.y - .13f),
                TerraceReturn, -30756);
            room.Masonry("Dressed left return of the shelf buttress",
                new Rect(foot.x - shoulder, foot.y + .04f, .18f, copingTop - foot.y - .13f),
                TerraceCoping, -30756);
            room.Masonry("Shelf buttress coping stone fitted to the terrace",
                new Rect(foot.x - shoulder, copingTop - .24f, shoulder * 2f, .15f),
                TerraceCoping, -30755);
            BuildBookcaseFoot(room, foot, shoulder + .05f);
        }

        private static void BuildAisleBay(DesignPackRuinsInterior room, string name, Material material, Mesh stoneReturn,
            (Vector2 foot, float height, Mesh face) left, (Vector2 foot, float height, Mesh face) right)
        {
            const float archAllowance = .38f;
            const float collisionDepth = .65f;
            float ground = left.foot.y;
            float beam = ground + Mathf.Min(left.height, right.height) * .71f;
            float west = left.foot.x - left.face.bounds.size.x * (left.height + archAllowance) * .5f - .16f;
            float east = right.foot.x + right.face.bounds.size.x * (right.height + archAllowance) * .5f + .16f;
            float span = east - west;
            float pierX = (left.foot.x + right.foot.x) * .5f;

            room.Masonry(name + " continuous stone front",
                new Rect(west, ground + .06f, span, beam - ground + .12f), TerraceReturn, -30758);
            room.Masonry(name + " capstone depth behind the display",
                new Rect(west + .04f, beam - .06f, span - .08f, .42f), TerraceStone, -30757);
            room.Masonry(name + " worn top edge of the capstone",
                new Rect(west + .10f, beam + .28f, span - .20f, .14f), TerraceCoping, -30756);
            BuildBookcaseFoot(room, new Vector2((west + east) * .5f, ground), span * .5f + .08f);

            // Use the same dressed stone from the archive facade for the three visible supports.
            float returnHeight = beam - ground + .31f;
            foreach (float x in new[] { west + .20f, pierX, east - .20f })
                room.CutoutProp(name + " dressed stone pier", stoneReturn, material,
                    new Vector2(x, ground + .015f), returnHeight, Vector2.zero);

            PlaceFace(left);
            PlaceFace(right);
            room.Box(name + " central pier", new Vector2(pierX, ground + collisionDepth * .44f),
                new Vector2(.4f, collisionDepth));

            void PlaceFace((Vector2 foot, float height, Mesh face) shelf)
            {
                room.CutoutProp("Archive arched bookcase", shelf.face, material, shelf.foot,
                    shelf.height + archAllowance, Vector2.zero);
                room.Box("Archive arched bookcase", shelf.foot + Vector2.up * (collisionDepth * .44f),
                    new Vector2(shelf.height * .66f, collisionDepth));
            }
        }

        private static void BuildBookcaseFoot(DesignPackRuinsInterior room, Vector2 foot, float halfWidth)
        {
            room.SurfaceShade("Bookcase weight on the aisle paving", foot + new Vector2(.10f, -.12f),
                new Vector2(halfWidth * 1.12f, .29f), new Color(.29f, .24f, .37f, .32f), -30754);
            room.Masonry("Dressed stone foot beneath the reading-aisle bookcase",
                new Rect(foot.x - halfWidth, foot.y - .14f, halfWidth * 2f, .24f), TerraceReturn, -30753);
            room.Masonry("Bookcase plinth bevel",
                new Rect(foot.x - halfWidth + .04f, foot.y + .01f, halfWidth * 2f - .08f, .13f),
                TerraceCoping, -30752);
        }

        private static void BuildLibraryWall(DesignPackRuinsInterior room, Material caseMaterial, Mesh[] recessedShelves)
        {
            var ashlar = new Color(.82f,.79f,.88f);
            var inset = new Color(.65f,.61f,.72f);
            var highlight = new Color(.93f,.86f,.90f);

            room.Masonry("Continuous violet-gray ashlar behind the library bays",
                new Rect(1.95f,18.65f,26.1f,5.35f), ashlar, -30765);
            room.SurfaceShade("Soft contact between the library wall and raised aisle",
                new Vector2(15f,18.66f), new Vector2(13.4f,.79f), new Color(.16f,.13f,.23f,.56f), -30764);
            room.Masonry("Recessed stone face below the continuous sill",
                new Rect(1.95f,18.66f,26.1f,.28f), inset, -30763);
            room.Masonry("Dressed stone top of the continuous sill",
                new Rect(1.95f,18.94f,26.1f,.19f), ashlar, -30762);
            room.Masonry("Deep stone below the library cornice",
                new Rect(1.95f,23.39f,26.1f,.28f), inset, -30761);
            room.Masonry("Upper stone cornice across the side walls",
                new Rect(1.7f,23.67f,26.6f,.33f), ashlar, -30760);
            room.Masonry("Light on the top edge of the cornice",
                new Rect(1.7f,23.84f,26.6f,.1f), highlight, -30759);

            foreach (float x in new[] { 2.56f, 7.77f, 12.06f, 17.96f, 22.26f, 27.44f })
            {
                room.Masonry("Masonry return between the library bays",
                    new Rect(x - .38f,19.1f,.76f,4.31f), inset, -30761);
                room.Masonry("Dressed stone on the return",
                    new Rect(x - .34f,19.12f,.41f,4.25f), ashlar, -30760);
            }

            (float x, float collisionWidth, int shelf)[] bays =
            {
                (5.28f, 3.5f * .66f, 1), (10.26f, 3.55f * .66f, 0),
                (19.77f, 3.55f * .66f, 1), (24.75f, 3.5f * .66f, 0)
            };
            foreach (var bay in bays)
            {
                var foot = new Vector2(bay.x,18.86f);
                room.SurfaceShade("Soft shadow where the recessed masonry meets the wall",
                    foot + new Vector2(.09f,2.42f), new Vector2(2.48f,2.61f),
                    new Color(.13f,.1f,.20f,.59f), -30758);
                room.CutoutProp("Archive arched bookcase", recessedShelves[bay.shelf], caseMaterial, foot, 4.82f,
                    new Vector2(bay.collisionWidth,.65f));
            }

            room.Lamp("Warm reflected light on the western shelves and masonry",
                new Vector2(7.69f,19.57f), new Color(1f,.88f,.75f), 7.3f, .23f);
            room.Lamp("Warm reflected light on the eastern shelves and masonry",
                new Vector2(22.33f,19.57f), new Color(1f,.89f,.77f), 7.3f, .22f);
        }

        private static Mesh[] RecessedShelves(DesignPackRuinsInterior room, Sprite facade)
        {
            // Keep the hand-painted arch, jambs, wood and sill together as a single cutout.
            return new[]
            {
                Cutout(room, facade, "Recessed west shelf and fitted masonry", new[]
                {
                    (74f,351f,570f), (106f,307f,586f), (150f,268f,600f), (200f,249f,610f),
                    (242f,244f,614f), (290f,246f,612f), (487f,246f,612f), (588f,244f,616f)
                }),
                Cutout(room, facade, "Recessed east shelf and fitted masonry", new[]
                {
                    (74f,1229f,1464f), (108f,1213f,1495f), (148f,1201f,1516f), (203f,1189f,1538f),
                    (243f,1171f,1548f), (290f,1174f,1546f), (490f,1174f,1549f), (588f,1174f,1552f)
                })
            };
        }

        private static Mesh Shelf(DesignPackRuinsInterior room, Sprite facade, string label, Rect fromTop)
        {
            var curve = new (float down, float halfWidth)[]
            {
                (0f,.19f), (.033f,.275f), (.068f,.35f), (.112f,.403f), (.164f,.448f),
                (.227f,.468f), (.295f,.469f), (.947f,.46f), (.99f,.445f), (1f,.424f)
            };
            var rows = new (float down, float left, float right)[curve.Length];
            for (int row = 0; row < curve.Length; row++)
            {
                float halfWidth = fromTop.width * curve[row].halfWidth;
                rows[row] = (fromTop.yMin + curve[row].down * fromTop.height,
                    fromTop.center.x - halfWidth, fromTop.center.x + halfWidth);
            }
            return Cutout(room, facade, label, rows);
        }

        private static Mesh Cutout(DesignPackRuinsInterior room, Sprite facade, string label,
            (float down, float left, float right)[] rows)
        {
            float top = rows[0].down, bottom = rows[rows.Length - 1].down;
            float height = bottom - top;
            float center = (rows[rows.Length - 1].left + rows[rows.Length - 1].right) * .5f;
            var vertices = new Vector3[rows.Length * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(rows.Length - 1) * 6];
            Rect atlas = facade.rect;
            for (int row = 0; row < rows.Length; row++)
            {
                var (down, left, right) = rows[row];
                int vertex = row * 2;
                float y = (bottom - down) / height;
                vertices[vertex] = new Vector3((left - center) / height, y);
                vertices[vertex + 1] = new Vector3((right - center) / height, y);
                float atlasY = (atlas.yMax - down) / facade.texture.height;
                uv[vertex] = new Vector2((atlas.xMin + left) / facade.texture.width, atlasY);
                uv[vertex + 1] = new Vector2((atlas.xMin + right) / facade.texture.width, atlasY);
                if (row == rows.Length - 1) continue;
                int triangle = row * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 1;
                triangles[triangle + 2] = vertex + 3;
                triangles[triangle + 3] = vertex;
                triangles[triangle + 4] = vertex + 3;
                triangles[triangle + 5] = vertex + 2;
            }
            var mesh = new Mesh { name = label, vertices = vertices, uv = uv, triangles = triangles };
            room.Own(mesh);
            return mesh;
        }

        private static void BuildIndex(DesignPackRuinsInterior room)
        {
            room.Inlay("Cut-stone compass in the index gallery", new Rect(11.66f, 15.22f, 6.68f, 4.87f), 2);

            room.Prop("Archive — historical index desk", Additions + "TravelerHutDeskV1",
                new Vector2(15f, 17.24f), 2.02f, new Vector2(1.97f, .69f));
            room.Record("M03_INDEX_RECORD", RecordPosition);

            room.Prop("Archive — central relay crystal", Crystal, new Vector2(15f, 19.27f), 3.38f, new Vector2(2.35f, .81f));
            room.Prop("Archive — small western relay", Crystal, new Vector2(12.76f, 18.39f), 1.37f, new Vector2(.92f, .52f));
            room.Prop("Archive — small eastern relay", Crystal, new Vector2(17.24f, 18.39f), 1.37f, new Vector2(.92f, .52f));
            room.Floor("Southeast specimen sorting bay", new Rect(22.68f, 15.45f, 3.35f, 2.48f), 3);
            room.Gather("M03_INDEX_CRYSTAL", GatherPosition, Crystal);

            room.Lamp("Index lectern light", new Vector2(14.6f, 18.5f), new Color(1f, .77f, .44f), 4.8f, .27f);
            room.Lamp("High crystal relay light", new Vector2(15f, 21.04f), new Color(.80f,.72f,1f), 6.9f, .34f);
            room.Lamp("Specimen bay violet light", new Vector2(24.4f,17.55f), new Color(.89f,.76f,1f), 3.65f, .23f);
        }
    }
}
