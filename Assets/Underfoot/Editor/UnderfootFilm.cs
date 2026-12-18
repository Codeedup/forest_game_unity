using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Underfoot.Editor
{
    // Optional 20 fps reel from the same saved scene and controls as the walkthrough.
    // Cuts skip uneventful walking. Time and movement continue between recorded intervals.
    public static partial class UnderfootVerification
    {
        static bool FilmRequested => Array.IndexOf(Environment.GetCommandLineArgs(), "-underfootFilm") >= 0;
        static int frames, ticks;
        static bool recording, captions;
        static string Film => Output + "/Film";
        static void Cue(string name) => File.AppendAllText(Film + "/cues.txt", $"{frames} {name}\n");

        static IEnumerator MakeFilm()
        {
            var demo = Object.FindAnyObjectByType<UnderfootDemo>();
            var player = demo.player;
            player.ControlsEnabled = player.orbit.ControlsEnabled = false;
            var cam = player.orbit;
            var cave = demo.cave;
            Vector3 At(float x, float z) => cave.TransformPoint(x,0,z);
            Directory.CreateDirectory(Film);
            File.WriteAllText(Film + "/cues.txt", "");
            Time.captureDeltaTime = .025f;
            frames = ticks = 0;
            bool shrinkMarked = false;
            recording = captions = false;
            var cuts = Shots();
            while (cuts.MoveNext())
            {
                if (recording && ticks++ % 2 == 0)
                {
                    Capture(cam, $"Film/{frames:D5}", captions, true);
                    frames++;
                }
                yield return null;
            }
            Cue("end");
            results.Add($"Captured {frames} frames of the saved demo.");

            IEnumerator Shots()
            {
                var wait = Pause(.65f); while (wait.MoveNext()) yield return null;
                cam.pitch = 17;
                recording = true;
                wait = Pause(1.65f); while (wait.MoveNext()) yield return null;
                var move = WalkPath(player, demo.hollow.transform.position);
                while (move.MoveNext())
                {
                    if (demo.hollow.Shrinking && !shrinkMarked) { Cue("shrink"); shrinkMarked = true; }
                    yield return null;
                }
                wait = Pause(.9f); while (wait.MoveNext()) yield return null;
                move = WalkPath(player,new Vector3(-.06f,0,-.81f));
                float end = Time.time + 1.85f;
                while (move.MoveNext()) { recording = Time.time < end; yield return null; }
                recording = false;
                move = WalkPath(player,new Vector3(-.18f,0,-.055f));
                while (move.MoveNext()) yield return null;
                cam.yaw = 6; cam.pitch = 5;
                Require(demo.gnome.Interact(),"Meet Pip");
                yield return null;
                recording = captions = true;
                wait = Pause(2.8f); while (wait.MoveNext()) yield return null;
                recording = captions = false;
                demo.ChangeSize(Mathf.Log(.15f/player.minHeight)/Mathf.Log(player.maxHeight/player.minHeight));
                var route = UnderfootBuilder.OakTrailForVerification();
                for (int i = 0; i < route.Length; i++)
                {
                    cam.yaw = i == 3 ? 19 : i == 4 ? -8 : -40;
                    cam.pitch = 8;
                    recording = i == 3 || i == 5;
                    move = WalkPath(player,route[i]);
                    while (move.MoveNext()) yield return null;
                }
                recording = true;
                Cue("hall");
                move = WalkPath(player,At(0,-1.8f),At(0,-1.28f),At(0,-.45f));
                while (move.MoveNext())
                {
                    float z = cave.InverseTransformPoint(player.transform.position).z;
                    cam.yaw = -40 + Mathf.SmoothStep(0, 43, (z + 1.57f) / 1.12f);
                    cam.pitch = Mathf.Lerp(7,0,Mathf.InverseLerp(-1.5f,-.46f,z));
                    yield return null;
                }
                captions = true;
                wait = Pause(1.1f); while (wait.MoveNext()) yield return null;
                captions = false;
                for (int i = 0; i < 3; i++)
                {
                    Require(demo.river.Cast(), $"Cast {i+1}");
                    Cue("lift");
                    float deadline = Time.time + 3;
                    while (demo.river.Moving >= 0 && Time.time < deadline) yield return null;
                    Require(demo.river.Freed == i+1,"Lift settled");
                    Cue("land");
                    if (i == 2) Cue("song");
                    wait = Pause(.34f); while (wait.MoveNext()) yield return null;
                }
                wait = Pause(3.98f); while (wait.MoveNext()) yield return null;
                recording = false;
                wait = Pause(1.65f); while (wait.MoveNext()) yield return null;
                demo.ChangeSize(0);
                move = WalkHome(demo);
                while (move.MoveNext())
                {
                    if (!recording && player.transform.position.z > .835f && player.transform.position.z < .94f &&
                        Mathf.Abs(player.transform.position.x) < .04f)
                    {
                        Cue("home");
                        recording = true;
                    }
                    yield return null;
                }
                Require(recording && demo.Finished,"Reach the hearth on foot");
                captions = true;
                wait = Pause(3.2f); while (wait.MoveNext()) yield return null;
                recording = false;
            }
        }

    }
}
