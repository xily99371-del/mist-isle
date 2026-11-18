using System;
using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.Player
{
    internal static class CreatureWorldPixels
    {
        private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>(StringComparer.Ordinal);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => cache.Clear();

        internal static Sprite[] Frames(string id)
        {
            if (cache.TryGetValue(id, out var frames)) return frames;
            frames = Resources.LoadAll<Sprite>("Art/WorldPixels/Companions/" + id);
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            // The six newer candidate designs have one reviewed pose per direction.
            if (frames.Length == 4)
            {
                var directional = new Sprite[12];
                for (int i = 0; i < directional.Length; i++) directional[i] = frames[i / 3];
                frames = directional;
            }
            cache.Add(id, frames);
            return frames;
        }

        internal static Sprite Idle(string id)
        {
            var frames = Frames(id);
            return frames.Length == 12 ? frames[0] : null;
        }
    }
}
