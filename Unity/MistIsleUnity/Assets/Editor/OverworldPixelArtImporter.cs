#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MistIsle.Editor
{
    /// <summary>Imports reviewed character and creature poses as independent, bottom-pivot world sprites.</summary>
    public static class OverworldPixelArtImporter
    {
        private const string Source = "Assets/Art/WorldPixelSource/";
        private const string Original = "Assets/Art/SourceReference/";
        private const string Output = "Assets/Resources/Art/WorldPixels/";
        private const int Canvas = 96;
        private const int FootMargin = 4;
        private static readonly string[] StarterIds = { "moss-lumi", "moatail", "crystal-gecko" };

        [MenuItem("Mist Isle/Import World Pixel Motion")]
        public static void Import()
        {
            var files = new List<string>();
            ImportOriginalCompanions(files);
            for (int number = 7; number <= 12; number++)
            {
                string id = "wild-" + number.ToString("00");
                using (var strip = new Board(Source + id + ".png"))
                    for (int direction = 0; direction < 4; direction++)
                        Write(files, strip, strip.Cell(direction % 2, direction / 2, 2, 2), "Companions/" + id, direction, 65);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in files)
                {
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 48;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Point;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(.5f, (float)FootMargin / Canvas);
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (string path in files)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null || sprite.rect.size != new Vector2(Canvas, Canvas) || sprite.texture.filterMode != FilterMode.Point)
                    throw new InvalidOperationException("Pixel motion sprite import failed: " + path);
            }
            Debug.Log("MIST_ISLE_WORLD_PIXELS: " + files.Count + " separate " + Canvas + "px point-filtered sprites imported.");
        }

        private static void ImportOriginalCompanions(List<string> files)
        {
            using var starter = new Board(Original + "pixel_initial_companition.png");
            var normalX = new[] { 470, 525, 580 };
            var evolvedX = new[] { 1232, 1293, 1355 };
            var normalY = new[] { new[] { 151, 204, 256, 307 }, new[] { 474, 524, 578, 627 }, new[] { 782, 842, 891, 942 } };
            var evolvedY = new[] { new[] { 150, 204, 253, 305 }, new[] { 469, 522, 578, 628 }, new[] { 781, 840, 893, 947 } };
            for (int i = 0; i < StarterIds.Length; i++)
            {
                BoardRows(files, starter, StarterIds[i], normalX, normalY[i], 54, 51);
                BoardRows(files, starter, StarterIds[i] + "-evolved", evolvedX, evolvedY[i], 60, 53);
            }

            using var wild = new Board(Original + "pixel_other.png");
            var west = new[] { 522, 593, 668 };
            var east = new[] { 1189, 1254, 1320 };
            BoardRows(files, wild, "wild-01", west, new[] { 145, 218, 286, 355 }, 64, 57);
            BoardRows(files, wild, "wild-02", east, new[] { 145, 218, 285, 354 }, 61, 59);
            BoardRows(files, wild, "wild-03", west, new[] { 471, 542, 607, 673 }, 66, 60);
            BoardRows(files, wild, "wild-04", east, new[] { 473, 542, 606, 671 }, 63, 59);
            BoardRows(files, wild, "wild-05", west, new[] { 851, 925, 925, 999 }, 66, 69, mirrorEast: true);
            BoardRows(files, wild, "wild-06", east, new[] { 785, 859, 929, 997 }, 64, 62);
        }

        private static void BoardRows(List<string> files, Board board, string id, int[] columns, int[] rows, int width, int height,
            bool mirrorEast = false)
        {
            for (int direction = 0; direction < rows.Length; direction++) for (int frame = 0; frame < columns.Length; frame++)
                Write(files, board, new RectInt(columns[frame] - width / 2, rows[direction] - height / 2, width, height),
                    "Companions/" + id, direction * 3 + frame, 65, true, mirrorEast && direction == 2);
        }

        private static void Write(List<string> files, Board board, RectInt crop, string folder, int index, int visibleHeight,
            bool paper = false, bool mirror = false)
        {
            var pixels = board.Read(crop);
            if (paper) ApprovedArtImporter.ClearConnectedBoardBackground(pixels, crop.width, crop.height);
            int left = crop.width, down = crop.height, right = 0, up = 0;
            for (int y = 0; y < crop.height; y++) for (int x = 0; x < crop.width; x++)
            {
                if (pixels[y * crop.width + x].a < 128) continue;
                left = Mathf.Min(left, x); right = Mathf.Max(right, x + 1);
                down = Mathf.Min(down, y); up = Mathf.Max(up, y + 1);
            }
            if (right <= left || up <= down) throw new InvalidOperationException("No visible pixels in " + folder + " frame " + index);
            float scale = Mathf.Min((float)visibleHeight / (up - down), (float)(Canvas - 2 * FootMargin) / (right - left));
            // Preserve the original painted pixels when the selected board pose already fits.
            if (paper) scale = Mathf.Min(1f, scale);
            int w = Mathf.RoundToInt((right - left) * scale), h = Mathf.RoundToInt((up - down) * scale);
            int margin = (Canvas - w) / 2;
            var output = new Color32[Canvas * Canvas];
            int firstVisibleRow = Canvas;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int sx = left + (int)((x + .5f) * (right - left) / w);
                int sy = down + (int)((y + .5f) * (up - down) / h);
                Color32 color = pixels[sy * crop.width + sx];
                if (color.a < 128) continue;
                color.a = 255;
                int row = y + FootMargin;
                output[row * Canvas + margin + (mirror ? w - 1 - x : x)] = color;
                firstVisibleRow = Mathf.Min(firstVisibleRow, row);
            }
            if (firstVisibleRow == Canvas) throw new InvalidOperationException("Empty sampled sprite " + folder + " frame " + index);
            int shift = (firstVisibleRow - FootMargin) * Canvas;
            if (shift > 0)
            {
                Array.Copy(output, shift, output, 0, output.Length - shift);
                Array.Clear(output, output.Length - shift, shift);
            }
            string path = Output + folder + "/pose-" + index.ToString("00") + ".png";
            files.Add(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var texture = new Texture2D(Canvas, Canvas, TextureFormat.RGBA32, false);
            try
            {
                texture.SetPixels32(output);
                texture.Apply(false);
                File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(texture); }
        }

        private sealed class Board : IDisposable
        {
            private readonly Texture2D image;
            private readonly Color32[] pixels;
            internal Board(string path)
            {
                image = ApprovedArtImporter.ReadTexture(path);
                pixels = image.GetPixels32();
            }
            internal RectInt Cell(int column, int row, int width, int height)
            {
                int x = image.width * column / width, y = image.height * row / height;
                return new RectInt(x, y, image.width * (column + 1) / width - x, image.height * (row + 1) / height - y);
            }
            internal Color32[] Read(RectInt rect)
            {
                var result = new Color32[rect.width * rect.height];
                int first = (image.height - rect.yMax) * image.width + rect.xMin;
                for (int y = 0; y < rect.height; y++)
                    Array.Copy(pixels, first + y * image.width, result, y * rect.width, rect.width);
                return result;
            }
            public void Dispose() => UnityEngine.Object.DestroyImmediate(image);
        }
    }
}
#endif
