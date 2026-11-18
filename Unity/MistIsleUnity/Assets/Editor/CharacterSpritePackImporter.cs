#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using MistIsle.Player;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace MistIsle.Editor
{
    public static class CharacterSpritePackImporter
    {
        [MenuItem("Mist Isle/Import Character Pack v1.0")]
        public static void Import()
        {
            foreach (string role in new[] { "Traveler", "Shiguang" }) ImportRole(role);
            Debug.Log("MIST_ISLE_CHARACTER_V10: 32 original sprites imported with exact JSON rectangles and pivots.");
        }

        private static void ImportRole(string role)
        {
            string directory = "Assets/Resources/Art/CharacterPackV10/" + role;
            var metadata = JsonUtility.FromJson<CharacterSpriteMetadata>(File.ReadAllText(directory + "/FrameMetadata.json"));
            if (metadata == null || metadata.schemaVersion != "1.0" || metadata.frames == null || metadata.frames.Length != 16
                || metadata.pixelsPerUnit <= 0f || metadata.walkFps <= 0f || metadata.textureFile != role + "_4Direction.png"
                || metadata.directionOrder == null || !metadata.directionOrder.SequenceEqual(new[] { "down", "left", "right", "up" }))
                throw new InvalidDataException("Unexpected character sprite metadata for " + role);
            string image = directory + "/" + metadata.textureFile;
            using (var sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(image))).Replace("-", "");
                if (!hash.Equals(metadata.textureSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Character PNG checksum mismatch: " + role);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(image);
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            if (width != metadata.textureWidth || height != metadata.textureHeight) throw new InvalidDataException("Character PNG dimensions changed: " + role);
            var slots = new HashSet<int>();
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var frame in metadata.frames)
            {
                int direction = Array.IndexOf(metadata.directionOrder, frame.direction);
                if (direction < 0 || frame.column < 0 || frame.column >= 4 || !slots.Add(direction * 4 + frame.column)
                    || !names.Add(frame.name) || frame.rect.width != 288 || frame.rect.height != 288
                    || frame.rect.x < 0 || frame.rect.y < 0 || frame.rect.x + frame.rect.width > width || frame.rect.y + frame.rect.height > height
                    || frame.pivot.x < 0 || frame.pivot.x > 1 || frame.pivot.y < 0 || frame.pivot.y > 1)
                    throw new InvalidDataException("Invalid character frame " + frame.name);
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = metadata.pixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.alphaIsTransparency = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var previous = provider.GetSpriteRects().GroupBy(r => r.name).ToDictionary(g => g.Key, g => g.First().spriteID);
            var rects = metadata.frames.Select(frame => new SpriteRect {
                name = frame.name,
                spriteID = previous.TryGetValue(frame.name, out var id) ? id : GUID.Generate(),
                rect = frame.rect.Rectangle,
                pivot = frame.pivot,
                alignment = SpriteAlignment.Custom
            }).ToArray();
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
            provider.Apply();
            importer.SaveAndReimport();

            var sprites = AssetDatabase.LoadAllAssetsAtPath(image).OfType<Sprite>().ToDictionary(sprite => sprite.name);
            foreach (var frame in metadata.frames)
            {
                if (!sprites.TryGetValue(frame.name, out var sprite) || sprite.rect != frame.rect.Rectangle
                    || Vector2.Distance(sprite.pivot, Vector2.Scale(frame.pivot, frame.rect.Rectangle.size)) > .002f
                    || sprite.texture.width != width || sprite.texture.height != height || sprite.texture.filterMode != FilterMode.Point)
                    throw new InvalidOperationException("Imported sprite does not match the supplied coordinates: " + frame.name);
            }
        }
    }
}
#endif
