using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    public sealed partial class DesignPackForestComposition
    {
        internal const string MeadowId = "M02_FIREFLY_MEADOW";
        internal const string PollenId = "M02_POLLEN";
        internal const string FlowerBank = "MapDesignAdditions/ForestMeadowFlowerBankV1";
        private const string PierArt = "MapDesignAdditions/ForestSouthLanternPierV1";
        private const int StairOrder = -30973;
        private static readonly Color LanternGold = new Color(1f, .83f, .44f);

        private static float MeadowCoverage(Vector2 point)
        {
            float edge = ((point - new Vector2(21.2f, 20.8f)) / new Vector2(10.25f, 6.42f)).magnitude;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.43f, 1.22f, edge));
        }

        private void BuildSouthPass()
        {
            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var shoulders = new Batch();
            var caps = new Batch();
            Tier(shoulders, caps, new[] {
                new Vector2(32.75f, 4.67f), new Vector2(35.3f, 5.65f), new Vector2(38.35f, 5.75f),
                new Vector2(40.25f, 6.42f), new Vector2(43.08f, 6.56f)
            }, 2.6f);
            Tier(shoulders, caps, new[] {
                new Vector2(50.87f, 6.54f), new Vector2(54.07f, 6.16f), new Vector2(56.05f, 5.74f),
                new Vector2(59.32f, 5.77f), new Vector2(62.3f, 4.8f)
            }, 2.65f);
            Render("Slate retaining shoulders of the south forest entrance", shoulders, 9, -30992);
            Render("Moss over the terrace coping", caps, 9, -30991);

            var landing = new Batch();
            landing.Quad(new Vector2(43.34f, 6.35f), new Vector2(50.7f, 6.38f),
                new Vector2(51.05f, 8.54f), new Vector2(43.16f, 8.67f));
            landing.TintLast(new Color(.84f, .89f, .78f, 1f), new Color(.84f, .89f, .78f, .44f));
            landing.Quad(new Vector2(43.16f, 8.67f), new Vector2(51.05f, 8.54f),
                new Vector2(49.31f, 10.08f), new Vector2(45.28f, 10.28f));
            landing.TintLast(new Color(.84f, .89f, .78f, .44f), new Color(.84f, .89f, .78f, 0f));
            Render("Weathered limestone landing blends into the forest track", landing, 5, StairOrder - 1);
            DesignPackWorldBuilder.PlaceArt(transform, "Wide weathered south entrance stair",
                "MapDesignAdditions/CampHutStoneStairV1", new Rect(43.32f, 2.33f, 7.35f, 4.28f), lit, StairOrder);

            var westPier = new Vector2(42.55f, 6.66f);
            var eastPier = new Vector2(51.45f, 6.71f);
            AddSouthernPier(westPier, false, lit);
            AddSouthernPier(eastPier, true, lit);
            DesignPackWorldBuilder.Box(collision.transform, "Foundation-South west retaining stones",
                new Vector2(39.78f, 5.7f), new Vector2(4.7f, .9f));
            DesignPackWorldBuilder.Box(collision.transform, "Foundation-South east retaining stones",
                new Vector2(54.60f, 5.55f), new Vector2(4.9f, .9f));
            PropOnForestFloor("Southern patrol direction post", "Environment/Signpost",
                new Vector2(44.12f, 7.11f), 1.64f, lit);

            foreach (Vector2 point in new[] {
                new Vector2(34.8f, 5.91f), new Vector2(37.7f, 6.35f), new Vector2(40.2f, 6.76f),
                new Vector2(53.82f, 6.1f), new Vector2(56.1f, 6.19f), new Vector2(59.3f, 6.38f)
            })
            {
                PropOnForestFloor("Planting rooted above the southern rock face", FlowerBank, point, .95f, lit);
                PropOnForestFloor("Broad southern moss rock", "Environment/RockLarge",
                    point + new Vector2(.74f, -.23f), 1.06f, lit);
            }
        }

        private void AddSouthernPier(Vector2 foot, bool east, Material lit)
        {
            var pier = PropOnForestFloor(east ? "East ashlar lantern pier" : "West ashlar lantern pier",
                PierArt, foot, east ? 5.62f : 5.32f, lit);
            pier.flipX = east;
            DesignPackWorldBuilder.Box(collision.transform, east ? "Foundation-East lantern pier" : "Foundation-West lantern pier",
                foot + Vector2.up * .46f, new Vector2(2.06f, .93f));
            AddMeadowLight(transform, "Warm light in the forest entry lantern",
                foot + Vector2.up * 3.92f, LanternGold, 5.4f, .39f);
        }

        private void BuildFireflyMeadow()
        {
            var lit = Resources.Load<Material>("Settings/MistIsleSpriteLit");
            var banks = new[] {
                new Vector2(12.86f, 17.5f), new Vector2(13.40f, 20.05f), new Vector2(13.75f, 22.73f),
                new Vector2(15.45f, 16.63f), new Vector2(17.26f, 17.36f), new Vector2(19.13f, 16.83f),
                new Vector2(15.56f, 19.10f), new Vector2(17.99f, 19.63f), new Vector2(19.86f, 19.19f),
                new Vector2(16.41f, 21.24f), new Vector2(17.83f, 22.00f), new Vector2(20.43f, 21.52f),
                new Vector2(21.49f, 17.93f), new Vector2(16.73f, 24.34f), new Vector2(20.18f, 24.48f),
                new Vector2(22.61f, 24.24f), new Vector2(24.48f, 24.68f), new Vector2(25.69f, 20.39f),
                new Vector2(27.33f, 24.51f), new Vector2(28.19f, 21.34f), new Vector2(30.05f, 23.4f)
            };
            for (int i = 0; i < banks.Length; i++)
            {
                bool deepBank = i >= 3 && i <= 12;
                string plant = (i % 7) switch
                {
                    0 => "Environment/BushWhite",
                    1 => "MapDesignAdditions/ForestGlowFlowers",
                    5 => "Environment/FlowerBlue",
                    _ => FlowerBank
                };
                float height = deepBank ? 1.16f + .14f * (i % 3) : .62f + .13f * (i % 3);
                var bank = PropOnForestFloor(deepBank ? "Deep meadow grass and luminous stem clusters"
                    : "Low flowers lining the dry pollen route", plant, banks[i], height, lit);
                bank.flipX = i % 4 is 1 or 2;
                bank.color = Color.Lerp(new Color(.85f, .95f, 1f), Color.white, (i % 5) / 4f);
                if (deepBank)
                    PropOnForestFloor("Young leaves below the deeper flowers", "MapDesignAdditions/ForestShrub",
                        banks[i] + new Vector2(i % 2 == 0 ? -.62f : .61f, -.30f), .58f, lit);
            }

            foreach (Vector2 foot in new[] { new Vector2(13.83f, 25.2f), new Vector2(25.7f, 18.78f), new Vector2(29.32f, 25.74f) })
            {
                PropOnForestFloor("Weathered meadow edge stone", "Environment/RockLarge", foot, 1.47f, lit);
                DesignPackWorldBuilder.Box(collision.transform, "Foundation-Meadow edge boulder",
                    foot + Vector2.up * .26f, new Vector2(1.37f, .57f));
            }
            AddMeadowLight(transform, "Diffuse meadow firefly light", new Vector2(18.73f, 20.06f),
                new Color(.78f, 1f, .42f), 5.7f, .26f);
        }

        private SpriteRenderer PropOnForestFloor(string name, string path, Vector2 heightAnchor, float height, Material lit)
            => DesignPackWorldBuilder.Prop(transform, name, RequiredSprite(path), heightAnchor, height, lit).GetComponent<SpriteRenderer>();

        internal static void AttachPollenLight(GameObject visual, Vector2 worldFoot)
        {
            var glow = AddMeadowLight(visual.transform, "Gatherable firefly pollen light", Vector2.zero,
                LanternGold, 1.98f, .30f);
            glow.transform.position = worldFoot + Vector2.up * .53f;
            glow.transform.localScale = Vector3.one / Mathf.Max(.0001f, visual.transform.lossyScale.x);
        }

        private static Light2D AddMeadowLight(Transform parent, string name, Vector2 local, Color color, float radius, float intensity)
        {
            var host = new GameObject(name, typeof(Light2D));
            host.transform.SetParent(parent, false);
            host.transform.localPosition = local;
            var light = host.GetComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightInnerRadius = radius * .12f;
            light.pointLightOuterRadius = radius;
            return light;
        }
    }
}
