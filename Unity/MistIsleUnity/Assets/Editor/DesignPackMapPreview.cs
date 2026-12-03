#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MistIsle.Creatures;
using MistIsle.Player;
using MistIsle.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace MistIsle.Editor
{
    /// <summary>Offscreen map inspection; deliberately makes no claims about game UI or manual play.</summary>
    public static class DesignPackMapPreview
    {
        [MenuItem("Mist Isle/Preview Design Pack Maps (World Only)")]
        public static void Capture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Map preview requires Edit Mode.");
            var original = SceneManager.GetActiveScene(); Scene scene = default;
            var previousTiles = new HashSet<Tile>(Resources.FindObjectsOfTypeAll<Tile>());
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Captures", "DesignPack")); Directory.CreateDirectory(directory);
            try {
                scene = EditorSceneManager.NewPreviewScene();
                var root = new GameObject("DesignPackWorldOnlyPreview"); SceneManager.MoveGameObjectToScene(root, scene);
                var layout = DesignPackWorldBuilder.Build(root.transform, (_, __) => { }, id =>
                    DesignPackCatalog.TryGetInteraction(id, out var node) && !string.IsNullOrEmpty(node.RequiredFieldId));
                layout.SetActorVisible("final-boss", false);
                layout.SetActorVisible("lighthouse-warden", false);
                var daylight = new GameObject("PreviewDaylight", typeof(Light2D)); SceneManager.MoveGameObjectToScene(daylight, scene);
                daylight.GetComponent<Light2D>().lightType = Light2D.LightType.Global; daylight.GetComponent<Light2D>().intensity = 1f;
                var camera = new GameObject("MapPreviewCamera", typeof(Camera)).GetComponent<Camera>(); SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.scene = scene; camera.enabled = false; camera.orthographic = true;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.08f, .16f, .21f);
                camera.transparencySortMode = TransparencySortMode.CustomAxis; camera.transparencySortAxis = Vector3.up;
                camera.GetUniversalAdditionalCameraData().SetRenderer(0);
                foreach (var map in DesignPackCatalog.Maps) {
                    camera.orthographicSize = map.Height * .5f; camera.aspect = (float)map.Width / map.Height;
                    camera.transform.position = new Vector3(map.Bounds.center.x, map.Bounds.center.y, -10f);
                    Save(camera, map.Width * 16, map.Height * 16, Path.Combine(directory, map.Id + "-world-only.png"));
                }
                camera.aspect = 16f / 9f;
                camera.orthographicSize = 6.1f;
                camera.transform.position = new Vector3(12.1f, 6.2f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-south-landing-world-only.png"));
                camera.orthographicSize = 5.6f;
                camera.transform.position = new Vector3(12.7f, 10.05f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-sand-ramp-world-only.png"));
                camera.orthographicSize = 7.2f;
                camera.transform.position = new Vector3(13f, 8.8f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-western-cove-banks-world-only.png"));
                camera.orthographicSize = 6.1f;
                camera.transform.position = new Vector3(53.2f, 7.25f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-shell-cove-world-only.png"));
                camera.orthographicSize = 8.4f;
                camera.transform.position = new Vector3(39.2f, 39.5f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-north-headland-world-only.png"));
                foreach (string landmark in new[] { "campfire-approach", "shiguang-approach", "tutorial-viewpoint" }) {
                    Vector2 point = layout.GetLandmarkPosition(landmark); camera.orthographicSize = 5.6f; camera.aspect = 16f / 9f;
                    camera.transform.position = new Vector3(point.x, point.y, -10f);
                    Save(camera, 1600, 900, Path.Combine(directory, landmark + "-player-world-only.png"));
                }
                var hut = layout.GetBounds("camp-hut");
                camera.orthographicSize = 5.72f;
                camera.aspect = 16f / 9f;
                camera.transform.position = new Vector3(hut.center.x, hut.center.y, -10f);
                Save(camera, 1280, 720, Path.Combine(directory, "M00-traveler-hut-world-only.png"));
                Rect courtyard = layout.GetBounds("camp-companion-center");
                camera.orthographicSize = courtyard.height * .5f;
                camera.aspect = courtyard.width / courtyard.height;
                camera.transform.position = new Vector3(courtyard.center.x, courtyard.center.y, -10f);
                Save(camera, 1280, 1000, Path.Combine(directory, "M00-companion-center-world-only.png"));
                camera.orthographicSize = 5.6f;
                camera.aspect = 16f / 9f;
                camera.transform.position = new Vector3(courtyard.xMin + 16f, 11.3f, -10f);
                Save(camera, 1280, 720, Path.Combine(directory, "M00-companion-center-stair-world-only.png"));
                camera.transform.position = new Vector3(courtyard.xMax - 5.6f * camera.aspect, 7.6f, -10f);
                Save(camera, 1280, 720, Path.Combine(directory, "M00-companion-center-nursery-world-only.png"));
                camera.orthographicSize = 7.8f;
                camera.aspect = 16f / 9f;
                camera.transform.position = new Vector3(17.9f, 36.4f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-west-lookout-world-only.png"));
                camera.orthographicSize = 5.6f;
                camera.transform.position = new Vector3(16.9f, 28.85f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-harbor-market-world-only.png"));
                camera.transform.position = new Vector3(16.9f, 21.2f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-harbor-market-approach-world-only.png"));
                camera.transform.position = new Vector3(18.25f, 24.25f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-harbor-market-stair-and-wall-world-only.png"));
                camera.transform.position = new Vector3(54.0f, 25.15f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-east-trail-world-only.png"));
                camera.orthographicSize = 4.65f;
                camera.transform.position = new Vector3(55.7f, 25.35f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-east-gate-world-only.png"));
                camera.orthographicSize = 5.6f;
                camera.transform.position = new Vector3(48.8f, 32.45f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-guide-workyard-world-only.png"));
                camera.transform.position = new Vector3(41.6f, 21.6f, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M00-guide-garden-ripe-world-only.png"));
                layout.SetCollected("berry-camp-0-0");
                layout.SetCollected("dew-camp-0-1");
                Save(camera, 1600, 900, Path.Combine(directory, "M00-guide-garden-picked-world-only.png"));
                foreach (var plant in layout.Interactions)
                    if (plant.Id is "berry-camp-0-0" or "dew-camp-0-1") plant.SetAvailable(true);
                foreach (string landmark in new[] { "M02_ANCIENT_GROVE", "M02_WATERFALL_LOOKOUT", "M02_ROOT_BRIDGE" }) {
                    Vector2 point = layout.GetLandmarkPosition(landmark);
                    camera.orthographicSize = landmark == "M02_WATERFALL_LOOKOUT" ? 7.2f : 6.5f;
                    camera.aspect = 16f / 9f;
                    camera.transform.position = new Vector3(point.x, point.y + (landmark == "M02_ANCIENT_GROVE" ? 4f : 0f), -10f);
                    Save(camera, 1600, 900, Path.Combine(directory, landmark + "-world-only.png"));
                }
                layout.OpenField("M02_ROOT_BRIDGE");
                var bridge = layout.GetLandmarkPosition("M02_ROOT_BRIDGE");
                camera.transform.position = new Vector3(bridge.x, bridge.y, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M02_ROOT_BRIDGE-restored-world-only.png"));
                CaptureTidewind(camera, layout, directory);
                CaptureGlowglade(camera, layout, root, directory);
                CaptureTidalRuins(camera, layout, root, directory);
                CaptureLighthouse(camera, layout, root, directory);
                CaptureWayfinders(camera, layout, directory);
                File.WriteAllText(Path.Combine(directory, "capture-mode.txt"), "WORLD ONLY: Camera.Render in isolated temporary preview scene. No HUD, session progression or keyboard verification.\n");
                Debug.Log("MIST_ISLE_DESIGN_PACK_PREVIEWS: " + directory);
            }
            finally {
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.ClosePreviewScene(scene);
                foreach (var tile in Resources.FindObjectsOfTypeAll<Tile>()) if (tile != null && !previousTiles.Contains(tile) && !AssetDatabase.Contains(tile)) UnityEngine.Object.DestroyImmediate(tile);
            }
        }

        private static void CaptureWayfinders(Camera camera, CoastalWorldLayout layout, string directory)
        {
            camera.aspect = 16f / 9f;
            camera.orthographicSize = 5.7f;
            foreach (var anchor in layout.Interactions)
            {
                if (anchor.Kind != "waypoint") continue;
                Vector3 foot = anchor.transform.position;
                camera.transform.position = new Vector3(foot.x, foot.y + 1.9f, -10f);
                Save(camera, 1280, 720, Path.Combine(directory, "wayfinder-" + anchor.Id + "-world-only.png"));
            }
        }

        private static void CaptureTidewind(Camera camera, CoastalWorldLayout layout, string directory)
        {
            Vector2 origin = DesignPackCatalog.GetMap("M01").Origin;
            camera.aspect = 16f / 9f;
            camera.orthographicSize = 7.2f;
            void Shot(string name, Vector2 point)
            {
                camera.transform.position = new Vector3(origin.x + point.x, origin.y + point.y, -10f);
                Save(camera, 1280, 720, Path.Combine(directory, "M01-" + name + "-world-only.png"));
            }
            Shot("west-entry", new Vector2(10.5f, 28.3f));
            Shot("west-path", new Vector2(23.5f, 32.5f));
            camera.orthographicSize = 8f;
            Shot("west-meadow-loop", new Vector2(23.3f, 21.0f));
            camera.orthographicSize = 5.6f;
            Shot("south-wadeable-banks", new Vector2(32.8f, 17.5f));
            Shot("meadow-vine-stair-closed", new Vector2(20.2f, 23.9f));
            layout.OpenField("M01_VINE_SHORTCUT");
            Shot("meadow-vine-stair-open", new Vector2(20.2f, 23.9f));
            layout.SetFieldOpen("M01_VINE_SHORTCUT", false);
            camera.orthographicSize = 7.2f;
            Shot("west-bridgehead", new Vector2(31.2f, 31.6f));
            Shot("crossing", new Vector2(37, 31.2f));
            Shot("east-bank", new Vector2(48.7f, 32f));
            camera.orthographicSize = 5.6f;
            Shot("bridge-fork-walking-scale", new Vector2(43.4f, 31.15f));
            camera.orthographicSize = 7.2f;
            Shot("leeward-supply-trail", new Vector2(61.8f, 20.35f));
            camera.orthographicSize = 8.4f;
            Shot("leeward-foothill-loop", new Vector2(66f, 21.9f));
            camera.orthographicSize = 7.2f;
            Shot("lookout-steps", new Vector2(60.8f, 39.5f));
            Shot("lookout-east-loop", new Vector2(69f, 39.5f));
            Shot("headwater", new Vector2(27.5f, 47.5f));
            Shot("lookout", new Vector2(61, 42.35f));
            camera.orthographicSize = 6.2f;
            Shot("headwater-two-cascades", new Vector2(29.2f, 49.03f));
            camera.orthographicSize = 5.6f;
            Shot("headwater-east-loop", new Vector2(35.6f, 46.44f));
            Shot("eastern-ruin-threshold", new Vector2(70.0f, 30.25f));
            layout.SetCollected("M01_ROCK_LEDGE_CRYSTAL");
            Shot("eastern-stair-blocked", new Vector2(69.4f, 23.4f));
            layout.OpenField("M01_ROCK_SHORTCUT");
            layout.ResetCollected(_ => false);
            Shot("eastern-stair-open", new Vector2(69.4f, 23.4f));
            Shot("creek-cache-terrace", new Vector2(68.4f, 19.7f));
            layout.SetFieldOpen("M01_ROCK_SHORTCUT", false);
            layout.SetCollected("M01_ROCK_LEDGE_CRYSTAL");
        }

        private static void CaptureLighthouse(Camera camera, CoastalWorldLayout layout, GameObject root, string directory)
        {
            Vector2 origin = DesignPackCatalog.GetMap("M04").Origin;
            camera.orthographicSize = 40.75f;
            camera.aspect = 80f / 76f;
            camera.transform.position = new Vector3(origin.x + 40, origin.y + 38, -10f);
            Save(camera, 1280, 1216, Path.Combine(directory, "M04-island-world-only.png"));
            camera.aspect = 16f / 9f;
            camera.orthographicSize = 8f;
            void Shot(string name, Vector2 point)
            {
                camera.transform.position = new Vector3(origin.x + point.x, origin.y + point.y, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M04-" + name + "-world-only.png"));
            }
            Shot("halfway-camp", new Vector2(20.6f, 29.15f));
            Shot("west-cloister", new Vector2(20.3f, 41.2f));
            var lighthouse = root.GetComponentInChildren<DesignPackLighthouseScene>();
            camera.orthographicSize = 5.6f;
            Shot("south-landing-entry", new Vector2(39f, 6.6f));
            Shot("south-landing-ascent", new Vector2(36.55f, 13.52f));
            Shot("lower-switchback", new Vector2(34.15f, 19.45f));
            Shot("halfway-camp-south-apron", new Vector2(20.45f, 26.35f));
            Shot("halfway-west-cloister-stair", new Vector2(23.5f, 34.9f));
            Shot("west-cloister-ascent", new Vector2(25f, 39.10f));
            Shot("west-cloister-cache", new Vector2(16.7f, 41.30f));
            Shot("west-headland-surf", new Vector2(6.78f, 37.54f));
            Shot("east-headland-surf", new Vector2(73.55f, 29.25f));
            Shot("outer-east-skerries", new Vector2(72.1f, 62.9f));
            Shot("south-cliff-gardens", new Vector2(34.4f, 20.2f));
            lighthouse.SetWestRelayRestored(true);
            Shot("west-cloister-relit", new Vector2(23.3f, 39.15f));
            lighthouse.SetWestRelayRestored(false);
            Shot("resonance-south-join", new Vector2(39f, 31.8f));
            Shot("resonance-west-join", new Vector2(31.6f, 35.28f));
            Shot("resonance-east-join", new Vector2(48.70f, 35.96f));
            Shot("resonance-east-join-lookout-path", new Vector2(53.2f, 37f));
            camera.orthographicSize = 8f;
            Shot("resonance-west-route-to-sockets", new Vector2(34.9f, 35.8f));
            Shot("east-headland", new Vector2(65.4f, 48.55f));
            Shot("east-lookout", new Vector2(62.65f, 42.48f));
            SealState(0, "resonance-plaza");
            GateChannels("dormant");
            SealState(1, "resonance-forest-placed");
            SealState(2, "resonance-tide-placed");
            SealState(3, "resonance-plaza-complete");
            GateChannels("lit");
            camera.orthographicSize = 8f;
            Shot("resonance-north-steps", new Vector2(40f, 44.05f));
            Shot("seal-switchback-and-midway-landing", new Vector2(44.25f, 44.88f));
            Shot("seal-door-closed", new Vector2(40, 49.9f));
            layout.OpenField("M04_THREE_SEAL_GATE");
            layout.SetActorVisible("lighthouse-warden", true);
            Shot("seal-door-open", new Vector2(40, 49.9f));
            camera.orthographicSize = 5.6f;
            Shot("observer-fourth-trial", new Vector2(40, 55.6f));
            layout.OpenField("M04_FINAL_THRESHOLD");
            layout.SetActorVisible("lighthouse-warden", false);
            layout.SetActorVisible("final-boss", true);
            Shot("summit-ascent-open", new Vector2(40, 55.6f));
            Shot("summit-west-bearing", new Vector2(35.85f, 56.55f));
            Shot("summit-east-bearing", new Vector2(44.15f, 56.55f));
            Shot("forecourt-reliquary", new Vector2(47.6f, 54.1f));
            Shot("summit-traveler-scale", new Vector2(40, 60.65f));
            camera.orthographicSize = 10.5f;
            Shot("observer-final-arena", new Vector2(40, 65.4f));
            layout.SetActorVisible("final-boss", false);
            layout.OpenField("M04_RETURN_STAIRS");
            lighthouse.SetRecovered(true);
            Shot("lighthouse-restored", new Vector2(40, 65.4f));
            camera.orthographicSize = 5.6f;
            Shot("return-stair-traveler-scale", new Vector2(58.5f, 48.65f));
            camera.orthographicSize = 8.55f;
            Shot("return-stair-open", new Vector2(58.5f, 48.6f));
            Shot("east-lookout-relit", new Vector2(62.65f, 42.48f));
            camera.orthographicSize = 5.6f;
            Shot("east-return-summit-turn", new Vector2(43.6f, 56.1f));
            Shot("east-return-upper-join", new Vector2(58.2f, 43.45f));
            Shot("east-return-lookout-fork", new Vector2(58.3f, 38.75f));
            Shot("east-return-lower-stair", new Vector2(52.2f, 31.35f));

            void SealState(int count, string overview)
            {
                lighthouse.SetInsertedSeals(count);
                camera.orthographicSize = 8f;
                Shot(overview, new Vector2(40, 37.1f));
                camera.orthographicSize = 5.6f;
                Shot("seal-inlay-" + count, new Vector2(40f, 36.4f));
            }

            void GateChannels(string state)
            {
                camera.orthographicSize = 5.6f;
                Shot("seal-gate-floor-" + state, new Vector2(39.5f, 39.1f));
                Shot("seal-gate-stairs-" + state, new Vector2(40f, 45.35f));
            }
        }

        private static void CaptureGlowglade(Camera camera, CoastalWorldLayout layout, GameObject root, string directory)
        {
            Vector2 origin = DesignPackCatalog.GetMap("M02").Origin;
            camera.aspect = 16f / 9f;
            camera.orthographicSize = 7.5f;
            void Shot(string name, Vector2 point)
            {
                camera.transform.position = new Vector3(origin.x + point.x, point.y, -10f);
                Save(camera, 1280, 720, Path.Combine(directory, "M02-" + name + "-world-only.png"));
            }
            void SetRootPaths(bool restored)
            {
                layout.SetFieldOpen("M02_ROOT_BRIDGE", restored);
                layout.SetFieldOpen("M02_LOOKOUT_SHORTCUT", restored);
            }
            SetRootPaths(false);
            Shot("ancient-court", new Vector2(47, 44.3f));
            Shot("south-lantern-stairs", new Vector2(47, 7.1f));
            Shot("firefly-meadow", new Vector2(22.1f, 21.62f));
            Shot("ancient-approach", new Vector2(46.1f, 39.4f));
            camera.orthographicSize = 5.6f;
            Shot("grove-terrace-foot", new Vector2(47.14f, 39.5f));
            Shot("grove-terrace-switch", new Vector2(47.06f, 43.0f));
            Shot("grove-lookout-link-closed", new Vector2(32.4f, 55.15f));
            SetRootPaths(true);
            Shot("grove-lookout-link-open", new Vector2(32.4f, 55.15f));
            camera.orthographicSize = 7.5f;
            Shot("hidden-glade-approach", new Vector2(15.1f, 39.05f));
            Shot("hidden-glade", new Vector2(16, 44.6f));
            camera.orthographicSize = 5.6f;
            Shot("nursery-landing", new Vector2(15.15f, 45.05f));
            Shot("nursery-waterfall-fork", new Vector2(18.5f, 47.25f));
            camera.orthographicSize = 7.5f;
            Shot("waterfall-approach", new Vector2(22.5f, 55.2f));
            camera.orthographicSize = 5.6f;
            Shot("waterfall-steps-from-west", new Vector2(18.1f, 52.4f));
            Shot("waterfall-stair-landing", new Vector2(19.8f, 54.0f));
            camera.orthographicSize = 7.6f;
            Shot("waterfall-two-tiers", new Vector2(19.4f, 59.75f));
            camera.orthographicSize = 5.6f;
            Shot("waterfall-terrace-from-path", new Vector2(23.7f, 56.7f));
            camera.orthographicSize = 7.5f;
            SetRootPaths(false);
            Shot("root-valley-closed", new Vector2(59.85f, 35.35f));
            Shot("east-spring-before-bridge", new Vector2(82.65f, 27.65f));
            SetRootPaths(true);
            Shot("root-valley-restored", new Vector2(59.85f, 35.35f));
            camera.orthographicSize = 5.6f;
            Shot("root-valley-west-landing", new Vector2(55.45f, 36.85f));
            camera.orthographicSize = 7.5f;
            layout.ResetCollected(id => DesignPackCatalog.TryGetInteraction(id, out var node)
                && !string.IsNullOrEmpty(node.RequiredFieldId) && !layout.IsFieldOpen(node.RequiredFieldId));
            Shot("east-spring-open", new Vector2(82.65f, 27.65f));
            Shot("forest-return-closed", new Vector2(83, 43.8f));
            Shot("forest-gate", new Vector2(81, 63.5f));
            layout.OpenField("M02_SEAL_GATE");
            Shot("guardian-court", new Vector2(79, 54.2f));
            root.GetComponentInChildren<DesignPackWorldConsequences>().ApplyForestRecovery(true);
            layout.OpenField("M02_SANCTUARY_RETURN");
            Shot("ancient-recovered", new Vector2(47, 44.3f));
            Shot("hidden-glade-recovered", new Vector2(16, 44.6f));
            Shot("waterfall-recovered", new Vector2(22.5f, 55.2f));
            Shot("forest-return-stair", new Vector2(83, 43.8f));
            camera.orthographicSize = 5.6f;
            Shot("nursery-landing-recovered", new Vector2(15.15f, 45.05f));
        }

        private static void CaptureTidalRuins(Camera camera, CoastalWorldLayout layout, GameObject root, string directory)
        {
            Vector2 origin = DesignPackCatalog.GetMap("M03").Origin;
            Vector2 relayStairView = new Vector2(101.80f, 36.85f);
            Vector2 bridgeLandingView = new Vector2(91.49f, 43.83f);
            var crystalBed = layout.Interactions.Single(target => target.Id == "M03_CONDUIT_SHARDS");
            Vector2 crystalBedView = (Vector2)crystalBed.transform.position - origin + Vector2.up * .42f;
            var facade = root.GetComponentsInChildren<SpriteRenderer>()
                .Single(renderer => renderer.name == "M03_CRYSTAL_ARCHIVE_Art");
            camera.aspect = 16f / 9f;
            camera.orthographicSize = 8.2f;
            void Shot(string name, Vector2 local)
            {
                camera.transform.position = new Vector3(origin.x + local.x, origin.y + local.y, -10f);
                Save(camera, 1600, 900, Path.Combine(directory, "M03-" + name + "-world-only.png"));
            }
            void ArchiveRearShot(string name, Vector2 local, float size)
            {
                float originalSize = camera.orthographicSize;
                Color originalTint = facade.color;
                // Match the facade's settled fade while walking through the rear gallery.
                var rearTint = originalTint;
                rearTint.a = .29f;
                try
                {
                    camera.orthographicSize = size;
                    facade.color = rearTint;
                    Shot(name, local);
                }
                finally
                {
                    camera.orthographicSize = originalSize;
                    facade.color = originalTint;
                }
            }
            void CrystalBedShot(string state) => ArchiveRearShot("archive-conduit-crystal-bed-" + state, crystalBedView, 3.65f);
            Shot("west-compass-forecourt", new Vector2(14.7f, 41f));
            camera.orthographicSize = 5.6f;
            Shot("arrival-survey-tablet", new Vector2(15.0f, 39.45f));
            Shot("arrival-north-and-south-fork", new Vector2(19.4f, 41.27f));
            Shot("arrival-south-branch", new Vector2(24.2f, 36.95f));
            Shot("south-causeway-east-arch", new Vector2(68.85f, 30.6f));
            Shot("south-causeway-crossing", new Vector2(55.1f, 25.6f));
            Shot("south-causeway-west-landing", new Vector2(46.30f, 24.4f));
            Shot("south-causeway-east-landing", new Vector2(64.25f, 26.15f));
            camera.orthographicSize = 8.2f;
            Shot("south-causeway", new Vector2(55, 25.25f));
            Shot("south-causeway-cache-spur", new Vector2(44, 24.9f));
            Shot("temple-podium", new Vector2(29.2f, 56.8f));
            Shot("temple-tide-habitat", new Vector2(25.9f, 52.6f));
            foreach (var kelp in layout.Interactions)
            {
                if (!DesignPackCatalog.TryGetInteraction(kelp.Id, out var node) || node.MapId != "M03"
                    || node.ItemId != GameCatalog.TideKelpId || !kelp.CanInteract) continue;
                camera.orthographicSize = 3.4f;
                var kelpView = (Vector2)kelp.transform.position - origin + Vector2.up * .32f;
                Shot("temple-kelp-ready", kelpView);
                try
                {
                    kelp.Collect();
                    Shot("temple-kelp-cut", kelpView);
                }
                finally { kelp.SetAvailable(true); }
                break;
            }
            camera.orthographicSize = 10.4f;
            Shot("temple", new Vector2(29.2f, 58.75f));
            Shot("archive", new Vector2(91, 40.65f));
            camera.orthographicSize = 8.2f;
            Shot("archive-crystal-habitat", new Vector2(96.05f, 28.95f));
            Shot("western-snail-habitat", new Vector2(21.9f, 42.9f));
            layout.SetCollected("M03_SLUICE_SHELLS");
            Shot("sluice-before", new Vector2(38, 54f));
            camera.orthographicSize = 6.65f;
            Shot("waterworks-routing-before", new Vector2(38, 55.45f));
            camera.orthographicSize = 5.2f;
            Shot("sluice-south-entrance-closed", new Vector2(38, 52.8f));
            camera.orthographicSize = 8.2f;
            Shot("crystal-court-before", new Vector2(91, 52));
            layout.SetCollected("M03_TIDE_RESTORED_SHELLS");
            Shot("ferry-quays-unpowered", new Vector2(55, 43.5f));
            camera.orthographicSize = 5.6f;
            Shot("ferry-west-approach-unpowered", new Vector2(46.9f, 43.15f));
            var ferry = root.GetComponentInChildren<DesignPackTideFerry>();
            Vector2 westBerth = (Vector2)ferry.transform.position - origin;
            Shot("ferry-west-berth-high-water", westBerth + new Vector2(-.65f, .68f));
            camera.orthographicSize = 9.2f;
            Shot("conduit-bridge-before", new Vector2(91, 47));
            camera.orthographicSize = 5.6f;
            Shot("conduit-receiver-dormant", new Vector2(91, 34.15f));
            Shot("conduit-east-gallery-dormant", new Vector2(100.15f, 40.25f));
            Shot("archive-east-shore-dormant-traveler-scale", relayStairView);
            CrystalBedShot("dormant");
            Shot("conduit-south-abutment-dormant", new Vector2(91, 47.55f));
            ArchiveRearShot("conduit-south-landing-closed", bridgeLandingView, 5.6f);
            layout.OpenField("M03_WATER_CHANNEL");
            layout.OpenField("M03_CONDUIT");
            layout.ResetCollected(id => id == "M03_TIDE_RESTORED_SHELLS" || DesignPackCatalog.TryGetInteraction(id, out var node)
                && !string.IsNullOrEmpty(node.RequiredFieldId) && !layout.IsFieldOpen(node.RequiredFieldId));
            Shot("conduit-receiver-powered", new Vector2(91, 34.15f));
            Shot("conduit-east-gallery-powered", new Vector2(100.15f, 40.25f));
            Shot("archive-east-shore-traveler-scale", relayStairView);
            CrystalBedShot("ready");
            try
            {
                crystalBed.Collect();
                CrystalBedShot("spent");
            }
            finally { crystalBed.SetAvailable(true); }
            Shot("conduit-south-abutment-powered", new Vector2(91, 47.55f));
            ArchiveRearShot("conduit-south-landing-open", bridgeLandingView, 5.6f);
            camera.orthographicSize = 9.2f;
            Shot("archive-east-shore", new Vector2(103f, 35.6f));
            Shot("conduit-bridge-after", new Vector2(91, 47));
            camera.orthographicSize = 8.2f;
            Shot("sluice-after", new Vector2(38, 54f));
            camera.orthographicSize = 6.65f;
            Shot("waterworks-routing-after", new Vector2(38, 55.45f));
            camera.orthographicSize = 5.2f;
            Shot("sluice-shell-bed-after", new Vector2(38, 52.8f));
            camera.orthographicSize = 8.2f;
            Shot("crystal-court-after", new Vector2(91, 52));
            Shot("ferry-quays-open", new Vector2(55, 43.5f));
            camera.orthographicSize = 5.6f;
            Shot("ferry-west-approach-open", new Vector2(46.9f, 43.15f));
            CaptureFerryRoute(root, layout, ferry, origin, westBerth, Shot);
            root.GetComponentInChildren<DesignPackRuinsComposition>().ApplyGuardianRecovery(true, false);
            layout.ResetCollected(id => DesignPackCatalog.TryGetInteraction(id, out var node)
                && !string.IsNullOrEmpty(node.RequiredFieldId) && !layout.IsFieldOpen(node.RequiredFieldId));
            Shot("ferry-backwater-restored", new Vector2(63.4f, 41.75f));
            Shot("tide-court-stair-and-footings", new Vector2(67.05f, 40.4f));
            Shot("tide-court-east-berth", new Vector2(61.65f, 43.3f));
            Shot("tide-backwall-walking-scale", new Vector2(67.15f, 50.9f));
            Shot("tide-westbound-boarding", new Vector2(62.9f, 43.2f));
            camera.orthographicSize = 11.55f;
            Shot("tide-guardian-court", new Vector2(67.05f, 45.7f));
            camera.orthographicSize = 10.5f;
            Shot("crystal-guardian-court", new Vector2(94, 58.7f));
            camera.orthographicSize = 5.6f;
            Shot("crystal-court-arrival-stair", new Vector2(91.1f, 52.85f));
            Shot("crystal-court-east-escarpment", new Vector2(101.5f, 58.8f));
            Shot("twin-seal-crossing-closed", new Vector2(78, 48.4f));
            camera.orthographicSize = 8.2f;
            var causewayView = new Vector2(78.55f, 48.9f);
            Shot("twin-seal-foundations-overview", causewayView);
            layout.OpenField("M03_TWIN_SEAL_CROSSING");
            root.GetComponentInChildren<DesignPackRuinsComposition>().ApplyGuardianRecovery(true, true);
            Shot("twin-seal-crossing-restored-overview", causewayView);
            camera.orthographicSize = 5.6f;
            Shot("twin-seal-crossing-open", new Vector2(78, 48.4f));
            Shot("twin-seal-tide-landing", new Vector2(71.5f, 47.85f));
            Shot("twin-seal-crystal-landing", new Vector2(84.57f, 52.35f));
            camera.orthographicSize = 8.4f;
            Shot("twin-seal-crossing-overview", new Vector2(78.5f, 47.55f));
            camera.orthographicSize = 10.8f;
            Shot("crystal-east-bluff", new Vector2(96.25f, 56.7f));
            Shot("central-canal", new Vector2(54.5f, 43));
            var pass = root.GetComponentInChildren<DesignPackRuinsNorthPass>();
            Shot("north-three-seal-pass", new Vector2(56, 76.7f));
            camera.orthographicSize = 5.6f;
            Shot("north-pass-ascent", new Vector2(54.18f, 68.9f));
            pass.ApplySealStatePreview(true, true, false, false);
            Shot("north-gate-two-seals", new Vector2(56f, 79.22f));
            layout.OpenField("C03_04");
            pass.ApplySealStatePreview(true, true, true, true);
            Shot("north-gate-open", new Vector2(56f, 79.22f));
            foreach (string roomId in new[] { "tidal-cistern", "tidal-index" })
            {
                Rect room = layout.GetBounds(roomId);
                camera.transform.position = new Vector3(room.center.x, room.center.y, -10f);
                camera.aspect = room.width / room.height;
                camera.orthographicSize = room.height * .5f;
                Save(camera, 1250, 1000, Path.Combine(directory, "M03-" + roomId + "-world-only.png"));
            }

            Rect archive = layout.GetBounds("tidal-index");
            camera.transform.position = new Vector3(archive.center.x, archive.yMin + 10.05f, -10f);
            camera.aspect = 1250f / 570f;
            camera.orthographicSize = 6.10f;
            Save(camera, 1250, 570, Path.Combine(directory, "M03-archive-lower-gallery-world-only.png"));

            camera.transform.position = new Vector3(archive.center.x, archive.yMin + 19.55f, -10f);
            camera.orthographicSize = 6.10f;
            Save(camera, 1250, 570, Path.Combine(directory, "M03-archive-upper-gallery-world-only.png"));
        }

        private static void CaptureFerryRoute(GameObject root, CoastalWorldLayout layout, DesignPackTideFerry ferry,
            Vector2 origin, Vector2 westBerth, Action<string, Vector2> shot)
        {
            shot("ferry-west-berth-docked", westBerth + new Vector2(-.65f, .68f));
            var west = layout.Interactions.Single(target => target.Id == "M03_FLOATING_PLATFORMS");
            var rider = new GameObject("Preview traveler on the ferry", typeof(TopDownPlayerMotor));
            rider.transform.SetParent(root.transform, false);
            rider.transform.position = west.transform.position + Vector3.left * .62f;
            var feet = rider.GetComponent<CapsuleCollider2D>();
            feet.direction = CapsuleDirection2D.Horizontal;
            feet.size = new Vector2(.52f, .34f);
            feet.offset = Vector2.up * .17f;
            // Capture only the scenery while a physics-only rider drives the runtime trip.
            const BindingFlags access = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var type = typeof(DesignPackTideFerry);
            var run = type.GetMethod("Use", access);
            var update = type.GetMethod("Update", access);
            var elapsed = type.GetField("elapsed", access);
            var reset = type.GetMethod("ResetAtWestBank", access);
            try
            {
                Physics2D.SyncTransforms();
                string result = (string)run.Invoke(ferry, new object[] { west.Id, rider.GetComponent<TopDownPlayerMotor>(), null });
                if (!ferry.IsRiding || !ferry.IsMoving)
                    throw new InvalidOperationException("Could not capture the real ferry departure: " + result);
                float boardTime = (float)type.GetField("boardSeconds", access).GetValue(ferry);
                float tripTime = (float)type.GetField("TripSeconds", access).GetRawConstantValue();
                elapsed.SetValue(ferry, boardTime + tripTime * .5f);
                update.Invoke(ferry, null);
                shot("ferry-mid-channel-in-motion", (Vector2)ferry.transform.position - origin + Vector2.up * .68f);

                elapsed.SetValue(ferry, boardTime + tripTime + 2f);
                update.Invoke(ferry, null);
                if (ferry.IsRiding || ferry.IsMoving)
                    throw new InvalidOperationException("The ferry did not reach the east mooring for the preview.");
                rider.SetActive(false);
                shot("ferry-east-berth-docked", (Vector2)ferry.transform.position - origin + new Vector2(.65f, .68f));
            }
            finally
            {
                reset.Invoke(ferry, null);
                UnityEngine.Object.DestroyImmediate(rider);
            }
        }

        private static void Save(Camera camera, int width, int height, string path)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active; var previousTarget = camera.targetTexture;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            try {
                camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0); texture.Apply(); File.WriteAllBytes(path, texture.EncodeToPNG());
            }
            finally { camera.targetTexture = previousTarget; RenderTexture.active = previous; RenderTexture.ReleaseTemporary(target); UnityEngine.Object.DestroyImmediate(texture); }
        }
    }
}
#endif
