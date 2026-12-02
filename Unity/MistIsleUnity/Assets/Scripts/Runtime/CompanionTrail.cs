using System.Collections.Generic;
using MistIsle.Creatures;
using MistIsle.Player;
using MistIsle.World;
using UnityEngine;

namespace MistIsle.Runtime
{
    /// <summary>Follows the traveler's recent footpath with a maintained distance and independent locomotion.</summary>
    [DefaultExecutionOrder(-20)]
    public sealed class CompanionTrail : MonoBehaviour
    {
        public const float TrailGap = 1.58f;
        private const float PersonalSpace = 1.16f;
        private const float RecoveredSpace = 1.34f;
        private const float FootRadius = .19f;
        private static readonly Vector2 FootCenter = Vector2.up * .16f;
        private static readonly Vector2[] RetreatAngles = {
            Vector2.right, new Vector2(.7071f, .7071f), new Vector2(.7071f, -.7071f), Vector2.up, Vector2.down
        };
        private const float BoardSeconds = .29f;
        private const float DisembarkSeconds = .34f;
        private enum FerryPhase { None, Boarding, Aboard, WaitingOnShore, Disembarking }
        private readonly List<Vector2> trail = new List<Vector2>(40);
        private readonly Collider2D[] obstacles = new Collider2D[12];
        private readonly RaycastHit2D[] sweepHits = new RaycastHit2D[12];
        private readonly ContactFilter2D solidFilter = new ContactFilter2D { useTriggers = false };
        private GameSession session;
        private Transform leader;
        private TopDownPlayerMotor motor;
        private DesignPackTideFerry ferry;
        private SpriteRenderer visual;
        private SpriteFrameAnimator animator;
        private MeshRenderer contactShade;
        private Mesh shadeMesh;
        private Material shadeMaterial;
        private DesignPackGrounding[] groundReceivers;
        private float shadeWidth;
        private bool airborne;
        private Vector2 lastSample, lastLeader;
        private float stepDistance, baseScale, speed, blocked;
        private bool yieldingSpace;
        private Vector2 refuge;
        private FerryPhase ferryPhase;
        private float ferryPhaseStarted;
        private float ferryExitSide;
        private Vector2 ferryStepFrom, ferryExitFoot, ferryFacing;
        private string speciesId;
        public string InstanceId { get; private set; }

        internal void Configure(GameSession game, CreatureInstance member)
        {
            session = game;
            leader = game.PlayerTransform;
            motor = leader.GetComponent<TopDownPlayerMotor>();
            if (visual == null)
            {
                ferry = game.GetComponentInChildren<DesignPackTideFerry>(true);
                var body = new GameObject("Companion pixel body", typeof(SpriteRenderer));
                body.transform.SetParent(transform, false);
                visual = body.GetComponent<SpriteRenderer>();
                visual.sharedMaterial = Resources.Load<Material>("Settings/MistIsleSpriteLit");
                animator = gameObject.AddComponent<SpriteFrameAnimator>();
                groundReceivers = game.GetComponentsInChildren<DesignPackGrounding>();
                BuildContactShade();
            }
            if (InstanceId == member.instanceId && speciesId == member.speciesId) return;
            InstanceId = member.instanceId;
            speciesId = member.speciesId;
            airborne = speciesId == "wild-02" || speciesId == "wild-04" || speciesId == "wild-06" || speciesId == "wild-11";
            var frames = CreatureWorldPixels.Frames(member.speciesId);
            visual.enabled = frames.Length == 12;
            if (visual.enabled)
            {
                float height = member.evolutionStage > 0 ? 1.13f : .95f;
                var visible = ActorVisualSizing.GetVisibleLocalBounds(frames[0]);
                baseScale = height / visible.height;
                shadeWidth = Mathf.Clamp(visible.width * baseScale * .84f, .55f, 1.22f);
                animator.Configure(visual, frames, 3, 8.8f, false);
            }
            Snap();
        }

        public void Snap()
        {
            if (leader == null) return;
            ferryPhase = FerryPhase.None;
            Vector2 p = leader.position;
            Vector2 face = motor.Facing;
            var side = new Vector2(-face.y, face.x);
            bool placed = TrySnapAt(p, p - face * TrailGap) || TrySnapAt(p, p + side * TrailGap)
                || TrySnapAt(p, p - side * TrailGap) || TrySnapAt(p, p + face * TrailGap)
                || TrySnapAt(p, p - face * RecoveredSpace) || TrySnapAt(p, p + face * RecoveredSpace);
            if (!placed) visual.forceRenderingOff = true;
            else visual.forceRenderingOff = false;
            lastLeader = p;
            ResetPath(p);
            animator.SetMotion(face, false);
            UpdateContactShade(0f);
        }

        private bool TrySnapAt(Vector2 player, Vector2 point)
        {
            if (!CanTravel(player, point)) return false;
            transform.position = point;
            return true;
        }

        private bool TryPlace(Vector2 point)
        {
            if (!Clear(point)) return false;
            transform.position = point;
            return true;
        }

        private void ResetPath(Vector2 position)
        {
            trail.Clear();
            trail.Add(position);
            lastSample = position;
            speed = blocked = stepDistance = 0f;
            yieldingSpace = false;
        }

        private bool Clear(Vector2 point)
        {
            if (!session.World.GetBounds(session.Progress.roomId).Contains(point)) return false;
            int count = Physics2D.OverlapCircle(point + FootCenter, FootRadius, solidFilter, obstacles);
            for (int i = 0; i < count; i++)
                if (obstacles[i].transform != leader) return false;
            return true;
        }

        private bool CanTravel(Vector2 from, Vector2 to)
        {
            if (!Clear(to)) return false;
            Vector2 displacement = to - from;
            float distance = displacement.magnitude;
            if (distance < .001f) return true;
            int count = Physics2D.CircleCast(from + FootCenter, FootRadius, displacement / distance, solidFilter, sweepHits, distance);
            for (int i = 0; i < count; i++)
                if (sweepHits[i].collider.transform != leader) return false;
            return true;
        }

        private void LateUpdate()
        {
            if (leader == null || !visual.enabled) return;
            Vector2 p = leader.position;
            if (UpdateFerry(p)) return;
            if (visual.forceRenderingOff || (p - lastLeader).sqrMagnitude > 9f)
            { Snap(); return; }
            lastLeader = p;
            if ((p - lastSample).sqrMagnitude >= .0324f)
            {
                trail.Add(p);
                lastSample = p;
                if (trail.Count > 40) trail.RemoveAt(0);
            }

            Vector2 start = transform.position;
            if (!GiveSpace(start, p)) FollowPath(p);
            Vector2 step = (Vector2)transform.position - start;
            PresentMotion(step, step.magnitude, step.sqrMagnitude > .000004f);
        }

        private bool UpdateFerry(Vector2 traveler)
        {
            if (session.Progress.roomId == "tidal-0" && ferry != null
                && ferry.TryGetCompanionDeckPose(out Vector2 departure, out Vector2 seat, out Vector2 facing, out float bob))
            {
                if (ferryPhase == FerryPhase.None || ferryPhase == FerryPhase.Disembarking)
                    BeginBoarding(departure, seat, facing);
                lastLeader = traveler;
                if (ferryPhase == FerryPhase.WaitingOnShore) return true;
                float progress = Mathf.Clamp01((Time.time - ferryPhaseStarted) / BoardSeconds);
                if (progress >= 1f) ferryPhase = FerryPhase.Aboard;
                Vector2 point = Vector2.Lerp(ferryStepFrom, seat, Mathf.SmoothStep(0f, 1f, progress));
                Vector2 boardStep = point - (Vector2)transform.position;
                bool boarding = ferryPhase == FerryPhase.Boarding || ferry.WalkingAtQuay;
                transform.position = point;
                PresentMotion(boarding ? boardStep : ferryFacing, boardStep.magnitude, boarding, bob * progress, true);
                return true;
            }

            if (ferryPhase == FerryPhase.None) return false;
            if (ferryPhase == FerryPhase.WaitingOnShore || session.Progress.roomId != "tidal-0"
                || (traveler - lastLeader).sqrMagnitude > 4f)
            {
                Snap();
                return true;
            }

            if (ferryPhase != FerryPhase.Disembarking && !BeginDisembark(traveler))
            {
                Snap();
                return true;
            }

            lastLeader = traveler;
            float exit = Mathf.Clamp01((Time.time - ferryPhaseStarted) / DisembarkSeconds);
            float exitProgress = Mathf.SmoothStep(0f, 1f, exit);
            Vector2 foot = Vector2.Lerp(ferryStepFrom, ferryExitFoot, exitProgress)
                + Vector2.up * (ferryExitSide * .86f * Mathf.Sin(exitProgress * Mathf.PI));
            Vector2 step = foot - (Vector2)transform.position;
            transform.position = foot;
            PresentMotion(step, step.magnitude, exit < 1f, onDeck: exit < .5f);
            if (exit < 1f) return true;
            ferryPhase = FerryPhase.None;
            ResetPath(traveler);
            return true;
        }

        private void BeginBoarding(Vector2 departure, Vector2 seat, Vector2 facing)
        {
            ferryStepFrom = transform.position;
            ferryFacing = facing;
            ferryPhaseStarted = Time.time;
            bool canBoard = !visual.forceRenderingOff && Vector2.Distance(ferryStepFrom, departure) <= 2.65f
                && Vector2.Distance(ferryStepFrom, seat) <= 3.3f && Clear(ferryStepFrom);
            ferryPhase = canBoard ? FerryPhase.Boarding : FerryPhase.WaitingOnShore;
            if (!canBoard) PresentMotion(ferryFacing, 0f, false);
        }

        private bool BeginDisembark(Vector2 traveler)
        {
            Vector2 bank = traveler + ferryFacing * TrailGap;
            ferryExitSide = Mathf.Sign(transform.position.y - traveler.y);
            ferryExitFoot = bank + Vector2.up * (.60f * ferryExitSide);
            if (!Clear(ferryExitFoot))
            {
                ferryExitSide = -ferryExitSide;
                ferryExitFoot = bank + Vector2.up * (.60f * ferryExitSide);
            }
            if (!Clear(ferryExitFoot)) return false;
            ferryStepFrom = transform.position;
            ferryPhaseStarted = Time.time;
            ferryPhase = FerryPhase.Disembarking;
            return true;
        }

        private void PresentMotion(Vector2 facing, float distance, bool walking, float bob = 0f, bool onDeck = false)
        {
            stepDistance += distance;
            animator.SetMotion(facing, walking || airborne);
            float weight = walking ? (1f - Mathf.Cos(stepDistance * Mathf.PI * 7.5f)) * .5f : 0f;
            float lift = airborne ? .16f + .055f * Mathf.Sin(Time.time * 8f) : .022f * weight;
            float squat = airborne ? 0f : weight;
            visual.transform.localScale = new Vector3(baseScale * (1f + .046f * squat), baseScale * (1f - .055f * squat), 1f);
            visual.transform.localPosition = Vector3.up * (lift + bob);
            visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
            UpdateContactShade(lift, onDeck ? bob : 0f, onDeck);
        }

        private void BuildContactShade()
        {
            var shader = Resources.Load<Shader>("Art/MapDesignAdditions/RuinsMasonry");
            shadeMaterial = new Material(shader) { name = "Companion ground contact" };
            shadeMaterial.SetFloat("_Mode", 13f);
            var geometry = new DesignPackSurfaceMesh();
            geometry.Rect(new Rect(-.5f, -.15f, 1f, .30f), new Color(.13f, .18f, .17f, .38f));
            shadeMesh = geometry.Create("Companion's shadow receiver footprint");
            var shadow = new GameObject("Companion ground contact", typeof(MeshFilter), typeof(MeshRenderer));
            shadow.transform.SetParent(transform, false);
            shadow.transform.localPosition = new Vector3(.045f, .06f, 0f);
            shadow.GetComponent<MeshFilter>().sharedMesh = shadeMesh;
            contactShade = shadow.GetComponent<MeshRenderer>();
            contactShade.sharedMaterial = shadeMaterial;
            contactShade.sortingOrder = -29818;
        }

        private void UpdateContactShade(float lift, float bob = 0f, bool onDeck = false)
        {
            bool dry = onDeck || session.Progress.roomId == DesignPackTravelerHut.RoomId || session.Progress.roomId == DesignPackCompanionCenter.RoomId;
            foreach (var receiver in groundReceivers)
                if (!dry && receiver.ReceivesShadowAt(transform.position)) dry = true;
            contactShade.enabled = dry && visual.enabled && !visual.forceRenderingOff;
            contactShade.transform.localPosition = new Vector3(.045f, .06f + bob, 0f);
            float width = shadeWidth * (1f - lift * .68f);
            contactShade.transform.localScale = new Vector3(width, (1f - lift * .52f) * .96f, 1f);
        }

        private void OnDestroy()
        {
            if (shadeMesh != null) Destroy(shadeMesh);
            if (shadeMaterial != null) Destroy(shadeMaterial);
        }

        private bool GiveSpace(Vector2 follower, Vector2 player)
        {
            Vector2 difference = follower - player;
            float threshold = yieldingSpace ? RecoveredSpace : PersonalSpace;
            if (difference.sqrMagnitude >= threshold * threshold)
            {
                if (yieldingSpace) ResetPath(player);
                return false;
            }

            bool findRefuge = !yieldingSpace || !IsReachableRefuge(follower, player, refuge);
            if (!yieldingSpace)
            {
                yieldingSpace = true;
                speed = blocked = 0f;
            }
            // Commit to a whole reachable step away before walking. A partial sidestep
            // into a stair cheek can leave the companion pinned against the traveler.
            if (findRefuge && !FindRefuge(follower, player))
            {
                blocked += Time.deltaTime;
                if (blocked > .35f) Snap();
                return true;
            }

            float movement = 5.8f * Time.deltaTime;
            if (TryPlace(Vector2.MoveTowards(follower, refuge, movement))) blocked = 0f;
            return true;
        }

        private bool FindRefuge(Vector2 follower, Vector2 player)
        {
            Vector2 away = follower - player;
            away = away.sqrMagnitude >= .01f ? away.normalized : -motor.Facing;
            Vector2 side = new Vector2(-away.y, away.x);
            foreach (var angle in RetreatAngles)
            {
                Vector2 direction = away * angle.x + side * angle.y;
                Vector2 target = player + direction * TrailGap;
                if (!IsReachableRefuge(follower, player, target)) continue;
                refuge = target;
                return true;
            }
            return false;
        }

        private bool IsReachableRefuge(Vector2 follower, Vector2 player, Vector2 target)
            => (target - player).sqrMagnitude > RecoveredSpace * RecoveredSpace
                && Vector2.Dot(target - follower, follower - player) >= -.01f
                && CanTravel(follower, target);

        private void FollowPath(Vector2 player)
        {
            Vector2 start = transform.position;
            float distance = Vector2.Distance(start, trail[0]) + Vector2.Distance(trail[trail.Count - 1], player);
            for (int i = 1; i < trail.Count; i++) distance += Vector2.Distance(trail[i - 1], trail[i]);
            float excess = Mathf.Max(0f, distance - TrailGap);
            speed = Mathf.MoveTowards(speed, Mathf.Min(5.5f, excess * 14f), Time.deltaTime * 25f);
            float remaining = Mathf.Min(excess, speed * Time.deltaTime);
            while (remaining > .0001f && trail.Count > 0)
            {
                Vector2 here = transform.position;
                Vector2 next = Vector2.MoveTowards(here, trail[0], remaining);
                if ((next - player).sqrMagnitude < PersonalSpace * PersonalSpace) break;
                if (!TryPlace(next)) { blocked += Time.deltaTime; break; }
                blocked = 0f;
                remaining -= Vector2.Distance(here, next);
                if ((next - trail[0]).sqrMagnitude > .000001f || trail.Count == 1) break;
                trail.RemoveAt(0);
            }
            if (blocked > .45f && (start - player).sqrMagnitude > 5.3f) Snap();
        }
    }
}
