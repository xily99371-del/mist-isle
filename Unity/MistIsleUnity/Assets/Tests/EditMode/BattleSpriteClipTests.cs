using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using MistIsle.Creatures;
using MistIsle.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MistIsle.Tests
{
    public sealed class BattleSpriteClipTests
    {
        private static readonly Assembly Runtime = typeof(ChapterInterface).Assembly;
        private static readonly Type Pose = Runtime.GetType("MistIsle.Runtime.BattleSpritePose", true);
        private static readonly MethodInfo GetFrames = Runtime.GetType("MistIsle.Runtime.BattleSpriteClips", true)
            .GetMethod("GetFrames", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        private const BindingFlags PresentationMethod = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase("moatail", "Step", 3)]
        [TestCase("moatail", "Roll", 3)]
        [TestCase("tidal-warden", "Windup", 3)]
        [TestCase("tidal-warden", "Strike", 3)]
        [TestCase("glowglade-warden", "Windup", 2)]
        [TestCase("glowglade-warden", "Strike", 2)]
        [TestCase("crystal-warden", "Windup", 2)]
        [TestCase("crystal-warden", "Strike", 2)]
        [TestCase("wild-01", "Calm", 2)]
        [TestCase("wild-01", "Windup", 2)]
        [TestCase("wild-02", "Calm", 2)]
        [TestCase("wild-02", "Windup", 2)]
        [TestCase("wild-03", "Calm", 2)]
        [TestCase("wild-03", "Windup", 2)]
        [TestCase("wild-04", "Calm", 2)]
        [TestCase("wild-04", "Windup", 2)]
        [TestCase("wild-05", "Calm", 2)]
        [TestCase("wild-05", "Windup", 2)]
        [TestCase("wild-06", "Calm", 2)]
        [TestCase("wild-06", "Windup", 2)]
        [TestCase("moss-lumi-evolved", "Step", 2)]
        [TestCase("moss-lumi-evolved", "Roll", 3)]
        [TestCase("moatail-evolved", "Step", 2)]
        [TestCase("moatail-evolved", "Roll", 3)]
        [TestCase("crystal-gecko-evolved", "Step", 2)]
        [TestCase("crystal-gecko-evolved", "Roll", 3)]
        [TestCase("lighthouse-warden", "Windup", 2)]
        [TestCase("final-boss", "Strike", 2)]
        [TestCase("moss-lumi-awakened", "Step", 2)]
        [TestCase("moatail-awakened", "Roll", 3)]
        [TestCase("crystal-gecko-awakened", "Step", 2)]
        [TestCase("moss-lumi", "Step", 3)]
        [TestCase("moss-lumi", "Roll", 3)]
        [TestCase("crystal-gecko", "Step", 3)]
        [TestCase("crystal-gecko", "Roll", 3)]
        public void BattleMotionUsesSeparateTransparentPixelFramesWithChangingSilhouettes(
            string species, string pose, int minimumFrames)
        {
            var frames = ReadFrames(species, pose);
            Assert.That(frames, Is.Not.Null, species + " " + pose);
            Assert.That(frames.Length, Is.GreaterThanOrEqualTo(minimumFrames), species + " " + pose);
            var atlas = frames[0].texture;
            Assert.That(atlas.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(atlas.mipmapCount, Is.EqualTo(1));
            Assert.That(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(atlas.graphicsFormat), Is.True);

            var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), AssetDatabase.GetAssetPath(atlas));
                Assert.That(ImageConversion.LoadImage(readable, File.ReadAllBytes(path)), Is.True, path);
                var alpha = readable.GetPixels32();
                var silhouettes = new HashSet<string>();
                var spriteRects = new HashSet<Rect>();
                foreach (var frame in frames)
                {
                    Assert.That(frame.texture, Is.SameAs(atlas));
                    Assert.That(frame.rect.size, Is.EqualTo(frames[0].rect.size));
                    Assert.That(frame.pivot, Is.EqualTo(frames[0].pivot));
                    Assert.That(spriteRects.Add(frame.rect), Is.True, frame.name);
                    string silhouette = LocalSilhouette(alpha, readable.width, frame.rect);
                    Assert.That(silhouettes.Add(silhouette), Is.True,
                        frame.name + " should change shape after accounting for canvas translation.");
                }
            }
            finally
            {
                Object.DestroyImmediate(readable);
            }
        }

        [TestCase("moatail", "Step")]
        [TestCase("tidal-warden", "Strike")]
        [TestCase("glowglade-warden", "Windup")]
        [TestCase("crystal-warden", "Strike")]
        [TestCase("wild-01", "Calm")]
        [TestCase("wild-03", "Calm")]
        [TestCase("wild-05", "Windup")]
        [TestCase("wild-06", "Calm")]
        [TestCase("wild-02", "Calm")]
        [TestCase("moatail-evolved", "Roll")]
        [TestCase("final-boss", "Windup")]
        public void PresentationSelectsTheActualFrameAtTheStartAndEndOfAnAction(string species, string pose)
        {
            var frames = ReadFrames(species, pose);
            var root = new GameObject("BattleSpriteClipTest");
            try
            {
                var ui = root.AddComponent<ChapterInterface>();
                object spritePose = Enum.Parse(Pose, pose);
                var count = typeof(ChapterInterface).GetMethod("BattleFrameCount", PresentationMethod);
                var sample = typeof(ChapterInterface).GetMethod("SampleBattleFrame", PresentationMethod);
                var load = typeof(ChapterInterface).GetMethod("LoadBattleSprite", PresentationMethod);
                Assert.That(count.Invoke(ui, new[] { species, spritePose }), Is.EqualTo(frames.Length));
                foreach ((float progress, int frame) in new[] {
                    (-.25f, 0), (.05f, 0), (.50f, frames.Length / 2), (1f, frames.Length - 1), (1.2f, frames.Length - 1) })
                {
                    int selected = (int)sample.Invoke(ui, new[] { species, spritePose, progress });
                    Assert.That(selected, Is.EqualTo(frame), "Pose progress " + progress);
                    Assert.That(load.Invoke(ui, new[] { species, spritePose, selected }), Is.SameAs(frames[frame]));
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [TestCase("final-boss", 410f, 384f)]
        [TestCase("moatail-evolved", 395f, 290f)]
        [TestCase("moatail-awakened", 340f, 280f)]
        public void SummitFramesKeepTheirFeetAndVisibleBodiesOnStageAtEveryAspect(string species, float bodyWidth, float bodyHeight)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var place = typeof(ChapterInterface).GetMethod("PlaceBattleFrame", flags);
            var opponentArea = typeof(ChapterInterface).GetMethod("BattleOpponentArea", flags);
            bool enemy = species == "final-boss";
            float allyHeight = species == "moatail-awakened" ? 202f * 1.16f : 202f;
            Rect area = enemy ? (Rect)opponentArea.Invoke(null, new object[] { BattleKind.FinalBoss })
                : new Rect(52, 426f - allyHeight, 220, allyHeight);
            float fit = Mathf.Min(area.width * (enemy ? 1f : .88f) / bodyWidth,
                area.height * (enemy ? 1f : .76f) / bodyHeight);

            var texture = ReadFrames(species, "Rest")[0].texture;
            var readable = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), AssetDatabase.GetAssetPath(texture));
                Assert.That(ImageConversion.LoadImage(readable, File.ReadAllBytes(path)), Is.True);
                Color32[] pixels = readable.GetPixels32();
                foreach (string pose in new[] { "Rest", "Windup", "Strike" })
                {
                    var frames = ReadFrames(species, pose);
                    Assert.That(frames, Is.Not.Empty, species + " " + pose);
                    foreach (Sprite sprite in frames)
                    {
                        Rect source = sprite.textureRect;
                        RectInt opaque = OpaqueBounds(pixels, readable.width, sprite.rect);
                        Vector2 atlasFoot = sprite.rect.min + sprite.pivot;
                        foreach (var screen in new[] { new Vector2(1280, 720), new Vector2(1440, 900), new Vector2(2560, 1080) })
                        foreach (bool mirror in new[] { false, true })
                        {
                            float scale = Mathf.Min(screen.x / 1280f, screen.y / 720f);
                            Vector2 offset = (screen - new Vector2(1280, 720) * scale) * .5f;
                            var drawn = (Rect)place.Invoke(null, new object[] {
                                source, sprite.pivot - sprite.textureRectOffset, area, fit, mirror, scale, offset });
                            float u = (atlasFoot.x - source.xMin) / source.width;
                            float v = (atlasFoot.y - source.yMin) / source.height;
                            Vector2 foot = drawn.min + Vector2.Scale(drawn.size, new Vector2(mirror ? 1f - u : u, 1f - v));
                            string label = species + "/" + sprite.name + " " + screen + " mirror=" + mirror;
                            Assert.That(Mathf.Abs(foot.x - area.center.x) * scale, Is.LessThanOrEqualTo(.51f), label);
                            Assert.That(Mathf.Abs(foot.y - area.yMax) * scale, Is.LessThanOrEqualTo(.51f), label);

                            float top = drawn.yMax - (opaque.yMax - source.yMin) * drawn.height / source.height;
                            float bottom = drawn.yMax - (opaque.yMin - source.yMin) * drawn.height / source.height;
                            Assert.That(top, Is.GreaterThan(119f), label + " overlaps the top HUD");
                            Assert.That(bottom, Is.LessThan(enemy ? 487f : 429f), label + " overlaps the controls or party HUD");
                        }
                    }
                }
            }
            finally { Object.DestroyImmediate(readable); }
        }

        private static Sprite[] ReadFrames(string species, string pose)
            => (Sprite[])GetFrames.Invoke(null, new[] { species, Enum.Parse(Pose, pose) });

        private static RectInt OpaqueBounds(Color32[] atlas, int atlasWidth, Rect sprite)
        {
            int minX = (int)sprite.xMax, minY = (int)sprite.yMax;
            int maxX = -1, maxY = -1;
            int opaque = 0;
            for (int y = (int)sprite.yMin; y < (int)sprite.yMax; y++)
            for (int x = (int)sprite.xMin; x < (int)sprite.xMax; x++)
            {
                if (atlas[y * atlasWidth + x].a <= 80) continue;
                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
                opaque++;
            }
            Assert.That(opaque, Is.InRange(1, (int)(sprite.width * sprite.height) - 1));

            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private static string LocalSilhouette(Color32[] atlas, int atlasWidth, Rect sprite)
        {
            RectInt bounds = OpaqueBounds(atlas, atlasWidth, sprite);
            int width = bounds.width, height = bounds.height;
            int minX = bounds.x, minY = bounds.y;
            var shape = new char[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                shape[y * width + x] = atlas[(minY + y) * atlasWidth + minX + x].a > 80 ? '#' : '.';
            return width + "x" + height + ":" + new string(shape);
        }
    }
}
