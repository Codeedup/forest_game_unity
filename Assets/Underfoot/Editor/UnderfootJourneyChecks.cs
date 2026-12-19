using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Underfoot.Editor
{
    public static partial class UnderfootVerification
    {
        static IEnumerator SampleFrames(string view)
        {
            for (int i = 0; i < 10; i++) yield return null;
            var times = new double[90];
            // Force a real render and GPU synchronisation in batch mode, where a game
            // camera would otherwise be skipped. Exclude PNG encoding from these timings.
            var camera = Object.FindAnyObjectByType<UnderfootCamera>().GetComponent<Camera>();
            var target = RenderTexture.GetTemporary(1280,720,24);
            var readback = new Texture2D(1,1,TextureFormat.RGB24,false);
            var oldTarget = camera.targetTexture;
            var oldRT = RenderTexture.active;
            double before = Time.realtimeSinceStartupAsDouble;
            for (int i = 0; i < times.Length; i++)
            {
                yield return null;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(640,360,1,1),0,0,false);
                RenderTexture.active = oldRT;
                camera.targetTexture = oldTarget;
                double now = Time.realtimeSinceStartupAsDouble;
                times[i] = (now - before) * 1000;
                before = now;
            }
            Object.Destroy(readback);
            RenderTexture.ReleaseTemporary(target);
            Array.Sort(times);
            results.Add($"{view}, 1280x720, 90 forced editor renders + pixel readback, wall clock median {times[45]:F2} ms, p95 {times[85]:F2} ms");
        }

        static IEnumerator WalkPath(UnderfootPlayer player, params Vector3[] points)
        {
            foreach (var point in points)
            {
                var move = MoveTo(player, point, 15);
                while (move.MoveNext()) yield return null;
                var error = Vector3.ProjectOnPlane(point - player.transform.position, Vector3.up);
                if (error.magnitude > .035f) throw new InvalidOperationException($"Path stopped at {player.transform.position:F3} on way to {point:F3}");
            }
        }

        static IEnumerator WalkHome(UnderfootDemo demo)
        {
            var player = demo.player;
            demo.settings.PresetHeight(false);
            player.orbit.yaw = 140;
            var points = new List<Vector3>
            {
                demo.cave.TransformPoint(0, 0, -1.32f), demo.cave.TransformPoint(0, 0, -1.83f)
            };
            var trail = UnderfootBuilder.OakTrailForVerification();
            Array.Reverse(trail);
            points.AddRange(trail);
            points.Add(new Vector3(0,0,-.24f));
            var walk = WalkPath(player, points.ToArray());
            while (walk.MoveNext()) yield return null;
            player.orbit.yaw = 0; player.orbit.pitch = 7;
            walk = WalkPath(player, new Vector3(0,0,.87f),new Vector3(0,0,1.06f),new Vector3(0,0,1.235f));
            while (walk.MoveNext()) yield return null;
            yield return null;
            Require(demo.Discovered && !demo.Finished, "Entering the root home stops short of the hearth ending");
            if (!FilmRequested && !demo.settings.ReducedEffects)
            {
                Vector3 inside = player.transform.position;
                demo.ChangeSize(1);
                Require(player.GrowthBlocked && player.Height < .23f && Vector3.Distance(inside, player.transform.position) < .02f &&
                    demo.sizeSlider.value < .6f, "Growth under the home roof remains safe and the slider follows accepted height");
                demo.ChangeSize(0);
                Capture(player.orbit, "06-home-entrance");
            }
            walk = WalkPath(player, new Vector3(0,0,1.321f));
            while (walk.MoveNext()) yield return null;
            yield return null;
        }

        static IEnumerator CheckFireside(UnderfootDemo demo, bool replay)
        {
            var scene = demo.fireside;
            var p = demo.player;
            Require(demo.Finished && scene.Active && p.Seated && !p.Jump(), "The hearth starts the ending and locks jumping");
            var wait = Pause(1.95f); while (wait.MoveNext()) yield return null;
            Require(!scene.SeatedTogether && !scene.ShowingThanks, "The wanderer sits before Pip joins");
            if (!replay) Capture(p.orbit, "06-sitting", true);
            wait = Pause(2.65f); while (wait.MoveNext()) yield return null;
            Require(scene.SeatedTogether && demo.gnome.ByFire && Vector3.Distance(demo.gnome.transform.position, p.transform.position) < .13f,
                "Both characters sit together in the close-up");
            Capture(p.orbit, replay ? "06-reduced-720p" : "06-warm-home", true);
            demo.settings.SetPaused(true);
            yield return null;
            demo.settings.SetPaused(false);
            wait = Pause(4.95f); while (wait.MoveNext()) yield return null;
            Require(scene.Active && !scene.ShowingThanks && scene.ending.alpha == 0, "Time to linger before the ending screen");
            wait = Pause(2.1f); while (wait.MoveNext()) yield return null;
            Require(scene.ShowingThanks && scene.ending.alpha == 1, "The thank-you and keyboard choices fade in");
            Capture(p.orbit, replay ? "06-ending-large-720p" : "06-ending", true);
            scene.ChangeChoice();
            Require(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == scene.replay.gameObject,
                "Changing the ending selection focuses Play again");
            if (!replay) scene.ChangeChoice();
            scene.Confirm();
            yield return null;
            Require(!scene.Active && !p.Seated && p.Controller.enabled && scene.hud.interactable &&
                (replay ? !demo.Finished && !demo.gnome.ByFire : demo.Finished && demo.gnome.ByFire),
                replay ? "Play again resets the story and both rigs" : "Keep exploring leaves Pip seated by the fire");
        }

        static void CheckJump(UnderfootDemo demo, float duration, float rise)
        {
            var p = demo.player;
            Vector3 start = p.transform.position;
            float elapsed = 0, high = 0;
            p.Walk(Vector2.zero, .025f);
            Require(p.Jump() && !p.Jump(), "One take-off per landing");
            while (p.Airborne && elapsed < 1)
            {
                p.Walk(Vector2.right, .01f);
                elapsed += .01f;
                high = Mathf.Max(high, p.transform.position.y - start.y);
            }
            float travel = p.transform.position.x - start.x;
            Require(!p.Airborne && Mathf.Abs(elapsed - duration) < .045f && Mathf.Abs(high - rise) < .012f &&
                Mathf.Abs(travel - p.WalkingSpeed * elapsed) < .025f,
                $"Jump at {p.Height:F2} m: {elapsed:F2} s airborne, rise {high:F3} m, forward travel {travel:F3} m");
            p.Walk(Vector2.zero, .075f);
            Require(p.body.localScale.y < p.Height * .97f && p.Controller.isGrounded, "Gentle landing dip leaves the capsule grounded");
            p.Walk(Vector2.zero, .2f);
            Require(Mathf.Abs(p.body.localScale.y - p.Height) < .0001f, "Landing releases without permanent squash");
        }

        static IEnumerator CheckEntry(UnderfootDemo demo)
        {
            var p = demo.player; var ui = demo.settings; var hollow = demo.hollow;
            var centre = hollow.transform.position;
            Require(!demo.river.Cast(), "Distant spell cannot move a stone");
            CheckJump(demo, .72f, .32f);
            demo.ResetDemo();
            demo.ChangeSize(0);
            CheckJump(demo, .39f, .045f);
            demo.ResetDemo();
            yield return null;
            var eye = p.orbit.transform.position;
            var seed = hollow.beacon.position;
            var screen = p.orbit.GetComponent<Camera>().WorldToViewportPoint(seed);
            Require(hollow.Near && screen.z > 0 && screen.x > .1f && screen.x < .9f &&
                screen.y > .2f && screen.y < .8f && !Physics.Linecast(eye, seed, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore),
                "The opening view has a clear line to the wishing seed and shows the hollow hint");
            float deadline = Time.time + 2;
            while (!hollow.Visited && Time.time < deadline)
            {
                p.Walk(Vector2.up, Time.deltaTime);
                yield return null;
            }
            Require(hollow.Shrinking, "Walking straight ahead from spawn enters the hollow");
            demo.ResetDemo(); yield return null;
            ui.SetHeightFocus(true);
            float yaw = p.orbit.yaw;
            p.orbit.Turn(new Vector2(10,5)); ui.StepHeight(-1);
            Require(p.orbit.yaw == yaw && p.Height < 1.7f && p.Height > 1, "Height keys adjust scale without turning the camera");
            ui.SetHeightFocus(false);
            ui.SetCamera(2, true); float pitch = p.orbit.pitch;
            p.orbit.Turn(new Vector2(10,5));
            Require(Mathf.Abs(p.orbit.yaw-yaw-20) < .01f && p.orbit.pitch > pitch, "Keyboard orbit respects invert and sensitivity");
            ui.SetCamera(1, false);
            ui.SetReading(2,true); ui.SetAssists(false,true,true); ui.SetMix(.5f,.6f,.2f);
            ui.SetPaused(true);
            Require(!p.Jump() && !demo.river.Cast() && AudioListener.pause && Time.timeScale == 0, "Pause suppresses movement, spells and audio");
            Capture(p.orbit, "01-settings-720p", true);
            Capture(p.orbit, "01-settings-laptop", true);
            ui.SetPaused(false); demo.ResetDemo();
            yield return null;
            Require(ui.TextSize == 2 && ui.HighContrast && ui.StrongGuidance && ui.ReducedEffects && ui.Music == .5f &&
                ui.Ambience == .6f && ui.Effects == .2f && demo.guide.moth.gameObject.activeSelf,
                "Reset keeps reading, guidance, effects and mixer preferences");
            ui.SetReading(0,false); ui.SetAssists(false,false,false); ui.SetMix(1,1,1);
            var move = WalkPath(p, centre - Vector3.forward * .49f);
            while (move.MoveNext()) yield return null;
            Require(p.Jump() && !p.Jump(), "Human jump accepts one press and prevents an aerial second jump");
            move = WalkPath(p, centre);
            while (move.MoveNext()) yield return null;
            Require(hollow.Shrinking && p.Height < p.maxHeight, "Jumping through the rim starts automatic shrinking");
            ui.SetPaused(true);
            float held = p.Height;
            yield return null; yield return null;
            Require(p.Height == held && hollow.Shrinking, "A paused change of scale holds its position");
            ui.SetPaused(false);
            demo.ChangeSize(.45f);
            var delay = Pause(1.15f); while (delay.MoveNext()) yield return null;
            Require(!hollow.Shrinking && Mathf.Abs(demo.sizeSlider.value-.45f) < .002f && p.transform.position.y < -.21f,
                "Manual slider takes over during the descent and the player lands below ground");
            Capture(p.orbit, "01-hollow-intermediate", true);
            move = WalkPath(p, centre + Vector3.forward * .82f);
            while (move.MoveNext()) yield return null;
            move = WalkPath(p, centre + Vector3.forward * .31f);
            while (move.MoveNext()) yield return null;
            Require(hollow.Shrinking, "Leaving the hollow rearms entry");
            demo.ResetDemo(); yield return null;
            Require(!hollow.Shrinking && !hollow.Visited && p.Height == p.maxHeight, "Reset cancels a transformation");
            ui.PresetHeight(false);
            move = WalkPath(p, centre);
            while (move.MoveNext()) yield return null;
            Require(hollow.Visited && !hollow.Shrinking && p.Jump(), "Already-tiny entry is safe and the miniature jump works");
            delay = Pause(.45f); while (delay.MoveNext()) yield return null;
            Require(p.Controller.isGrounded && p.transform.position.y < -.22f, "The miniature walker lands on the hollow floor");
            p.orbit.pitch = 12;
            Capture(p.orbit, "01b-miniature-garden");
            move = WalkPath(p, centre + Vector3.forward*.32f);
            while (move.MoveNext()) yield return null;
            ui.PresetHeight(true);
            Require(p.GrowthBlocked && p.Height < p.maxHeight, "The rising wall of the hollow limits growth");
            demo.ResetDemo(); yield return null;
            delay = Pause(.65f); while (delay.MoveNext()) yield return null;
        }

        static void Aim(UnderfootDemo demo, int index)
        {
            var p = demo.player;
            Vector3 to = demo.cave.TransformPoint(demo.river.stones[index].bed) - p.transform.position - Vector3.up * (p.Height * .8f);
            p.orbit.yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            p.orbit.pitch = -Mathf.Asin(to.normalized.y) * Mathf.Rad2Deg;
            p.orbit.Frame();
        }

        static IEnumerator CheckStones(UnderfootDemo demo, int[] order, bool pictures)
        {
            var p = demo.player; var river = demo.river;
            Require(river.Freed == 0 && river.Awakenings == 0 && river.Flow == 0, "All stones are lodged before casting");
            if (pictures)
            {
                p.orbit.yaw = -145;
                p.orbit.Frame();
                yield return null; yield return null;
                Require(river.Focus < 0 && demo.promptLabel.text.Contains("Arrow"), "Looking away from a nearby stone gives a turn direction");
                Capture(p.orbit, "04-turn", true);
            }
            for (int i = 0; i < order.Length; i++)
            {
                int index = order[i]; var stone = river.stones[index];
                // Allow the previous spell composition to release before aiming precisely.
                if (i > 0) { var settle = Pause(1); while (settle.MoveNext()) yield return null; }
                Aim(demo,index); yield return null;
                Require(river.Focus == index && stone.focus.gameObject.activeSelf, $"Assisted focus on {stone.title}");
                if (pictures && i == 0)
                {
                    yield return null;
                    Require(demo.promptLabel.text.Contains("Press E") && demo.promptLabel.text.Contains(stone.title), "The action names the selected stone and key");
                    Capture(p.orbit, "04f-blocked", true);
                }
                Require(river.Cast() && !river.Cast() && river.Moving == index, "One press starts a single lift");
                var wait = Pause(.56f); while (wait.MoveNext()) yield return null;
                Require(stone.state == UnderfootRiver.State.Moving && river.Freed == i && !river.Restored && river.thread.enabled,
                    "An in-flight stone does not count toward restoration");
                if (pictures && i == 0)
                {
                    p.orbit.pitch = -18;
                    Capture(p.orbit, "04g-spell", true);
                }
                wait = Pause(1.35f); while (wait.MoveNext()) yield return null;
                Require(stone.state == UnderfootRiver.State.Resting && river.Freed == i+1 &&
                    Vector3.Distance(stone.body.position, demo.cave.TransformPoint(stone.socket)) < .005f &&
                    river.Awakenings == (i==2 ? 1 : 0), "Stone settles in its own socket before the river responds");
                Require(stone.corona.enabled && river.crown.enabled && river.wisp.enabled != demo.settings.ReducedEffects,
                    "Each landing lights its seal and the crown, with moving light optional");
                if (pictures) Capture(p.orbit, "04-landing-" + (i+1));
                if (i < 2) Require(!demo.soundscape.song.isPlaying && demo.soundscape.song.volume == 0, "The full score waits for the third landing");
            }
            Require(river.Restored && !river.Cast() && river.Awakening, "One awakening for order " + string.Join("-",order));
            if (!pictures) yield break;
            p.orbit.yaw = -12; p.orbit.pitch = 3;
            var pause = Pause(1.22f); while (pause.MoveNext()) yield return null;
            Require(river.Flow > .1f && river.Flow < .9f, "Travelling wave reaches the middle of the channel");
            Capture(p.orbit,"04h-song-wave");
            pause = Pause(3.9f); while (pause.MoveNext()) yield return null;
            Require(!river.Awakening && river.Flow == 1 && river.Awakenings == 1 && !river.Cast(), "A restored river cannot retrigger");
            Capture(p.orbit,"04i-restored",true);
            p.orbit.yaw = -40;
        }

        static IEnumerator CheckReplay(UnderfootDemo demo, int count)
        {
            var p = demo.player; var river = demo.river; var ui = demo.settings;
            Vector3 bank = demo.cave.TransformPoint(0,.144f,-.45f);
            // Isolated permutation and interruption tests. Both complete route tests walk here.
            demo.ChangeSize(0); p.RecoverAt(bank); yield return null;
            Aim(demo, 0); Require(river.Cast(), "Start a spell for the interruption check");
            var wait = Pause(.52f); while (wait.MoveNext()) yield return null;
            demo.ResetDemo(); yield return null;
            Require(river.Moving == -1 && !river.thread.enabled && river.Freed == 0 && !river.sparks.IsAlive() &&
                Vector3.Distance(river.stones[0].body.position, demo.cave.TransformPoint(river.stones[0].bed)) < .002f,
                "Mid-spell reset returns the stone, extinguishes the thread and clears sparks");
            foreach (var order in new[] { new[] {0,1,2}, new[] {0,2,1}, new[] {1,0,2}, new[] {2,0,1} })
            {
                demo.ChangeSize(0); p.RecoverAt(bank); yield return null;
                var check = CheckStones(demo,order,false);
                while (check.MoveNext()) yield return null;
                demo.ResetDemo(); yield return null;
                Require(!river.Restored && river.Flow == 0 && !demo.soundscape.song.isPlaying && !demo.soundscape.harmony.isPlaying &&
                    river.home.Welcome == 0 && !river.swarm.IsAlive(), "Reset during awakening restores light, water, motes and music");
            }
            // A second complete route walks into the bowl, passes Pip without talking, and plays silent.
            ui.SetReading(2,true); ui.SetAssists(true,true,true); demo.soundscape.ToggleMute();
            var path = new List<Vector3> { demo.hollow.transform.position, new Vector3(0,0,-.83f) };
            path.AddRange(UnderfootBuilder.OakTrailForVerification());
            path.Add(demo.cave.TransformPoint(0,0,-1.8f));
            path.Add(demo.cave.TransformPoint(0,0,-1.3f));
            path.Add(bank);
            // Capture the actual 8 cm walk from the sign to the threshold, not just the endpoints.
            for (int i = 0; i < path.Count; i++)
            {
                var section = WalkPath(p, path[i]);
                bool tookPhoto = false;
                while (section.MoveNext())
                {
                    if (i >= 2 && i <= 8)
                    {
                        var d = path[i] - p.transform.position;
                        p.orbit.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                        p.orbit.pitch = 11;
                        if (!tookPhoto && d.sqrMagnitude < .26f)
                        {
                            Capture(p.orbit, "03-tiny-trail-" + (i-1));
                            tookPhoto = true;
                        }
                    }
                    yield return null;
                }
            }
            Require(demo.hollow.Visited && p.Height == p.minHeight && demo.CaveEntered && demo.gnome.Dialogue == "",
                "Walk-in and silent route reach the river without Pip or the slider");
            demo.ChangeSize(1);
            Require(p.GrowthBlocked && p.Height < p.maxHeight, "Bank and bridge protect growth beside the stones");
            demo.ChangeSize(0);
            var last = CheckStones(demo,new[] {2,1,0},false);
            while (last.MoveNext()) yield return null;
            yield return null;
            Require(demo.messageLabel.text.Contains("sings") && !river.swarm.IsAlive() && !river.sparks.IsAlive() &&
                demo.soundscape.song.volume == 0 && demo.soundscape.feedback.volume == 0 && demo.soundscape.harmony.volume == 0, "Muted reduced-effects victory retains its caption without bursts or sound");
            Capture(p.orbit,"04j-muted-720p",true);
            var walk = WalkHome(demo); while (walk.MoveNext()) yield return null;
            Require(demo.Finished && demo.details.CreatedCount == count && demo.soundscape.Muted,
                "Second complete journey ends at the hearth with bounded detail reuse");
            var end = CheckFireside(demo,true); while (end.MoveNext()) yield return null;
            Require(demo.soundscape.Muted && ui.ReducedMotion && ui.ReducedEffects && ui.HighContrast && !demo.Finished, "Preferences outlive the story");
            demo.soundscape.ToggleMute();
            ui.SetAssists(false,false,false); ui.SetReading(0,false);
        }
    }
}
