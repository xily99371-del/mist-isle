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

        private void DrawBattleBackdrop()
        {
            if (Event.current.type != EventType.Repaint) return;
            string mapId = DesignPackCatalog.GetMapId(Session.Progress.roomId);
            string key = mapId switch
            {
                "M02" => "ForestCourtV1",
                "M03" => "TidalCourtV1",
                "M04" => "BeaconV1",
                _ => "TidewindV1"
            };
            if (battleBackdropKey != key)
            {
                battleBackdropKey = key;
                battleBackdrop = Resources.Load<Texture2D>("Art/Battlefields/" + key);
            }

            // The artwork fills the window while interactive controls keep their 16:9 safe area.
            Vector2 bleed = viewportOffset / viewportScale;
            var frame = new Rect(-bleed.x, -bleed.y, Width + 2f * bleed.x, Height + 2f * bleed.y);
            if (battleBackdrop != null)
                GUI.DrawTexture(frame, battleBackdrop, ScaleMode.ScaleAndCrop, false);
            else
                DrawRule(frame, new Color(.055f, .12f, .17f));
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
            float feet = sprite.pivot.y;
            if (!registered)
            {
                Rect visible = ActorVisualSizing.GetVisibleLocalBounds(sprite);
                if (visible.size.x > 0f && visible.size.y > 0f)
                    source = new Rect(source.position + sprite.pivot + visible.position * sprite.pixelsPerUnit,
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
                feet = 0f;
            }

            float fit = Mathf.Min(width / framing.x, height / framing.y);
            var size = new Vector2(Mathf.Round(source.width * fit * viewportScale),
                Mathf.Round(source.height * fit * viewportScale)) / viewportScale;
            var topLeft = new Vector2(area.center.x - size.x * .5f,
                area.yMax - size.y * (1f - feet / source.height));
            Vector2 pixelPosition = topLeft * viewportScale + viewportOffset;
            pixelPosition = new Vector2(Mathf.Round(pixelPosition.x), Mathf.Round(pixelPosition.y));
            topLeft = (pixelPosition - viewportOffset) / viewportScale;

            float u = source.x / sprite.texture.width;
            float uSpan = source.width / sprite.texture.width;
            bool flip = enemy && (speciesId is "glowglade-warden" or "wild-01" or "wild-02" or "wild-03" or "wild-04" or "wild-05" or "wild-06")
                || reversed && !enemy;
            var uv = new Rect(flip ? u + uSpan : u, source.y / sprite.texture.height,
                flip ? -uSpan : uSpan, source.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(new Rect(topLeft, size), sprite.texture, uv, true);
        }
    }
}
