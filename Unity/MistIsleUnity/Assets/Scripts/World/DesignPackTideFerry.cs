using System;
using MistIsle.Player;
using UnityEngine;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    public sealed class DesignPackTideFerry : MonoBehaviour
    {
        private const float TripSeconds = 3.2f;
        private const float LandingWalkSpeed = 5.4f;
        private WorldInteraction west;
        private WorldInteraction east;
        private DesignPackRuinsComposition scenery;
        private Transform deck;
        private Transform wake;
        private Rigidbody2D rider;
        private TravelerPresentation traveler;
        private Action<bool> onDisembark;
        private Vector2 departureFoot;
        private Vector2 departurePier;
        private Vector2 start;
        private Vector2 destination;
        private float elapsed;
        private float boardSeconds;
        private bool powered;
        private bool moving;
        private bool westDocked = true;
        private bool destinationIsWest;

        public bool IsRiding => rider != null;
        public bool IsMoving => moving;
        internal bool IsDockedAtWest => !moving && westDocked;
        public Vector2 SafeSavePosition => departureFoot;
        internal bool WalkingAtQuay { get; private set; }

        private Vector2 Pier(bool atWest) => atWest ? west.transform.position : east.transform.position;
        private Vector2 Berth(bool atWest) => transform.parent.TransformPoint(atWest
            ? DesignPackRuinsGeometry.WestFerryBerth : DesignPackRuinsGeometry.EastFerryBerth);

        internal bool TryGetCompanionDeckPose(out Vector2 shore, out Vector2 seat, out Vector2 facing, out float verticalBob)
        {
            shore = departureFoot;
            facing = destination.x > start.x ? Vector2.right : Vector2.left;
            Vector2 lead = rider == null ? (Vector2)transform.position : rider.position;
            seat = lead - facing * 1.06f + Vector2.down * .30f;
            verticalBob = deck.localPosition.y;
            return IsRiding;
        }

        internal static void Attach(Transform map, WorldInteraction westLanding, WorldInteraction eastLanding)
        {
            var host = new GameObject("M03 floating stone platform");
            host.transform.SetParent(map, false);
            var ferry = host.AddComponent<DesignPackTideFerry>();
            ferry.west = westLanding;
            ferry.east = eastLanding;
            ferry.scenery = map.GetComponentInChildren<DesignPackRuinsComposition>();
            ferry.deck = ferry.scenery.BuildFloatingDeck(host.transform, out ferry.wake);
            ferry.ResetAtWestBank();
        }

        internal void SetCanalOpen(bool open)
        {
            powered = open;
            scenery.ShowQuayWaterLevel(open);
            if (!open) ResetAtWestBank();
            UpdatePrompts();
        }

        internal void ResetAtWestBank()
        {
            if (rider != null) ReleaseRider(departureFoot, false);
            westDocked = true;
            moving = false;
            transform.position = Berth(true);
            if (deck != null) deck.localPosition = Vector3.zero;
            if (wake != null) wake.gameObject.SetActive(false);
            UpdatePrompts();
        }

        internal string Use(string landingId, TopDownPlayerMotor motor, Action<bool> disembarked)
        {
            bool fromWest = landingId == west.Id;
            Vector2 landing = Pier(fromWest);
            if (Vector2.Distance(motor.transform.position, landing) > 2.35f) return "靠近岸边的浮台石柱再操作。";
            if (!powered) return "浮台搁浅，水位高过靠泊刻度。往西北找控水台，请潮汐伙伴调水。";
            if (moving) return "浮台正在靠岸，稍等片刻。";

            bool calling = westDocked != fromWest;
            destinationIsWest = calling ? fromWest : !fromWest;
            start = transform.position;
            destination = Berth(destinationIsWest);
            boardSeconds = 0f;
            if (!calling)
            {
                var feet = motor.GetComponent<CapsuleCollider2D>();
                Rect bounds = DesignPackCatalog.GetMap("M03").Bounds;
                if (!PlayerFootprintSafety.IsClear(feet, Pier(destinationIsWest), bounds))
                    return "对岸暂时不能靠泊。等落脚处空出来再乘坐。";
                departureFoot = motor.transform.position;
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(departureFoot, landing) / .25f));
                for (int step = 1; step <= steps; step++)
                    if (!PlayerFootprintSafety.IsClear(feet, Vector2.Lerp(departureFoot, landing, (float)step / steps), bounds))
                        return "石栏挡住了去路。绕到两道石栏之间，从短阶上浮台。";
                departurePier = landing;
                boardSeconds = (Vector2.Distance(departureFoot, landing) + Vector2.Distance(landing, start)) / LandingWalkSpeed;
                rider = motor.GetComponent<Rigidbody2D>();
                traveler = motor.GetComponent<TravelerPresentation>();
                onDisembark = disembarked;
                motor.InputEnabled = false;
                motor.SetFacing(fromWest ? Vector2.right : Vector2.left);
                rider.linearVelocity = Vector2.zero;
                // The deck is the only safe route through the water. During this
                // short ride it owns the traveler's position and releases on dry land.
                rider.simulated = false;
                SetLandingSteps(true);
            }

            elapsed = 0f;
            moving = true;
            UpdatePrompts();
            return calling ? "回水拉动浮台，正在靠向这边。" : "踏上浮台，顺水横渡。";
        }

        private void Update()
        {
            if (deck != null)
                deck.localPosition = Vector3.up * (powered ? Mathf.Sin(Time.time * 2.2f) * .045f : 0f);
            if (!moving) return;

            elapsed += Time.deltaTime;
            if (rider != null && elapsed < boardSeconds)
            {
                float walked = elapsed * LandingWalkSpeed;
                float toPier = Vector2.Distance(departureFoot, departurePier);
                PlaceRider(walked < toPier ? Vector2.MoveTowards(departureFoot, departurePier, walked)
                    : Vector2.MoveTowards(departurePier, start, walked - toPier));
                return;
            }
            float progress = Mathf.Clamp01((elapsed - boardSeconds) / TripSeconds);
            Vector2 position = Vector2.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, progress));
            transform.position = position;
            wake.gameObject.SetActive(progress < 1f);
            float wakeLength = Mathf.Lerp(.38f, 1f, Mathf.Sin(progress * Mathf.PI));
            wake.localScale = new Vector3(Mathf.Sign(destination.x - start.x) * wakeLength, 1f, 1f);
            scenery.ShowFerrySignal(powered, moving, westDocked);
            if (progress < 1f)
            {
                SetLandingSteps(false);
                if (rider != null) PlaceRider(position);
                return;
            }
            if (rider != null)
            {
                SetLandingSteps(true);
                Vector2 landing = Pier(destinationIsWest);
                Vector2 foot = Vector2.MoveTowards(destination, landing, (elapsed - boardSeconds - TripSeconds) * LandingWalkSpeed);
                PlaceRider(foot);
                if (foot != landing) return;
            }

            moving = false;
            westDocked = destinationIsWest;
            UpdatePrompts();
            if (rider != null) ReleaseRider(Pier(destinationIsWest), true);
        }

        private void SetLandingSteps(bool walking)
        {
            WalkingAtQuay = walking;
            if (traveler != null) traveler.GuidedSteps = walking;
        }

        private void PlaceRider(Vector2 point)
        {
            rider.position = point;
            rider.transform.position = point;
        }

        private void ReleaseRider(Vector2 point, bool arrived)
        {
            var callback = onDisembark;
            SetLandingSteps(false);
            traveler = null;
            PlaceRider(point);
            rider.simulated = true;
            rider = null;
            onDisembark = null;
            Physics2D.SyncTransforms();
            callback?.Invoke(arrived);
        }

        private void OnDisable()
        {
            if (rider != null) ReleaseRider(departureFoot, false);
            if (moving && transform.parent != null) transform.position = Berth(westDocked);
            moving = false;
            if (wake != null) wake.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (deck != null) UpdatePrompts();
        }

        private void UpdatePrompts()
        {
            if (west == null || east == null) return;
            scenery.ShowFerrySignal(powered, moving, westDocked);
            if (!powered || moving)
            {
                string prompt = powered ? "等待浮台靠岸" : "漂浮平台 · 水位过高";
                west.SetPrompt(prompt);
                east.SetPrompt(prompt);
                return;
            }
            west.SetPrompt(westDocked ? "乘浮台去东岸" : "召回浮台到西岸");
            east.SetPrompt(westDocked ? "召回浮台到东岸" : "乘浮台去西岸");
        }
    }
}
