using UnityEngine;

namespace MistIsle.World
{
    /// <summary>The crystal wing's reading aisles and elevated index gallery.</summary>
    internal static class DesignPackArchiveInterior
    {
        internal static readonly Vector2 RecordPosition = new Vector2(15f, 16.72f);
        internal static readonly Vector2 GatherPosition = new Vector2(24.08f, 16.85f);

        private const string Additions = "MapDesignAdditions/";
        private const string Crystal = Additions + "CrystalClusterV1";
        private const string ArchiveArt = Additions + "CrystalArchiveFacadeV1";
        private const float LowerWallFoot = 10.85f;
        private const float Landing = 14.16f;
        private const float UpperWallFoot = 18.88f;
        private const float WestStair = 8.9f;
        private const float EastStair = 21.25f;
        private static readonly Color Ashlar = new Color(.66f, .61f, .72f);
        private static readonly Color WallToe = new Color(.59f, .54f, .67f);
        private static readonly Color ReturnStone = new Color(.45f, .40f, .54f);
        private static readonly Color DressedStone = new Color(.92f, .84f, .91f);

        internal static void Build(DesignPackRuinsInterior room)
        {
            var facade = LoadArchiveArt(ArchiveArt);
            var material = LitArt(room, facade);
            var shelves = RecessedShelves(room, facade);
            BuildTerrace(room, facade, material, shelves);
            BuildLibraryWall(room, material, shelves);
            FurnishWorkrooms(room);
            BuildIndex(room);
        }

        private static void BuildTerrace(DesignPackRuinsInterior room, Sprite facade, Material material, Mesh[] shelves)
        {
            const float stairHalfWidth = 1.43f;
            room.Floor("Archive entry aisle", new Rect(13.25f, 2.37f, 3.5f, 3.67f), 1);
            room.Floor("Cross aisle connecting the stairs", new Rect(7.47f, 5.12f, 15.21f, 1.58f), 1);
            room.Floor("Archive west workroom", new Rect(2f, 6.35f, WestStair - 2f, 4.50f), 3);
            room.Floor("Archive east specimen workroom", new Rect(EastStair, 6.35f, 28f - EastStair, 4.50f), 2);
            room.Floor("Archive raised index landing", new Rect(1.95f, Landing, 26.1f, UpperWallFoot - Landing), 2);

            var west = Rect.MinMaxRect(1.95f, LowerWallFoot, WestStair - stairHalfWidth, Landing);
            var center = Rect.MinMaxRect(WestStair + stairHalfWidth, LowerWallFoot, EastStair - stairHalfWidth, Landing);
            var east = Rect.MinMaxRect(EastStair + stairHalfWidth, LowerWallFoot, 28.05f, Landing);
            BuildBookWall(room, "West lending wall", west, material, shelves, 3.00f, 3.40f, 5.96f);
            BuildWall(room, "Central terrace bulkhead", center);
            BuildBookWall(room, "East specimen wall", east, material, shelves, 3.00f, 24.13f, 26.69f);

            room.Masonry("Terrace relief shadow",
                new Rect(12.02f, 11.62f, 5.96f, 1.95f), ReturnStone, -30759);
            room.Masonry("Dressed lintel above the archive seal",
                new Rect(11.87f, 13.51f, 6.26f, .16f), DressedStone, -30758);
            room.Masonry("Recessed archive seal panel",
                new Rect(12.19f, 11.78f, 5.62f, 1.63f), WallToe, -30758);
            room.Masonry("Recessed archive seal sill",
                new Rect(11.96f, 11.57f, 6.08f, .16f), Ashlar, -30757);
            var badge = Cutout(room, facade, "Engraved archive badge from the original facade", new[]
            {
                (57f, 880f, 922f), (67f, 853f, 947f), (85f, 853f, 949f),
                (139f, 856f, 946f), (156f, 901f, 902f)
            });
            room.CutoutProp("Archive seal set into the central bulkhead", badge, material,
                new Vector2(15f, 12.15f), 1.15f);

            var stairArt = LoadArchiveArt(Additions + "CampHutStoneStairV1");
            var stairMaterial = LitArt(room, stairArt);
            const float treadWidth = 2.53f;
            const float stairFoot = LowerWallFoot - .20f;
            const float flightHeight = Landing + .01f - stairFoot;
            // Sample the worn treads from the authored stair sprite, without its outdoor grass and rocks.
            var treads = Cutout(room, stairArt, "Weathered stone treads", new[]
            {
                (116f, 444f, 993f), (713f, 444f, 993f)
            }, (597f / 549f) * (treadWidth / flightHeight));

            foreach (float stair in new[] { WestStair, EastStair })
            {
                float left = stair - stairHalfWidth;
                float right = stair + stairHalfWidth;
                room.Floor("Runner leading to the archive stair", new Rect(left, 6.70f, stairHalfWidth * 2f, stairFoot - 6.70f), 1);
                room.SurfaceShade("Stair to landing contact",
                    new Vector2(stair, stairFoot + .06f), new Vector2(1.56f, .52f),
                    new Color(.19f, .16f, .25f, .44f), -30762);
                room.CutoutProp("Archive fitted stone treads", treads, stairMaterial, new Vector2(stair, stairFoot),
                    flightHeight, -30760);
                StairStringer(room, left, stairFoot, flightHeight);
                StairStringer(room, right - .19f, stairFoot, flightHeight);
            }
        }

        private static void StairStringer(DesignPackRuinsInterior room, float x, float foot, float height)
        {
            var cheek = new Rect(x, foot, .19f, height);
            room.Masonry("Stone stair stringer and landing join", cheek, WallToe, -30759);
            room.Masonry("Dressed edge of the stair stringer",
                new Rect(x + .08f, foot, .09f, height), DressedStone, -30758);
            room.Box("Stone stair stringer", cheek.center, cheek.size);
        }

        private static void BuildWall(DesignPackRuinsInterior room, string name, Rect wall)
        {
            room.Box(name, wall.center, wall.size);
            room.SurfaceShade(name + " contact shadow", new Vector2(wall.center.x, wall.yMin - .10f),
                new Vector2(wall.width * .56f, .43f), new Color(.18f, .15f, .23f, .49f), -30765);
            room.Masonry(name + " ashlar face", wall, Ashlar, -30764);
            room.Masonry(name + " lower ashlar course",
                new Rect(wall.xMin, wall.yMin, wall.width, .58f), WallToe, -30763);
            room.Masonry(name + " stepped footing face",
                new Rect(wall.xMin, wall.yMin - .19f, wall.width, .18f), ReturnStone, -30762);
            room.Masonry(name + " top of the stepped footing",
                new Rect(wall.xMin, wall.yMin - .09f, wall.width, .17f), Ashlar, -30761);
            room.Masonry(name + " shadow below the cornice",
                new Rect(wall.xMin, wall.yMax - .49f, wall.width, .21f), ReturnStone, -30763);
            room.Masonry(name + " continuous stone cornice face",
                new Rect(wall.xMin, wall.yMax - .32f, wall.width, .25f), Ashlar, -30762);
            room.Masonry(name + " top of the cornice",
                new Rect(wall.xMin, wall.yMax - .13f, wall.width, .17f), DressedStone, -30761);
        }

        private static void BuildBookWall(DesignPackRuinsInterior room, string name, Rect wall,
            Material material, Mesh[] shelves, float height, params float[] centers)
        {
            BuildWall(room, name, wall);
            float sill = wall.yMin + .05f;
            room.Masonry(name + " continuous shelf sill",
                new Rect(wall.xMin + .04f, sill - .08f, wall.width - .08f, .12f), DressedStone, -30760);

            for (int index = 0; index < centers.Length; index++)
            {
                float x = centers[index];
                Mesh shelf = shelves[index % shelves.Length];
                float halfWidth = shelf.bounds.size.x * height * .5f;
                room.SurfaceShade(name + " mortar shadow in the shelf recess",
                    new Vector2(x, sill + height * .46f), new Vector2(halfWidth + .20f, height * .56f),
                    new Color(.18f, .14f, .24f, .68f), -30759);
                room.CutoutProp("Archive arched bookcase", shelf, material, new Vector2(x, sill),
                    height);
            }
        }

        private static void BuildLibraryWall(DesignPackRuinsInterior room, Material material, Mesh[] shelves)
        {
            var north = Rect.MinMaxRect(1.95f, UpperWallFoot, 28.05f, 24f);
            BuildBookWall(room, "North index wall", north, material, shelves, 4.58f,
                5.12f, 9.88f, 20.12f, 24.88f);

            foreach (float x in new[] { 2.52f, 7.48f, 12.38f, 17.62f, 22.52f, 27.48f })
            {
                room.Masonry("North shelf wall buttress return",
                    new Rect(x - .36f, UpperWallFoot, .72f, 4.75f), ReturnStone, -30758);
                room.Masonry("North shelf wall buttress face",
                    new Rect(x - .31f, UpperWallFoot + .05f, .48f, 4.67f), Ashlar, -30757);
                room.Masonry("North shelf wall buttress capital",
                    new Rect(x - .41f, 23.44f, .82f, .19f), DressedStone, -30756);
            }
            room.Lamp("Western index niche reflected light",
                new Vector2(7.38f, 19.60f), new Color(1f, .88f, .75f), 7.3f, .24f);
            room.Lamp("Eastern index niche reflected light",
                new Vector2(22.62f, 19.60f), new Color(1f, .89f, .77f), 7.3f, .22f);
        }

        private static void FurnishWorkrooms(DesignPackRuinsInterior room)
        {
            var readingDesk = new Vector2(6.72f, 6.42f);
            room.Prop("Conservation and lending workbench", Additions + "TravelerHutDeskV1", readingDesk,
                1.92f, new Vector2(1.8f, .68f));
            room.ArchiveLabel(DesignPackRuinsInterior.ReadingLedger, "西廊借阅簿", readingDesk + Vector2.down * .48f);
            room.Prop("Crate for returned charts", "Environment/Crate", new Vector2(4.58f, 6.91f),
                .96f, new Vector2(.70f, .44f));
            room.Prop("Container for preservation supplies", "Environment/Barrel", new Vector2(3.80f, 6.84f),
                1.14f, new Vector2(.68f, .48f));

            var specimenDesk = new Vector2(24.93f, 7.88f);
            room.Prop("Archive crystal cataloguing workbench", Additions + "TravelerHutDeskV1", specimenDesk,
                1.92f, new Vector2(1.8f, .68f));
            room.ArchiveLabel(DesignPackRuinsInterior.SpecimenLabel, "东廊晶样标签", new Vector2(24.93f, 7.25f));
            room.Prop("Crystal specimen beside the workbench", Crystal, new Vector2(23.16f, 8.08f),
                1.42f, new Vector2(.85f, .52f));
            room.Prop("Sealed specimen crate", "Environment/Crate", new Vector2(26.52f, 8.17f),
                .94f, new Vector2(.66f, .42f));

            room.Lamp("West workroom lantern", new Vector2(6.25f, 7.72f), new Color(1f, .88f, .75f), 6.7f, .26f);
            room.Lamp("East workroom lantern", new Vector2(24.43f, 9.1f), new Color(.91f, .82f, 1f), 6.7f, .27f);
        }

        private static Sprite LoadArchiveArt(string resource)
            => Resources.Load<Sprite>("Art/" + resource)
                ?? throw new System.InvalidOperationException("Missing archive sprite " + resource);

        private static Material LitArt(DesignPackRuinsInterior room, Sprite art)
        {
            var material = new Material(Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry"))
                { name = "Lit archive cutout: " + art.name };
            material.SetTexture("_Stone", art.texture);
            material.SetFloat("_Mode", 14);
            room.Own(material);
            return material;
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

        private static Mesh Cutout(DesignPackRuinsInterior room, Sprite facade, string label,
            (float down, float left, float right)[] rows, float horizontalScale = 1f)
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
                vertices[vertex] = new Vector3((left - center) / height * horizontalScale, y);
                vertices[vertex + 1] = new Vector3((right - center) / height * horizontalScale, y);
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

            room.Prop("Archive — central relay crystal", Crystal, new Vector2(15f, 18.86f), 3.38f);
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
