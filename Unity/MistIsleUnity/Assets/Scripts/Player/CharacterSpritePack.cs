using System;
using System.Linq;
using UnityEngine;

namespace MistIsle.Player
{
    [Serializable]
    public sealed class CharacterSpriteMetadata
    {
        public string schemaVersion, characterId, textureFile, textureSha256;
        public int textureWidth, textureHeight;
        public float pixelsPerUnit, walkFps;
        public string[] directionOrder;
        public CharacterSpriteFrame[] frames;
    }

    [Serializable]
    public sealed class CharacterSpriteFrame
    {
        public string name, direction;
        public int column;
        public CharacterSpriteRect rect;
        public Vector2 pivot;
    }

    [Serializable]
    public struct CharacterSpriteRect
    {
        public int x, y, width, height;
        public Rect Rectangle => new Rect(x, y, width, height);
    }

    internal sealed class CharacterSpritePack
    {
        internal static readonly int[] WalkingColumns = { 1, 2, 3, 2 };
        internal readonly Sprite[] Frames = new Sprite[16];
        internal readonly float FramesPerSecond;

        private CharacterSpritePack(CharacterSpriteMetadata metadata, Sprite[] sprites)
        {
            FramesPerSecond = metadata.walkFps;
            var named = sprites.ToDictionary(sprite => sprite.name, StringComparer.Ordinal);
            foreach (var frame in metadata.frames)
            {
                int direction = Array.IndexOf(metadata.directionOrder, frame.direction);
                Frames[direction * 4 + frame.column] = named[frame.name];
            }
            if (Frames.Any(sprite => sprite == null)) throw new InvalidOperationException("Incomplete character sprite pack " + metadata.characterId);
        }

        internal static CharacterSpritePack Load(string role)
        {
            string path = "Art/CharacterPackV10/" + role + "/";
            var manifest = Resources.Load<TextAsset>(path + "FrameMetadata");
            if (manifest == null) throw new InvalidOperationException("Missing v1.0 character metadata for " + role);
            var metadata = JsonUtility.FromJson<CharacterSpriteMetadata>(manifest.text);
            return new CharacterSpritePack(metadata, Resources.LoadAll<Sprite>(path + System.IO.Path.GetFileNameWithoutExtension(metadata.textureFile)));
        }

        internal static void FitSceneScale(SpriteRenderer renderer, Sprite idle)
        {
            var visible = ActorVisualSizing.GetVisibleLocalBounds(idle);
            renderer.transform.localScale = Vector3.one * (ActorVisualSizing.HumanVisibleHeight / visible.height);
            renderer.transform.localPosition = Vector3.zero;
        }
    }
}
