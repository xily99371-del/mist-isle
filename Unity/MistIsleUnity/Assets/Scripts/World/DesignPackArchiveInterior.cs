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
        private const string UpperRecess = Additions + "ArchiveUpperRecessV1";
        private const string LowerLending = Additions + "ArchiveLowerLendingV1";
        private const string RelayRecess = Additions + "ArchiveCrystalRelayRecessV1";
        private const string ConduitBulkhead = Additions + "ArchiveConduitBulkheadV1";
        private const string EtchedCompass = Additions + "ArchiveEtchedCompassV1";
        private const float LowerWallFoot = 10.85f;
        private const float Landing = 14.16f;
        private const float UpperWallFoot = 18.88f;
        private const float UpperBayWidth = 4.56f;
        private const float UpperBayHeight = 4.80f;
        private const float WestStair = 8.9f;
        private const float EastStair = 21.25f;
        private static readonly Color Ashlar = new Color(.82f, .75f, .85f);
        private static readonly Color WallToe = new Color(.69f, .63f, .74f);
        private static readonly Color ReturnStone = new Color(.54f, .48f, .64f);
        private static readonly Color DressedStone = new Color(.91f, .86f, .94f);

        internal static void Build(DesignPackRuinsInterior room)
        {
            var shelfMaterial = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            BuildTerrace(room, shelfMaterial);
            BuildLibraryWall(room, shelfMaterial);
            FurnishWorkrooms(room);
            BuildIndex(room, shelfMaterial);
        }

        private static void BuildTerrace(DesignPackRuinsInterior room, Material shelfMaterial)
        {
            const float stairHalfWidth = 1.43f;
            var west = Rect.MinMaxRect(1.95f, LowerWallFoot, WestStair - stairHalfWidth, Landing);
            var center = Rect.MinMaxRect(WestStair + stairHalfWidth, LowerWallFoot, EastStair - stairHalfWidth, Landing);
            var east = Rect.MinMaxRect(EastStair + stairHalfWidth, LowerWallFoot, 28.05f, Landing);
            BuildWall(room, "West lending wall", west);
            SetBookBay(room, "Archive west lending bay", west, shelfMaterial, LowerLending, 4.71f, 5.37f, 2.95f);
            BuildWall(room, "East specimen wall", east);
            SetBookBay(room, "Archive east specimen bay", east, shelfMaterial, LowerLending, 25.38f, 5.27f, 2.95f, true);

            BuildWall(room, "Central terrace bulkhead", center);
            var bulkheadPaint = Rect.MinMaxRect(center.xMin, LowerWallFoot - .19f, center.xMax, Landing);
            DesignPackWorldBuilder.PlaceArt(room.Root, "Carved conduit bulkhead between the archive stairs", ConduitBulkhead,
                bulkheadPaint, shelfMaterial, -30755);

            var lendingArt = LoadArchiveArt(LowerLending);
            var sillMaterial = LitArt(room, lendingArt);
            var bulkheadArt = LoadArchiveArt(ConduitBulkhead);
            var copingMaterial = LitArt(room, bulkheadArt);
            foreach (Rect wall in new[] { west, east })
            {
                // Draw the book bay's own stone base all the way to the adjoining stair cheek.
                const float height = .24f;
                var sill = Cutout(room, lendingArt, "Archive sill cut from the lending bay", new[]
                {
                    (492f, 20f, 942f), (520f, 20f, 942f)
                }, (28f / 922f) * (wall.width / height));
                room.CutoutProp("Continuous book-bay footing beside the stair", sill, sillMaterial,
                    new Vector2(wall.center.x, LowerWallFoot - .19f), height, -30755);

                const float copingHeight = .28f;
                var coping = Cutout(room, bulkheadArt, "Archive landing coping from the central bulkhead", new[]
                {
                    (6f, 275f, 1782f), (54f, 275f, 1782f)
                }, (48f / 1507f) * (wall.width / copingHeight));
                room.CutoutProp("Book-bay coping meets the landing", coping, copingMaterial,
                    new Vector2(wall.center.x, Landing - copingHeight), copingHeight, -30753);
            }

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

        private static void SetBookBay(DesignPackRuinsInterior room, string name, Rect wall, Material material,
            string asset, float x, float width, float height, bool mirror = false)
        {
            float sill = wall.yMin + .05f;
            var niche = new Rect(x - width * .5f, sill, width, height);
            room.SurfaceShade(name + " deep mortar shadow behind the fitted masonry",
                niche.center, niche.size * .55f, new Color(.21f, .17f, .28f, .36f), -30759);
            var fitted = DesignPackWorldBuilder.PlaceArt(room.Root, name, asset, niche, material, -30754);
            fitted.flipX = mirror;
            fitted.color = new Color(.95f, .96f, .98f);
        }

        private static void BuildLibraryWall(DesignPackRuinsInterior room, Material material)
        {
            var north = Rect.MinMaxRect(1.95f, UpperWallFoot, 28.05f, 24f);
            BuildWall(room, "North index wall", north);
            SetBookBay(room, "Archive upper west outer index bay", north, material, UpperRecess, 5.12f, UpperBayWidth, UpperBayHeight);
            SetBookBay(room, "Archive upper west inner index bay", north, material, UpperRecess, 9.88f, UpperBayWidth, UpperBayHeight, true);
            SetBookBay(room, "Archive upper east inner index bay", north, material, UpperRecess, 20.12f, UpperBayWidth, UpperBayHeight);
            SetBookBay(room, "Archive upper east outer index bay", north, material, UpperRecess, 24.88f, UpperBayWidth, UpperBayHeight, true);
            room.Masonry("Continuous cornice across both index bays", new Rect(north.xMin, 23.73f, north.width, .22f),
                new Color(1.08f, .99f, 1.06f), -30751);

            foreach (float x in new[] { 2.52f, 7.50f, 12.42f, 17.58f, 22.50f, 27.48f })
            {
                room.Masonry("North shelf wall buttress return",
                    new Rect(x - .35f, UpperWallFoot, .70f, 4.75f), ReturnStone, -30755);
                room.Masonry("North shelf wall buttress face",
                    new Rect(x - .29f, UpperWallFoot + .05f, .48f, 4.67f), Ashlar, -30753);
                room.Masonry("North shelf wall buttress capital",
                    new Rect(x - .40f, 23.39f, .80f, .23f), DressedStone, -30752);
            }
            DesignPackWorldBuilder.PlaceArt(room.Root, "Recessed ashlar bay behind the relay crystal", RelayRecess,
                new Rect(12.34f, UpperWallFoot + .05f, 5.32f, UpperBayHeight), material, -30754);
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

        private static void BuildIndex(DesignPackRuinsInterior room, Material shelfMaterial)
        {
            var compass = DesignPackWorldBuilder.PlaceArt(room.Root, "Etched archive floor compass", EtchedCompass,
                new Rect(11.72f, 14.95f, 6.56f, 3.91f), shelfMaterial, -30872);
            compass.color = new Color(.82f, .82f, .90f, .74f);

            room.Prop("Archive — historical index desk", Additions + "TravelerHutDeskV1",
                new Vector2(15f, 17.24f), 2.02f, new Vector2(1.97f, .69f));
            room.Record("M03_INDEX_RECORD", RecordPosition);

            room.SurfaceShade("Relay crystal sill contact", new Vector2(15.04f, 18.87f), new Vector2(1.22f, .31f),
                new Color(.14f, .105f, .21f, .49f), -30601);
            room.Prop("Archive — central relay crystal", Crystal, new Vector2(15f, 18.86f), 3.38f);
            room.Prop("Archive — small western relay", Crystal, new Vector2(12.76f, 18.39f), 1.37f, new Vector2(.92f, .52f));
            room.Prop("Archive — small eastern relay", Crystal, new Vector2(17.24f, 18.39f), 1.37f, new Vector2(.92f, .52f));
            room.Gather("M03_INDEX_CRYSTAL", GatherPosition, Crystal);

            room.Lamp("Index lectern light", new Vector2(14.6f, 18.5f), new Color(1f, .77f, .44f), 4.8f, .27f);
            room.Lamp("High crystal relay light", new Vector2(15f, 21.04f), new Color(.80f,.72f,1f), 6.9f, .34f);
            room.Lamp("Specimen bay violet light", new Vector2(24.4f,17.55f), new Color(.89f,.76f,1f), 3.65f, .23f);
        }
    }
}
