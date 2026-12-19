using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Underfoot.Editor
{
    // A short acceptance walkthrough, using live controllers and live PhysX in Play Mode.
    // Opt-in only. The checks open the saved demo, leaving source scenes untouched.
    [InitializeOnLoad]
    public static partial class UnderfootVerification
    {
        static IEnumerator walkthrough;
        static readonly List<string> results = new List<string>();
        static int frame;
        static bool hadError;
        static string Output => Path.GetFullPath("Logs/Underfoot");
        static UnderfootVerification()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("UnderfootVerify", false))
                {
                    results.Clear(); hadError = false;
                    Application.logMessageReceived += WatchLog;
                    walkthrough = FilmRequested ? MakeFilm() : Check();
                    EditorApplication.update += Tick;
                }
                if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool("UnderfootVerify", false))
                {
                    SessionState.SetBool("UnderfootVerify", false);
                    if (Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool("UnderfootFailed", true) ? 1 : 0);
                }
            };
        }

        [MenuItem("Underfoot/Verify saved demo in Play Mode")]
        public static void StartCheck()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before running the check.");
            Directory.CreateDirectory(Output);
            EditorSceneManager.OpenScene(UnderfootBuilder.ScenePath);
            var demo = Object.FindAnyObjectByType<UnderfootDemo>();
            if (!demo || !demo.settings || !demo.river || !demo.hollow || !demo.guide || !demo.fireside)
                throw new InvalidOperationException("Use Underfoot > Build or rebuild demo scene before running the journey.");
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
                if (!behaviour) throw new InvalidOperationException("Missing script in saved scene.");
            SessionState.SetBool("UnderfootVerify", true);
            EditorApplication.isPlaying = true;
        }

        public static void RebuildAndCheck()
        {
            UnderfootBuilder.Build();
            StartCheck();
        }

        public static void OpenDemo()
        {
            EditorSceneManager.OpenScene(UnderfootBuilder.ScenePath);
        }

        [MenuItem("Underfoot/Capture close-up review views (Play Mode)")]
        public static void CaptureDetailViews()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            Directory.CreateDirectory(Output);
            var demo = Object.FindAnyObjectByType<UnderfootDemo>();
            var player = demo.player;
            Vector3 position = player.transform.position;
            Quaternion bodyRotation = player.body.rotation;
            float height = player.Height, yaw = player.orbit.yaw, pitch = player.orbit.pitch;
            player.Controller.enabled = false;
            try
            {
                demo.ChangeSize(0);
                player.transform.position = new Vector3(.63f, .054f, .08f);
                player.orbit.yaw = -25; player.orbit.pitch = 55;
                Capture(player.orbit, "05-leaf-lace-and-dew");
                player.transform.position = new Vector3(-.45f, .004f, .70f);
                player.orbit.yaw = 0; player.orbit.pitch = 8;
                Capture(player.orbit, "06-bark-and-shelf-fungi");
                player.transform.position = new Vector3(-.58f, .004f, -.35f);
                player.orbit.yaw = 15; player.orbit.pitch = 10;
                Capture(player.orbit, "08-miniature-meadow");
                // Character portrait: the wanderer's face and lantern.
                player.transform.position = new Vector3(-.62f, .004f, -.3f);
                player.body.rotation = Quaternion.identity;
                player.orbit.yaw = 160; player.orbit.pitch = 6;
                Capture(player.orbit, "09-wanderer-portrait");
                // The oak at about 30 cm: the door and its glowing trail around the big root.
                demo.ChangeSize(.43f);
                player.transform.position = new Vector3(1.55f, .004f, .45f);
                player.orbit.yaw = -15; player.orbit.pitch = 10;
                Capture(player.orbit, "10-oak-door-and-trail");
                var samples = new float[1024];
                AudioListener.GetOutputData(samples, 0);
                float energy = 0;
                foreach (float sample in samples) energy += sample * sample;
                File.WriteAllText(Output + "/audio-output.txt", "Live AudioListener output RMS: " + Mathf.Sqrt(energy / samples.Length));
            }
            finally
            {
                player.transform.position = position; player.body.rotation = bodyRotation;
                player.RequestHeight(height);
                player.Controller.enabled = true;
                demo.ChangeSize(Mathf.Log(player.Height / player.minHeight) / Mathf.Log(player.maxHeight / player.minHeight));
                player.orbit.yaw = yaw; player.orbit.pitch = pitch; player.orbit.Frame();
            }
            Debug.Log("UNDERFOOT_DETAIL_VIEWS_SAVED: close-ups and live audio output in Logs/Underfoot.");
        }

        static void WatchLog(string message, string stack, LogType type)
        {
            if (stack.Contains("UnityEditor.Search.SearchDatabase"))
            {
                results.Add("EDITOR LIMITATION: Unity 6000.6 Search index exception during batch startup (not gameplay).");
                return;
            }
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) hadError = true;
            if (message.Contains("Look rotation viewing vector is zero")) hadError = true;
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || Time.frameCount == frame) return;
            frame = Time.frameCount;
            try { if (walkthrough.MoveNext()) return; }
            catch (Exception error) { hadError = true; results.Add("FAIL: " + error.Message); Debug.LogException(error); }
            Time.captureDeltaTime = 0;
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= WatchLog;
            File.WriteAllLines(Output + (FilmRequested ? "/film.txt" : "/walkthrough.txt"), results);
            SessionState.SetBool("UnderfootFailed", hadError);
            Debug.Log(hadError ? "UNDERFOOT_CHECK_FAILED" : "UNDERFOOT_CHECK_PASSED");
            EditorApplication.isPlaying = false;
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            results.Add("PASS: " + message);
        }
        static IEnumerator Pause(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }
        static IEnumerator MoveTo(UnderfootPlayer player, Vector3 target, float timeout)
        {
            float end = Time.time + timeout;
            while (Time.time < end)
            {
                Vector3 delta = target - player.transform.position; delta.y = 0;
                if (delta.magnitude < .012f) yield break;
                Vector3 forward = Vector3.ProjectOnPlane(player.orbit.transform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                player.Walk(new Vector2(Vector3.Dot(delta.normalized, right), Vector3.Dot(delta.normalized, forward)), Mathf.Min(Mathf.Min(Time.deltaTime, .033f), delta.magnitude / player.WalkingSpeed));
                yield return null;
            }
        }
        static IEnumerator Check()
        {
            var demo = Object.FindAnyObjectByType<UnderfootDemo>(); var p = demo.player;
            var sound = demo.soundscape; var cave = demo.cave;
            System.Func<float, float, Vector3> At = (x, z) => cave.TransformPoint(new Vector3(x, 0, z));
            System.Func<Vector3> Local = () => cave.InverseTransformPoint(p.transform.position);
            var glow = demo.home.GetComponent<UnderfootHomeGlow>();
            if (Application.isBatchMode) Time.captureDeltaTime = 1f / 40;
            p.ControlsEnabled = false; p.orbit.ControlsEnabled = false;
            var pause = Pause(.6f); while (pause.MoveNext()) yield return null;
            Require(Mathf.Abs(p.Height - 1.7f) < .001f && Mathf.Abs(p.transform.position.y) < .03f, "Human start is grounded at 1.70 m");
            Require(demo.river.hand != p.rightArm && demo.river.hand.IsChildOf(p.rightArm), "Magic follows the new casting hand");
            Require(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null && QualitySettings.renderPipeline == null,
                "Built-in rendering is preserved");
            Require(string.IsNullOrEmpty(Application.cloudProjectId), "No Unity Cloud link");
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>())
                foreach (var material in renderer.sharedMaterials)
                    if (!material || !material.shader || !material.shader.isSupported) throw new InvalidOperationException("Unsupported material on " + renderer.name);
            var grade = p.orbit.GetComponent<UnderfootStorybookGrade>();
            Require(grade && grade.enabled && grade.Ready && RenderSettings.skybox && RenderSettings.skybox.shader.isSupported,
                "Dusk sky and the single storybook image effect are supported");
            Require(cave && GameObject.Find("Wide glowing river") && GameObject.Find("Small arched door into the hollow") && sound.water.isPlaying,
                "Oak entrance, channel and upstream spring are present");
            Require(glow && glow.lights.Length == 2 && glow.lights[0].intensity > .4f && glow.lights[0].intensity < 1, "The home starts with a low fire");
            Require(Object.FindObjectsByType<Rigidbody>().Length == 3 && Array.TrueForAll(demo.river.stones, s => s.body.isKinematic && !s.body.useGravity),
                "Only the three scripted runestones have rigidbodies");
            Require(demo.river.stones[0].rune.sharedMaterial.IsKeywordEnabled("_EMISSION") &&
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Underfoot/Materials/GlowCap.mat").IsKeywordEnabled("_EMISSION") &&
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Underfoot/Materials/RootVeins.mat").IsKeywordEnabled("_EMISSION"),
                "Gold runes, root veins and caps keep emission after the saved scene is reloaded");
            Require(!demo.gnome.Interact(), "Human-scale or distant interaction with Pip is ignored");
            Capture(p.orbit, "01-normal");
            Require(!sound.song.isPlaying && sound.forest.isPlaying && sound.water.isPlaying &&
                demo.questLabel.text.Contains("Shrink"), "The forest opens with natural ambience and a shrinking objective");
            Capture(p.orbit, "01-opening-controls", true);
            var entry = CheckEntry(demo); while (entry.MoveNext()) yield return null;
            // Warm the camera, then sample wall-clock frame time without screenshot encoding.
            var sample = SampleFrames("Clearing"); while (sample.MoveNext()) yield return null;
            float framing = p.orbit.distanceInHeights;
            p.orbit.distanceInHeights = 4.2f; p.orbit.pitch = 9; p.orbit.yaw = -28;
            Capture(p.orbit, "00-dusk-wide");
            p.orbit.distanceInHeights = framing; p.orbit.pitch = 20; p.orbit.yaw = 0;
            p.orbit.Frame();
            float fullSpeed = p.WalkingSpeed;
            for (int i = 19; i >= 0; i--) { demo.ChangeSize(i / 20f); yield return null; }
            pause = Pause(.45f); while (pause.MoveNext()) yield return null;
            Require(Mathf.Abs(p.Height - .08f) < .001f && p.WalkingSpeed < fullSpeed && Mathf.Abs(p.Controller.height - p.Height) < .001f,
                "Continuous slider changes the body, collider, label and walking speed to 8 cm");
            Require(demo.heightLabel.text.Contains("8.0") && sound.ShrinkCueCount == 1 && sound.GrowCueCount == 0,
                $"One descending cue after shrinking (down={sound.ShrinkCueCount}, up={sound.GrowCueCount}, label={demo.heightLabel.text})");
            Require(p.orbit.GetComponent<Camera>().nearClipPlane < .003f && Mathf.Abs(p.transform.position.y) < .03f,
                "Tiny camera clipping and grounded feet are preserved");
            int count = demo.details.CreatedCount;
            Require(demo.details.garden.activeSelf && demo.details.bees.Length == 6, "Six bees visit the miniature garden");
            Require(count == demo.details.mossCount + demo.details.fineCount + 3 && demo.details.BarkLayer.gameObject.activeInHierarchy && demo.details.LeafLace.gameObject.activeInHierarchy,
                "Both bounded detail layers, bark and leaf lace appear");
            pause = Pause(.8f); while (pause.MoveNext()) yield return null;
            demo.ChangeSize(1); pause = Pause(.8f); while (pause.MoveNext()) yield return null;
            Require(sound.GrowCueCount == 1, "One ascending cue follows accepted growth in open space");
            sound.ToggleMute(); demo.ChangeSize(0);
            pause = Pause(1.4f); while (pause.MoveNext()) yield return null;
            Require(sound.ShrinkCueCount == 1 && sound.feedback.volume == 0 && sound.song.volume < .001f && sound.forest.volume < .001f,
                "Mute silences the forest and prevents additional shrinking cues");
            sound.ToggleMute(); pause = Pause(1.4f); while (pause.MoveNext()) yield return null;
            for (int i = 0; i < 4; i++) { demo.ChangeSize(1); demo.ChangeSize(0); yield return null; }
            Require(demo.details.CreatedCount == count, "Repeated size thresholds reuse all details");
            demo.ChangeSize(.21f); bool wasVisible = demo.details.FineLayer.gameObject.activeSelf;
            p.RequestHeight(.16f); demo.details.Refresh();
            Require(wasVisible && demo.details.FineLayer.gameObject.activeSelf, "Fine detail hysteresis remains stable");
            demo.ChangeSize(0);
            // Slider-only route goes round the bowl, without touching the shrinking trigger.
            var move = WalkPath(p, new Vector3(-.80f,0,-2.4f), new Vector3(-.80f,0,-.86f), new Vector3(-.18f,0,-.055f));
            while (move.MoveNext()) yield return null;
            Require(!demo.hollow.Visited, "Slider route reaches Pip without triggering the hollow");
            int voicesBefore = sound.VoiceLineCount;
            Require(demo.gnome.CanInteract && demo.gnome.Interact() && demo.gnome.Dialogue.Contains("door"), "Miniature walker reaches Pip, who points to the oak door");
            var babble = UnderfootGnomeVoice.For(demo.gnome.Dialogue);
            Require(sound.VoiceLineCount == voicesBefore + 1 && babble && babble.length > .3f && babble.length <= 1.81f && UnderfootGnomeVoice.For(demo.gnome.Dialogue) == babble,
                $"Pip's line plays one short cached synthesised babble with captions ({(babble ? babble.length : 0):F2} s)");
            yield return null;
            yield return null;
            Require(demo.guide.Bearing == "Turn right" && demo.guide.moth.gameObject.activeSelf &&
                demo.promptLabel.text.Contains("Turn right") && demo.promptLabel.text.Contains("Old Oak sign"),
                "Pip immediately points visitors right toward the Old Oak sign with a visible moth and text");
            Capture(p.orbit, "02-miniature-Pip");
            Capture(p.orbit, "02b-Pip-captions", true);

            // Follow the glowing mushrooms around the big root to the door, at about 15 cm.
            float walkSize = Mathf.Log(.15f / p.minHeight) / Mathf.Log(p.maxHeight / p.minHeight);
            demo.ChangeSize(walkSize);
            Require(Mathf.Abs(p.Height - .15f) < .005f, "Walker resized to 15 cm for the trail");
            var trail = UnderfootBuilder.OakTrailForVerification();
            for (int i = 0; i < trail.Length; i++)
            {
                move = MoveTo(p, trail[i], 10); while (move.MoveNext()) yield return null;
                Require(Vector3.ProjectOnPlane(p.transform.position - trail[i], Vector3.up).magnitude < .03f, "Glowing trail waypoint " + (i + 1));
            }
            p.orbit.yaw = -40; p.orbit.pitch = 8;
            Capture(p.orbit, "03-oak-door-approach");
            move = MoveTo(p, At(0, -1.8f), 6); while (move.MoveNext()) yield return null;
            Require(Mathf.Abs(Local().z + 1.8f) < .03f && Mathf.Abs(Local().x) < .03f, "Walker stands in the small door passage");
            int grows = sound.GrowCueCount;
            demo.ChangeSize(1); pause = Pause(.85f); while (pause.MoveNext()) yield return null;
            Require(p.GrowthBlocked && p.Height > .2f && p.Height < .8f && sound.GrowCueCount == grows,
                $"The small door physically limits growth ({p.Height:F2} m) and suppresses the grow cue");
            demo.ChangeSize(walkSize);
            move = MoveTo(p, At(0, -1.3f), 6); while (move.MoveNext()) yield return null;
            move = MoveTo(p, At(0, -.45f), 8); while (move.MoveNext()) yield return null;
            Require(demo.InCave && demo.CaveEntered && Local().z > -.5f && p.transform.position.y > .12f,
                $"Walker climbs the ramp onto the near river bank (y={p.transform.position.y:F3})");
            pause = Pause(1.5f); while (pause.MoveNext()) yield return null;
            Require(sound.forest.volume < sound.forestVolume * .6f && sound.water.volume > .02f && sound.water.volume < .1f && demo.river.Flow == 0, "The trunk muffles the forest and the blocked river trickles");
            demo.ChangeSize(0); yield return null;
            p.orbit.yaw = -40; p.orbit.pitch = 6;
            Capture(p.orbit, "04-river-hall-gnome");
            Capture(p.orbit, "04a-river-hall-captions", true);
            p.orbit.distanceInHeights = 7; p.orbit.pitch = 16;
            Capture(p.orbit, "04b-river-hall-wide");
            p.orbit.distanceInHeights = framing; p.orbit.yaw = 50; p.orbit.pitch = 8;
            Capture(p.orbit, "04c-waterfall");
            p.orbit.yaw = -40; p.orbit.pitch = -20;
            Capture(p.orbit, "04e-looking-up");
            p.orbit.yaw = -40; p.orbit.pitch = 20;
            demo.ChangeSize(walkSize);

            var spells = CheckStones(demo, new[] { 1, 2, 0 }, true);
            while (spells.MoveNext()) yield return null;
            Require(glow.Welcome > .99f && glow.lights[0].intensity > 1.4f && sound.song.isPlaying && sound.song.volume > .2f && sound.water.volume > .3f,
                "Song and water return with the warm invitation home");
            sample = SampleFrames("Restored river"); while (sample.MoveNext()) yield return null;
            // The bank guards keep a small walker out of the channel; the root bridge is the crossing.
            move = MoveTo(p, At(.6f, -.4f), 6); while (move.MoveNext()) yield return null;
            move = MoveTo(p, At(.6f, 1.15f), 3); while (move.MoveNext()) yield return null;
            Require(Local().z < -.15f && p.transform.position.y > .12f, $"Bank guards keep the walker out of the channel (local z={Local().z:F3})");
            move = MoveTo(p, At(0, -.5f), 6); while (move.MoveNext()) yield return null;
            move = MoveTo(p, At(0, .2f), 6); while (move.MoveNext()) yield return null;
            Require(p.transform.position.y > .12f, $"Walker stands on the root bridge above the water (y={p.transform.position.y:F3})");
            move = MoveTo(p, At(0, 1f), 6); while (move.MoveNext()) yield return null;
            Require(Local().z > .95f && p.transform.position.y > .12f, "The fallen root bridge carries the walker to the far bank");
            demo.ChangeSize(0); yield return null;
            p.orbit.yaw = 140; p.orbit.pitch = 8;
            Capture(p.orbit, "04d-far-bank-looking-back");
            p.orbit.yaw = 0; p.orbit.pitch = 20;

            // No repositioning between entering the hollow oak and the seat by the fire.
            move = WalkPath(p, At(0, .84f), At(0, -.48f)); while (move.MoveNext()) yield return null;
            move = WalkHome(demo); while (move.MoveNext()) yield return null;
            Require(demo.Discovered && demo.Finished && p.transform.position.z > 1.25f, "The tiny walker returns on foot to the hearth");
            var end = CheckFireside(demo,false); while (end.MoveNext()) yield return null;
            Require(sound.song.isPlaying && sound.forest.isPlaying && sound.song.timeSamples > 0 && sound.forest.timeSamples > 0 && sound.water.timeSamples > 0,
                "Restored oak song, forest and river loops advance in Play Mode");
            pause = Pause(1); while (pause.MoveNext()) yield return null;
            Require(sound.forest.volume < sound.forestVolume * .8f, "Home still shelters the forest ambience");
            sound.ToggleMute(); pause = Pause(1.5f); while (pause.MoveNext()) yield return null;
            int voicesMuted = sound.VoiceLineCount;
            Require(sound.song.volume < .001f && sound.forest.volume < .001f && sound.water.volume < .001f && sound.feedback.volume == 0 && sound.harmony.volume == 0 &&
                !sound.PlayVoice("Pip: Muted check.") && sound.VoiceLineCount == voicesMuted,
                "Mute silences music, ambience, river, interaction cues and Pip's babble");
            sound.ToggleMute(); pause = Pause(1.5f); while (pause.MoveNext()) yield return null;
            Require(sound.song.volume > .1f && sound.forest.volume > .1f && sound.water.volume > .1f, "Unmute restores the soundscape including the river");
            CaptureDetailViews();
            demo.ResetDemo(); yield return null;
            Require(Vector3.Distance(demo.gnome.transform.position, new Vector3(-.15f, 0, .12f)) < .001f &&
                !demo.gnome.ByFire && demo.gnome.GetComponent<CapsuleCollider>().enabled, "Reset puts Pip back by the stepping stones");
            demo.ChangeSize(0);
            demo.fireside.Begin();
            pause = Pause(2.8f); while (pause.MoveNext()) yield return null;
            demo.ResetDemo(); yield return null;
            Require(p.Controller.enabled && !p.Seated && !demo.fireside.Active && !demo.gnome.ByFire &&
                demo.gnome.transform.position.z < .13f && demo.fireside.hud.alpha == 1, "Reset during the fireside entrance restores controls, camera and Pip");
            p.orbit.distanceInHeights = 3.4f; p.orbit.yaw = 22; p.orbit.pitch = 2;
            Capture(p.orbit, "07-human-scale-oak");
            p.orbit.ResetView(); p.orbit.distanceInHeights = framing;
            Require(Mathf.Abs(p.Height - 1.7f) < .001f && !demo.Discovered && !demo.CaveEntered && demo.gnome.Dialogue == "",
                "Reset restores player, discoveries and dialogue");
            Require(!demo.details.garden.activeSelf && !demo.details.BarkLayer.gameObject.activeInHierarchy && !demo.details.LeafLace.gameObject.activeInHierarchy,
                "Reset hides detail layers without destroying them");
            // Isolated geometry tests for human size only.
            p.RecoverAt(new Vector3(0,.004f,-.50f));
            move = MoveTo(p, new Vector3(0, 0, .05f), 3); while (move.MoveNext()) yield return null;
            move = MoveTo(p, new Vector3(0, 0, 1.33f), 3); while (move.MoveNext()) yield return null;
            Require(p.transform.position.z < 1.13f, "Full-size entry to the root home is still stopped by physical geometry");
            demo.ResetDemo(); yield return null;
            p.RecoverAt(At(0, -2.7f) + Vector3.up * .004f);
            move = MoveTo(p, At(0, -1.2f), 3); while (move.MoveNext()) yield return null;
            Require(Local().z < -1.95f, $"A full-size wanderer cannot squeeze through the small oak door (local z={Local().z:F2})");
            demo.ResetDemo(); yield return null;
            var replay = CheckReplay(demo, count); while (replay.MoveNext()) yield return null;
            Require(!hadError, "No gameplay errors during the walkthrough");
            results.Add("Environment: Unity " + Application.unityVersion + "; " + SystemInfo.graphicsDeviceName + "; " + SystemInfo.operatingSystem);
            results.Add("Audio checks verify clips, playback state and output data; no human listening review. Pip's voice is synthesised babble, not speech. Windows only; Mac unverified.");
        }
        static void Capture(UnderfootCamera orbit, string name, bool withUI = false, bool film = false)
        {
            orbit.Frame();
            var camera = orbit.GetComponent<Camera>();
            if (withUI) Object.FindAnyObjectByType<UnderfootMessagePanel>().Reflow();
            int width = film || name.Contains("720p") ? 1280 : 1440, height = width == 1280 ? 720 : 900;
            var rt = RenderTexture.GetTemporary(width, height, 24);
            var previous = RenderTexture.active; var oldTarget = camera.targetTexture;
            camera.targetTexture = rt; camera.Render(); RenderTexture.active = rt;
            var canvas = Object.FindAnyObjectByType<Canvas>();
            float originalScale = canvas.scaleFactor;
            if (withUI)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = camera.nearClipPlane + .0005f;
                canvas.scaleFactor = Mathf.Min(width / 1280f, height / 720f);
                foreach (var text in canvas.GetComponentsInChildren<UnityEngine.UI.Text>()) text.SetAllDirty();
                Object.FindAnyObjectByType<UnderfootMessagePanel>().Reflow();
                Canvas.ForceUpdateCanvases(); camera.Render();
            }
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0); texture.Apply();
            if (film) File.WriteAllBytes(Output + "/" + name + ".jpg", texture.EncodeToJPG(95));
            else File.WriteAllBytes(Output + "/" + name + ".png", texture.EncodeToPNG());
            camera.targetTexture = oldTarget; RenderTexture.active = previous;
            if (withUI) { canvas.scaleFactor = originalScale; canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
            RenderTexture.ReleaseTemporary(rt); Object.Destroy(texture);
        }
    }
}
