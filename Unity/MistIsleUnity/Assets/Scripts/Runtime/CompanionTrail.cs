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
        private readonly List<Vector2> trail = new List<Vector2>(40);
        private readonly Collider2D[] obstacles = new Collider2D[12];
        private readonly ContactFilter2D solidFilter = new ContactFilter2D { useTriggers = false };
        private GameSession session;
        private Transform leader;
        private TopDownPlayerMotor motor;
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
        private string speciesId;
        public string InstanceId { get; private set; }

        internal void Configure(GameSession game, CreatureInstance member)
        {
            session = game;
            leader = game.PlayerTransform;
            motor = leader.GetComponent<TopDownPlayerMotor>();
            if (visual == null)
            {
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
            Vector2 p = leader.position;
            Vector2 face = motor.Facing;
            var side = new Vector2(-face.y, face.x);
            bool placed = TryPlace(p - face * TrailGap) || TryPlace(p + side * TrailGap)
                || TryPlace(p - side * TrailGap) || TryPlace(p + face * TrailGap);
            if (!placed) visual.forceRenderingOff = true;
            else visual.forceRenderingOff = false;
            lastLeader = p;
            ResetPath(p);
            animator.SetMotion(face, false);
            UpdateContactShade(0f);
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
        }

        private bool Clear(Vector2 point)
        {
            if (!session.World.GetBounds(session.Progress.roomId).Contains(point)) return false;
            int count = Physics2D.OverlapCircle(point + Vector2.up * .16f, .19f, solidFilter, obstacles);
            for (int i = 0; i < count; i++)
                if (obstacles[i].transform != leader) return false;
            return true;
        }

        private void LateUpdate()
        {
            if (leader == null || !visual.enabled) return;
            Vector2 p = leader.position;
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
            stepDistance += step.magnitude;
            bool walking = step.sqrMagnitude > .000004f;
            animator.SetMotion(step, walking || airborne);
            float weight = walking ? (1f - Mathf.Cos(stepDistance * Mathf.PI * 7.5f)) * .5f : 0f;
            float lift = airborne ? .16f + .055f * Mathf.Sin(Time.time * 8f) : .022f * weight;
            float squat = airborne ? 0f : weight;
            visual.transform.localScale = new Vector3(baseScale * (1f + .046f * squat), baseScale * (1f - .055f * squat), 1f);
            visual.transform.localPosition = Vector3.up * lift;
            visual.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f);
            UpdateContactShade(lift);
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

        private void UpdateContactShade(float lift)
        {
            bool dry = session.Progress.roomId == DesignPackTravelerHut.RoomId || session.Progress.roomId == DesignPackCompanionCenter.RoomId;
            foreach (var receiver in groundReceivers)
                if (!dry && receiver.ReceivesShadowAt(transform.position)) dry = true;
            contactShade.enabled = dry && visual.enabled && !visual.forceRenderingOff;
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
            if (difference.sqrMagnitude >= PersonalSpace * PersonalSpace) return false;
            Vector2 side = new Vector2(-motor.Facing.y, motor.Facing.x);
            if (Vector2.Dot(side, difference) < 0f) side = -side;
            float movement = 5.8f * Time.deltaTime;
            if (!TryPlace(Vector2.MoveTowards(follower, player + side * TrailGap, movement)))
                TryPlace(Vector2.MoveTowards(follower, player - side * TrailGap, movement));
            ResetPath(player);
            return true;
        }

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
