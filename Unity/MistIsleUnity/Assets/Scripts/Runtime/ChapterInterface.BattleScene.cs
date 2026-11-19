using System.Collections.Generic;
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

        private void DrawBattleSprite(string speciesId, Rect area, bool enemy)
        {
            if (!battleActors.TryGetValue(speciesId, out var sprite))
            {
                string assetId = speciesId == "final-boss" ? "lighthouse-warden" : speciesId;
                sprite = Resources.Load<Sprite>("Art/Battlefields/Actors/" + assetId)
                    ?? GetCreatureSprite(speciesId, portrait: true);
                battleActors[speciesId] = sprite;
            }
            if (sprite == null) return;

            Rect source = sprite.textureRect;
            Rect visible = ActorVisualSizing.GetVisibleLocalBounds(sprite);
            if (visible.size.x > 0f && visible.size.y > 0f)
                source = new Rect(source.position + sprite.pivot + visible.position * sprite.pixelsPerUnit,
                    visible.size * sprite.pixelsPerUnit);

            float height = area.height * (enemy ? 1f : .76f);
            float width = area.width * (enemy ? 1f : .88f);
            float fit = Mathf.Min(width / source.width, height / source.height);
            var size = new Vector2(Mathf.Round(source.width * fit * viewportScale),
                Mathf.Round(source.height * fit * viewportScale)) / viewportScale;
            var topLeft = new Vector2(area.center.x - size.x * .5f, area.yMax - size.y);
            Vector2 pixelPosition = topLeft * viewportScale + viewportOffset;
            pixelPosition = new Vector2(Mathf.Round(pixelPosition.x), Mathf.Round(pixelPosition.y));
            topLeft = (pixelPosition - viewportOffset) / viewportScale;

            float u = source.x / sprite.texture.width;
            float uSpan = source.width / sprite.texture.width;
            bool flip = speciesId == "glowglade-warden" && enemy;
            var uv = new Rect(flip ? u + uSpan : u, source.y / sprite.texture.height,
                flip ? -uSpan : uSpan, source.height / sprite.texture.height);
            GUI.DrawTextureWithTexCoords(new Rect(topLeft, size), sprite.texture, uv, true);
        }
    }
}
