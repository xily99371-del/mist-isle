using System.Collections.Generic;
using MistIsle.Creatures;
using MistIsle.Player;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    public sealed partial class ChapterInterface
    {
        private string battleBackdropKey;
        private Texture2D battleBackdrop;
        private readonly Dictionary<string, Sprite> battleActors = new Dictionary<string, Sprite>();
        private BattleSession battleArtPreparedFor;
        private static readonly BattleSpritePose[] allBattlePoses = (BattleSpritePose[])System.Enum.GetValues(typeof(BattleSpritePose));

        private const string SummitBackdrop = "BeaconSummitV1";

        private static string BattleBackdropFor(BattleKind kind, string mapId)
            => kind == BattleKind.FinalBoss ? SummitBackdrop : mapId switch
            {
                "M02" => "ForestCourtV1",
                "M03" => "TidalCourtV1",
                "M04" => "BeaconV1",
                _ => "TidewindV1"
            };

        private static Rect BattleOpponentArea(BattleKind kind) => kind switch
        {
            BattleKind.FinalBoss => new Rect(788, 144, 444, 306),
            BattleKind.Guardian => new Rect(825, 152, 400, 278),
            _ => new Rect(875, 192, 320, 238)
        };

        private void DrawBattleBackdrop(BattleKind kind)
        {
            if (Event.current.type != EventType.Repaint) return;
            string key = BattleBackdropFor(kind, DesignPackCatalog.GetMapId(Session.Progress.roomId));
            if (battleBackdropKey != key)
            {
                battleBackdropKey = key;
                battleBackdrop = Resources.Load<Texture2D>("Art/Battlefields/" + key);
            }

            // The artwork fills the window while interactive controls keep their 16:9 safe area.
            Vector2 bleed = viewportOffset / viewportScale;
            var frame = new Rect(-bleed.x, -bleed.y, Width + 2f * bleed.x, Height + 2f * bleed.y);
            if (battleBackdrop == null)
                DrawRule(frame, new Color(.055f, .12f, .17f));
            else if (key == SummitBackdrop)
            {
                // Mirror only the margins, keeping the tower, platform and actor anchors in the same camera frame.
                var uv = new Rect(-bleed.x / Width, -bleed.y / Height, frame.width / Width, frame.height / Height);
                GUI.DrawTextureWithTexCoords(frame, battleBackdrop, uv, false);
            }
            else GUI.DrawTexture(frame, battleBackdrop, ScaleMode.ScaleAndCrop, false);
        }

        private void PrepareBattleActorArt(BattleSession battle)
        {
            if (Event.current.type != EventType.Repaint || battleArtPreparedFor == battle) return;
            battleArtPreparedFor = battle;
            PrepareSpeciesFrames(battle.Wild.speciesId);
            foreach (var pet in Session.Party.Deployed)
            {
                PrepareSpeciesFrames(pet.speciesId);
                if (battle.Kind == BattleKind.FinalBoss && BattleSpriteClips.AwakenedId(pet.speciesId) is string awakenedId)
                    BattleSpriteClips.GetFrames(awakenedId, BattleSpritePose.Rest);
            }
        }

        private void PrepareSpeciesFrames(string speciesId)
        {
            // First-use texture uploads and alpha bounds measurements happen before the combat clock starts.
            foreach (var pose in allBattlePoses)
            {
                if (BattleSpriteClips.GetFrames(speciesId, pose).Length > 0) continue;
                var frame = LoadBattleSprite(speciesId, pose);
                if (frame != null) ActorVisualSizing.GetVisibleLocalBounds(frame);
            }
        }

        private int BattleFrameCount(string speciesId, BattleSpritePose pose)
            => Mathf.Max(1, BattleSpriteClips.GetFrames(speciesId, pose).Length);

        private Sprite LoadBattleSprite(string speciesId, BattleSpritePose pose, int frame = 0)
        {
            var cels = BattleSpriteClips.GetFrames(speciesId, pose);
            if (cels.Length > 0) return cels[Mathf.Clamp(frame, 0, cels.Length - 1)];

            string assetId = BattleSpriteClips.AssetId(speciesId);
            string suffix = pose switch
            {
                BattleSpritePose.Windup => "-windup",
                BattleSpritePose.Strike => "-strike",
                BattleSpritePose.Recover => "-recover",
                BattleSpritePose.Hurt => "-hurt",
                BattleSpritePose.Roll => "-roll",
                BattleSpritePose.Parry => "-parry",
                BattleSpritePose.Stagger => "-stagger",
                BattleSpritePose.Step => "-step",
                BattleSpritePose.Calm => "-calm",
                _ => ""
            };
            string key = assetId + suffix;
            if (battleActors.TryGetValue(key, out var sprite)) return sprite;

            sprite = pose == BattleSpritePose.Rest
                ? Resources.Load<Sprite>("Art/Battlefields/Actors/" + assetId) ?? GetCreatureSprite(speciesId, portrait: true)
                : Resources.Load<Sprite>("Art/Battlefields/Actions/" + key);
            battleActors[key] = sprite;
            return sprite;
        }

        private void DrawBattleSprite(string speciesId, Rect area, bool enemy, BattleSpritePose pose,
            int frame = 0, bool reversed = false)
        {
            var sprite = LoadBattleSprite(speciesId, pose, frame);
            if (sprite == null && pose == BattleSpritePose.Parry)
            {
                pose = BattleSpritePose.Windup;
                sprite = LoadBattleSprite(speciesId, pose);
            }
            if (sprite == null)
            {
                pose = BattleSpritePose.Rest;
                sprite = LoadBattleSprite(speciesId, pose);
            }
            if (sprite == null) return;

            Rect source = sprite.textureRect;
            float height = area.height * (enemy ? 1f : .76f);
            float width = area.width * (enemy ? 1f : .88f);
            bool registered = BattleSpriteClips.GetFrames(speciesId, pose).Length > 0;
            Vector2 framing = BattleSpriteClips.Framing(speciesId);
            // The pivot comes from the original frame. The drawn texture rectangle can be tightly cropped.
            Vector2 pivot = sprite.pivot - sprite.textureRectOffset;
            if (!registered)
            {
                Rect visible = ActorVisualSizing.GetVisibleLocalBounds(sprite);
                if (visible.size.x > 0f && visible.size.y > 0f)
                    source = new Rect(source.position + pivot + visible.position * sprite.pixelsPerUnit,
                        visible.size * sprite.pixelsPerUnit);
                height *= pose switch
                {
                    BattleSpritePose.Windup => .86f,
                    BattleSpritePose.Roll => .75f,
                    BattleSpritePose.Hurt => .96f,
                    BattleSpritePose.Parry => .92f,
                    BattleSpritePose.Stagger => .80f,
                    _ => 1f
                };
                framing = source.size;
                pivot = new Vector2(source.width * .5f, 0f);
            }

            float fit = Mathf.Min(width / framing.x, height / framing.y);
            float u = source.x / sprite.texture.width;
            float uSpan = source.width / sprite.texture.width;
            bool flip = enemy && (speciesId is "glowglade-warden" or "wild-01" or "wild-02" or "wild-03" or "wild-04" or "wild-05" or "wild-06")
                || reversed && !enemy;
            var uv = new Rect(flip ? u + uSpan : u, source.y / sprite.texture.height,
                flip ? -uSpan : uSpan, source.height / sprite.texture.height);
            Rect drawRect = PlaceBattleFrame(source, pivot, area, fit, flip, viewportScale, viewportOffset);
            GUI.DrawTextureWithTexCoords(drawRect, sprite.texture, uv, true);
        }

        private static Rect PlaceBattleFrame(Rect source, Vector2 pivot, Rect area, float fit, bool flip, float scale, Vector2 offset)
        {
            var size = new Vector2(Mathf.Round(source.width * fit * scale), Mathf.Round(source.height * fit * scale));
            float horizontalPivot = pivot.x / source.width;
            var pivotOnScreen = new Vector2(size.x * (flip ? 1f - horizontalPivot : horizontalPivot),
                size.y * (1f - pivot.y / source.height));
            var feetOnScreen = new Vector2(area.center.x, area.yMax) * scale + offset;
            Vector2 corner = feetOnScreen - pivotOnScreen;
            corner = new Vector2(Mathf.Round(corner.x), Mathf.Round(corner.y));
            return new Rect((corner - offset) / scale, size / scale);
        }
    }
}
