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
            // Keep a direct copy of the Play Mode mixer across all three casts for
            // listening checks. The edited film has cuts and a separate continuous score.
            bool listening = AudioRenderer.Start();
            using var audio = new BinaryWriter(File.Create(Film + "/landings.f32"));
            File.WriteAllText(Film + "/sample-rate.txt", AudioSettings.outputSampleRate.ToString());
            try
            {
                while (cuts.MoveNext())
                {
                    if (listening)
                    {
                        int count = AudioRenderer.GetSampleCountForCaptureFrame();
                        if (count > 0)
                        {
                            using var buffer = new Unity.Collections.NativeArray<float>(count * 2, Unity.Collections.Allocator.Temp);
                            if (AudioRenderer.Render(buffer) && recording && (demo.river.Moving >= 0 || demo.river.Freed > 0) && demo.InCave)
                                for (int i = 0; i < buffer.Length; i++) audio.Write(buffer[i]);
                        }
                    }
                    if (recording && ticks++ % 2 == 0)
                    {
                        Capture(cam, $"Film/{frames:D5}", captions, true);
                        frames++;
                    }
                    yield return null;
                }
            }
            finally { if (listening) AudioRenderer.Stop(); }
            Cue("end");
            results.Add($"Captured {frames} frames of the saved demo.");

            IEnumerator Shots()
            {
                var wait = Pause(.65f); while (wait.MoveNext()) yield return null;
                cam.pitch = 17;
                recording = captions = true;
                wait = Pause(1.65f); while (wait.MoveNext()) yield return null;
                captions = false;
                var move = WalkPath(player, demo.hollow.transform.position);
                while (move.MoveNext())
                {
                    if (demo.hollow.Shrinking && !shrinkMarked) { Cue("shrink"); shrinkMarked = true; }
                    yield return null;
                }
                wait = Pause(.55f); while (wait.MoveNext()) yield return null;
                move = WalkPath(player,new Vector3(-.06f,0,-.81f));
                float start = Time.time;
                while (move.MoveNext())
                {
                    cam.yaw = Mathf.SmoothStep(0, 29, (Time.time - start - 1.4f) / 1.8f);
                    cam.pitch = Mathf.SmoothStep(17, 8, (Time.time - start - 1.4f) / 1.8f);
                    yield return null;
                }
                wait = Pause(.9f); while (wait.MoveNext()) yield return null;
                recording = false;
                move = WalkPath(player,new Vector3(-.18f,0,-.055f));
                while (move.MoveNext()) yield return null;
                cam.yaw = 6; cam.pitch = 5;
                Require(demo.gnome.Interact(),"Meet Pip");
                yield return null;
                recording = captions = true;
                wait = Pause(2.8f); while (wait.MoveNext()) yield return null;
                recording = captions = false;
                var route = UnderfootBuilder.OakTrailForVerification();
                for (int i = 0; i < route.Length; i++)
                {
                    var begin = player.transform.position;
                    float[] bearings = { 93, 96, 51, 24, -6, -40, -40 };
                    cam.pitch = 11;
                    recording = i == 5;
                    move = WalkPath(player,route[i]);
                    while (move.MoveNext())
                    {
                        float fraction = Vector3.Distance(player.transform.position, begin) / Vector3.Distance(route[i], begin);
                        cam.yaw = Mathf.SmoothStep(bearings[i], bearings[i+1], (fraction - .27f) / .73f);
                        yield return null;
                    }
                }
                demo.ChangeSize(Mathf.Log(.15f/player.minHeight)/Mathf.Log(player.maxHeight/player.minHeight));
                recording = true;
                Cue("hall");
                move = WalkPath(player,At(0,-1.8f),At(0,-1.28f),At(0,-.45f));
                while (move.MoveNext())
                {
                    float z = cave.InverseTransformPoint(player.transform.position).z;
                    recording = z > -1.25f;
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
                wait = Pause(5.1f); while (wait.MoveNext()) yield return null;
                recording = false;
                wait = Pause(4.9f); while (wait.MoveNext()) yield return null;
                recording = true;
                wait = Pause(4.1f); while (wait.MoveNext()) yield return null;
                Require(demo.fireside.ShowingThanks, "Linger by the fire until the closing line");
                recording = false;
            }
        }

    }
}
