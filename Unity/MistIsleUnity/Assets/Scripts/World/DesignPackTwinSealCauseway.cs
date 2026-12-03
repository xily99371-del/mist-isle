using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MistIsle.World
{
    internal sealed class DesignPackTwinSealCauseway : MonoBehaviour
    {
        private const string Art = "MapDesignAdditions/";
        private const int DeckOrder = -29914;
        private const float CameraLead = .16f;
        private const float SpanInterval = .41f;
        private const float LiftTime = .88f;
        private const float RevealTime = 3.05f;
        private static readonly Rect DeckBounds = new Rect(70.45f, 40.84f, 16.25f, 14.78f);
        private static readonly int[] SpanJoints = { 0, 270, 674, 1085, 1509, 1756 };
        private static readonly Color WetStone = new Color(.48f, .73f, .80f);
        private static readonly Color TideLight = new Color(.48f, .84f, 1f);
        private static readonly Color CrystalLight = new Color(.71f, .53f, 1f);

        private readonly List<Sprite> ownedSlices = new List<Sprite>();
        private GameObject deck, barrier;
        private Transform rising;
        private SpriteRenderer[] spans;
        private Vector3[] seatedPositions;
        private Light2D westLight, eastLight, movingLight;
        private bool tideEarned, crystalEarned, fromEast;
        private float started;
        private enum Reveal { Idle, Waiting, Raising }
        private Reveal reveal;

        internal static void Attach(Transform root, CoastalWorldLayout layout, Material lit)
        {
            var host = Child(root, "Sea wall and raised causeway between the two Seal courts");
            var causeway = host.gameObject.AddComponent<DesignPackTwinSealCauseway>();
            causeway.Build(lit);
            const string id = DesignPackRuinsGeometry.TwinSealCrossingGate;
            layout.RegisterField(id, causeway.barrier, null, causeway.deck);
            layout.RegisterTwinSealCauseway(causeway);
            layout.AddLandmark(id, (Vector2)root.position + new Vector2(78.05f, 50.15f));
        }

        private void Build(Material lit)
        {
            Transform host = transform;
            AddBank(host, lit, "Tide court", new Rect(68.64f, 45.77f, 2.74f, 1.63f),
                new Vector2(69.15f, 48.12f), new Color(.74f, .88f, .95f));
            AddBank(host, lit, "Crystal court", new Rect(85.77f, 52.44f, 3.21f, 1.60f),
                new Vector2(88.31f, 52.28f), new Color(.86f, .81f, .96f));

            deck = Child(host, "Raised Twin Seal causeway").gameObject;
            var wholeBridge = DesignPackWorldBuilder.PlaceArt(deck.transform, "Dressed masonry causeway on four sea piers",
                Art + "TwinSealCausewayV1", DeckBounds, lit, DeckOrder);
            BuildFoundations(wholeBridge, lit);
            BuildMovingSpans(wholeBridge, lit);

            westLight = DesignPackLighthouseScene.PointLight(host, "Restored Tide Seal on the western abutment",
                new Vector2(70.2f, 47.23f), TideLight, 3.1f, .19f);
            eastLight = DesignPackLighthouseScene.PointLight(host, "Restored Crystal Seal on the eastern abutment",
                new Vector2(86.72f, 54.25f), CrystalLight, 3.25f, .18f);
            movingLight = DesignPackLighthouseScene.PointLight(host, "Seal light carried over the lifting courses",
                new Vector2(70.7f, 47.18f), TideLight, 4.3f, .35f);

            const string id = DesignPackRuinsGeometry.TwinSealCrossingGate;
            barrier = Child(host, "FieldBarrier-" + id).gameObject;
            FillClosedChannel(barrier.transform);
            deck.SetActive(false);
            movingLight.gameObject.SetActive(false);
            SetSeals(false, false);
        }

        private void BuildFoundations(SpriteRenderer wholeBridge, Material lit)
        {
            Transform foundations = Child(transform, "Fixed waterline foundations");
            var footings = new[] {
                (Name: "West footing", Left: 109, Right: 362, Courses: 73),
                (Name: "West-middle footing", Left: 568, Right: 778, Courses: 83),
                (Name: "East-middle footing", Left: 986, Right: 1195, Courses: 76),
                (Name: "East footing", Left: 1416, Right: 1582, Courses: 80)
            };
            foreach (var footing in footings)
            {
                var baseStone = PlaceSlice(foundations, wholeBridge, footing.Name, footing.Left,
                    footing.Right, footing.Courses, lit, DeckOrder - 2);
                baseStone.color = new Color(.53f, .73f, .79f, .87f);
                float width = DeckBounds.width * (footing.Right - footing.Left) / SpanJoints[^1];
                float y = DeckBounds.yMin + DeckBounds.height * footing.Courses / wholeBridge.sprite.rect.height;
                float x = baseStone.transform.localPosition.x;
                // The wash sits at the tops of the partly submerged ashlar courses.
                var wash = DesignPackWorldBuilder.PlaceArt(foundations, footing.Name + " waterline",
                    Art + "LighthouseBreakerFoamV1", new Rect(x - width * .54f, y - .25f, width * 1.08f, .43f), lit, DeckOrder - 1);
                wash.color = new Color(.52f, .84f, .90f, .65f);
            }
        }

        private void BuildMovingSpans(SpriteRenderer wholeBridge, Material lit)
        {
            rising = Child(transform, "Rising causeway arches");
            spans = new SpriteRenderer[SpanJoints.Length - 1];
            seatedPositions = new Vector3[spans.Length];
            for (int i = 0; i < spans.Length; i++)
            {
                spans[i] = PlaceSlice(rising, wholeBridge, "Rising stone course " + (i + 1),
                    SpanJoints[i], SpanJoints[i + 1], (int)wholeBridge.sprite.rect.height, lit, DeckOrder);
                seatedPositions[i] = spans[i].transform.localPosition;
                spans[i].enabled = false;
            }
            rising.gameObject.SetActive(false);
        }

        private SpriteRenderer PlaceSlice(Transform parent, SpriteRenderer wholeBridge, string name,
            int left, int right, int height, Material lit, int order)
        {
            Sprite original = wholeBridge.sprite;
            Rect frame = original.rect;
            var slice = Sprite.Create(original.texture, new Rect(frame.x + left, frame.y, right - left, height),
                new Vector2(.5f, 0f), original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            slice.name = name;
            ownedSlices.Add(slice);
            var target = Child(parent, name);
            target.localPosition = new Vector3(DeckBounds.xMin + DeckBounds.width * (left + right) * .5f / frame.width, DeckBounds.yMin);
            target.localScale = wholeBridge.transform.localScale;
            var renderer = target.gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = slice;
            renderer.sharedMaterial = lit;
            renderer.sortingOrder = order;
            return renderer;
        }

        internal void SetSeals(bool tide, bool crystal)
        {
            tideEarned = tide;
            crystalEarned = crystal;
            if (reveal != Reveal.Idle && (!tide || !crystal)) Finish();
            else UpdateBankLights();
        }

        internal void Prepare(bool east)
        {
            if (!deck.activeSelf || reveal != Reveal.Idle) return;
            fromEast = east;
            reveal = Reveal.Waiting;
            deck.SetActive(false);
            barrier.SetActive(true);
            UpdateBankLights();
        }

        internal void Play()
        {
            if (reveal != Reveal.Waiting) return;
            started = Time.unscaledTime;
            reveal = Reveal.Raising;
            rising.gameObject.SetActive(true);
            movingLight.gameObject.SetActive(true);
            movingLight.intensity = 0f;
            UpdateBankLights();
        }

        private void UpdateBankLights()
        {
            westLight.gameObject.SetActive(tideEarned && (reveal != Reveal.Waiting || fromEast));
            eastLight.gameObject.SetActive(crystalEarned && (reveal != Reveal.Waiting || !fromEast));
        }

        private void Update()
        {
            if (reveal != Reveal.Raising) return;
            float elapsed = Time.unscaledTime - started;
            if (elapsed >= RevealTime)
            {
                Finish();
                return;
            }
            for (int i = 0; i < spans.Length; i++)
            {
                int step = fromEast ? spans.Length - 1 - i : i;
                float local = (elapsed - CameraLead - step * SpanInterval) / LiftTime;
                var span = spans[i];
                span.enabled = local > 0f;
                if (!span.enabled) continue;
                float lift = Mathf.SmoothStep(0f, 1f, local);
                span.transform.localPosition = seatedPositions[i] + Vector3.down * (1.10f * (1f - lift));
                var color = Color.Lerp(WetStone, Color.white, lift);
                color.a = Mathf.SmoothStep(0f, 1f, local * 2.15f);
                span.color = color;
            }
            float along = Mathf.Clamp01((elapsed - CameraLead) / (SpanInterval * (spans.Length - 1) + .46f));
            float eastward = fromEast ? 1f - along : along;
            movingLight.transform.localPosition = Vector2.Lerp(new Vector2(70.7f, 47.18f), new Vector2(86.4f, 53.8f), eastward);
            movingLight.color = Color.Lerp(TideLight, CrystalLight, eastward);
            movingLight.intensity = .40f * Mathf.Sin(along * Mathf.PI);
        }

        internal void Finish()
        {
            if (reveal == Reveal.Idle) return;
            reveal = Reveal.Idle;
            rising.gameObject.SetActive(false);
            foreach (var span in spans) span.enabled = false;
            movingLight.gameObject.SetActive(false);
            bool open = tideEarned && crystalEarned;
            deck.SetActive(open);
            barrier.SetActive(!open);
            UpdateBankLights();
        }

        private void OnDestroy()
        {
            foreach (var slice in ownedSlices)
            {
                if (Application.isPlaying) Destroy(slice);
                else DestroyImmediate(slice);
            }
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static void AddBank(Transform host, Material lit, string name,
            Rect landing, Vector2 marker, Color tint)
        {
            var stone = DesignPackWorldBuilder.PlaceArt(host, name + " recessed landing", Art + "TidewindCacheTerraceV1",
                landing, lit, DeckOrder - 1);
            stone.color = tint;
            var sign = DesignPackWorldBuilder.PlaceArt(host, name + " monumental causeway pier", Art + "FerryMooringPierV1",
                new Rect(marker.x - .60f, marker.y, 1.20f, 3.4f), lit, Mathf.RoundToInt(-(host.position.y + marker.y) * 100f));
            sign.color = tint;
            DesignPackWorldBuilder.Box(host, "Foundation-" + name + " causeway pier", marker + Vector2.up * .22f,
                new Vector2(.88f, .43f));
        }

        private static void FillClosedChannel(Transform parent)
        {
            // Keep the channel wet and close the solid tilemap's gap while the causeway is still sealed.
            RectInt cells = DesignPackRuinsGeometry.TwinSealCrossingTiles;
            for (int x = cells.xMin; x < cells.xMax; x++)
            {
                int bottom = cells.yMax;
                int top = cells.yMin;
                for (int y = cells.yMin; y < cells.yMax; y++)
                {
                    if (!DesignPackRuinsGeometry.TwinSealDeckCell(new Vector2Int(x, y))) continue;
                    bottom = Mathf.Min(bottom, y);
                    top = y + 1;
                }
                if (bottom < top)
                    DesignPackWorldBuilder.Box(parent, "Closed channel below the raised deck", new Vector2(x + .5f, (bottom + top) * .5f),
                        new Vector2(1f, top - bottom));
            }
        }
    }
}
