using System;
using System.Collections.Generic;
using UnityEngine;

namespace MistIsle.Runtime
{
    internal enum BattleSpritePose { Rest, Windup, Strike, Recover, Hurt, Roll, Parry, Stagger, Step, Calm }

    internal static class BattleSpriteClips
    {
        private const string ResourcePath = "Art/Battlefields/Actions/SpriteSheets/";
        private static readonly Dictionary<string, Dictionary<BattleSpritePose, Sprite[]>> Clips = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() => Clips.Clear();

        internal static string AssetId(string speciesId)
            => speciesId == "final-boss" ? "lighthouse-warden" : speciesId;

        internal static string AwakenedId(string speciesId) => speciesId switch
        {
            "moss-lumi" or "moss-lumi-evolved" => "moss-lumi-awakened",
            "moatail" or "moatail-evolved" => "moatail-awakened",
            "crystal-gecko" or "crystal-gecko-evolved" => "crystal-gecko-awakened",
            _ => null
        };

        internal static Sprite[] GetFrames(string speciesId, BattleSpritePose pose)
        {
            string assetId = AssetId(speciesId);
            if (!Clips.TryGetValue(assetId, out var sheet))
            {
                sheet = LoadSheet(assetId);
                Clips.Add(assetId, sheet);
            }
            return sheet.TryGetValue(pose, out var frames) ? frames : Array.Empty<Sprite>();
        }

        // Size the sheet by its registered body, leaving room for raised limbs and low, long strikes.
        internal static Vector2 Framing(string speciesId) => AssetId(speciesId) switch
        {
            "moatail" or "moss-lumi" or "crystal-gecko" => new Vector2(385, 305),
            "moatail-awakened" or "crystal-gecko-awakened" => new Vector2(340, 280),
            "moss-lumi-awakened" => new Vector2(335, 335),
            "wild-01" => new Vector2(340, 315),
            "wild-02" => new Vector2(305, 306),
            "wild-03" => new Vector2(360, 318),
            "wild-04" => new Vector2(372, 313),
            "wild-05" or "wild-06" => new Vector2(352, 326),
            "moss-lumi-evolved" => new Vector2(392, 336),
            "moatail-evolved" => new Vector2(395, 290),
            "crystal-gecko-evolved" => new Vector2(404, 278),
            "glowglade-warden" => new Vector2(414, 338),
            "tidal-warden" => new Vector2(410, 296),
            "crystal-warden" => new Vector2(414, 270),
            _ => new Vector2(410, 384)
        };

        private static Dictionary<BattleSpritePose, Sprite[]> LoadSheet(string assetId)
        {
            var grouped = new Dictionary<BattleSpritePose, List<(int index, Sprite sprite)>>();
            foreach (var sprite in Resources.LoadAll<Sprite>(ResourcePath + assetId))
            {
                int split = sprite.name.LastIndexOf('_');
                if (split <= 0 || !Enum.TryParse(sprite.name.Substring(0, split), true, out BattleSpritePose pose)
                    || !int.TryParse(sprite.name.Substring(split + 1), out int index)) continue;
                if (!grouped.TryGetValue(pose, out var cels))
                {
                    cels = new();
                    grouped.Add(pose, cels);
                }
                cels.Add((index, sprite));
            }

            var clips = new Dictionary<BattleSpritePose, Sprite[]>();
            foreach (var (pose, cels) in grouped)
            {
                cels.Sort((a, b) => a.index.CompareTo(b.index));
                clips.Add(pose, cels.ConvertAll(cel => cel.sprite).ToArray());
            }
            return clips;
        }
    }
}
