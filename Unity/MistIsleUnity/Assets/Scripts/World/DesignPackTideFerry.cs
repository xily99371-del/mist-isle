using System;
using MistIsle.Player;
using UnityEngine;

namespace MistIsle.World
{
    [DisallowMultipleComponent]
    public sealed class DesignPackTideFerry : MonoBehaviour
    {
        private const float TripSeconds = 3.2f;
        private WorldInteraction west;
        private WorldInteraction east;
        private Transform deck;
        private Rigidbody2D rider;
        private Action<bool> onDisembark;
        private Vector2 departureFoot;
        private Vector2 start;
        private Vector2 destination;
        private float elapsed;
        private bool powered;
        private bool moving;
        private bool westDocked = true;

        public bool IsRiding => rider != null;
        public bool IsMoving => moving;
        public Vector2 SafeSavePosition => departureFoot;

        internal static void Attach(Transform map, WorldInteraction westLanding, WorldInteraction eastLanding)
        {
            var host = new GameObject("M03 floating stone platform");
            host.transform.SetParent(map, false);
            var ferry = host.AddComponent<DesignPackTideFerry>();
            ferry.west = westLanding;
            ferry.east = eastLanding;
            ferry.deck = map.GetComponentInChildren<DesignPackRuinsComposition>().BuildFloatingDeck(host.transform);
            ferry.ResetAtWestBank();
        }

        internal void SetCanalOpen(bool open)
        {
            powered = open;
            if (!open) ResetAtWestBank();
            UpdatePrompts();
        }

        internal void ResetAtWestBank()
        {
            if (rider != null) ReleaseRider(departureFoot, false);
            westDocked = true;
            moving = false;
            transform.position = west.transform.position;
            if (deck != null) deck.localPosition = Vector3.zero;
            UpdatePrompts();
        }

        internal string Use(string landingId, TopDownPlayerMotor motor, Action<bool> disembarked)
        {
            bool fromWest = landingId == west.Id;
            Vector2 landing = fromWest ? west.transform.position : east.transform.position;
            if (Vector2.Distance(motor.transform.position, landing) > 2.35f) return "靠近岸边的浮台石柱再操作。";
            if (!powered) return "浮台搁浅在旧轨道上。走到潮汐神殿，让潮汐伙伴先恢复控水渠道。";
            if (moving) return "浮台正在靠岸，稍等片刻。";

            bool calling = westDocked != fromWest;
            destination = calling ? landing : (Vector2)(fromWest ? east.transform.position : west.transform.position);
            if (!calling)
            {
                var feet = motor.GetComponent<CapsuleCollider2D>();
                if (!PlayerFootprintSafety.IsClear(feet, destination, DesignPackCatalog.GetMap("M03").Bounds))
                    return "对岸暂时不能靠泊。等落脚处空出来再乘坐。";
                departureFoot = motor.transform.position;
                rider = motor.GetComponent<Rigidbody2D>();
                onDisembark = disembarked;
                motor.InputEnabled = false;
                motor.SetFacing(fromWest ? Vector2.right : Vector2.left);
                rider.linearVelocity = Vector2.zero;
                // The deck is the only safe route through the water. During this
                // short ride it owns the traveler's position and releases on dry land.
                rider.simulated = false;
                PlaceRider(landing);
            }

            start = transform.position;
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
            float progress = Mathf.Clamp01(elapsed / TripSeconds);
            Vector2 position = Vector2.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, progress));
            transform.position = position;
            if (rider != null) PlaceRider(position);
            if (progress < 1f) return;

            moving = false;
            westDocked = Vector2.Distance(destination, west.transform.position) < .01f;
            UpdatePrompts();
            if (rider != null) ReleaseRider(destination, true);
        }

        private void PlaceRider(Vector2 point)
        {
            rider.position = point;
            rider.transform.position = point;
        }

        private void ReleaseRider(Vector2 point, bool arrived)
        {
            var callback = onDisembark;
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
            moving = false;
        }

        private void UpdatePrompts()
        {
            if (west == null || east == null) return;
            if (!powered || moving)
            {
                string prompt = powered ? "等待浮台靠岸" : "漂浮平台 · 水路未恢复";
                west.SetPrompt(prompt);
                east.SetPrompt(prompt);
                return;
            }
            west.SetPrompt(westDocked ? "乘浮台去东岸" : "召回浮台到西岸");
            east.SetPrompt(westDocked ? "召回浮台到东岸" : "乘浮台去西岸");
        }
    }
}
