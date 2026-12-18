using System.Collections.Generic;
using UnityEngine;

namespace Underfoot.Editor
{
    public static partial class UnderfootBuilder
    {
        static readonly Vector3 HollowCentre = new Vector3(0, 0, -1.65f);
        const float HollowRim = .62f, Landing = -.26f;

        static bool NearHollow(Vector3 p, float margin)
        {
            p.y = 0;
            float radius = HollowRim + margin;
            return (p - HollowCentre).sqrMagnitude < radius * radius;
        }

        static UnderfootHollow BuildShrinkingHollow(Transform world)
        {
            var hollow = Group("Wishing hollow - walk or jump in", world);
            hollow.localPosition = HollowCentre;
            var trigger = hollow.gameObject.AddComponent<UnderfootHollow>();
            // One mesh all the way from the landing to the forest edge. Nothing spans the opening.
            var ground = SaveMesh("ClearingAndHollow", ClearingMesh());
            var island = MeshShape("Mossy clearing and descending banks", ground, hollow, Vector3.zero, Vector3.one, "Path");
            island.GetComponent<MeshRenderer>().sharedMaterials = new[]
                { palette["Path"], palette["Earth"], palette["DarkMoss"], palette["Moss"] };
            island.gameObject.AddComponent<MeshCollider>().sharedMesh = ground;
            HollowGarden(hollow);
            var light = Shape("Wishing seed glow", PrimitiveType.Quad, hollow, Vector3.up * (Landing + .007f),
                Vector3.one * .35f, "GlowPool");
            light.localRotation = Quaternion.Euler(90, 0, 0);
            light.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trigger.seedLight = light;
            var beacon = Group("Golden wish above the hollow", hollow);
            Shape("Light seed", PrimitiveType.Sphere, beacon, Vector3.zero, new Vector3(.062f,.088f,.062f), "MoonGold");
            foreach (int side in new[] { -1, 1 })
                Shape("Wing", PrimitiveType.Sphere, beacon, new Vector3(side * .043f,.051f,0),
                    new Vector3(.096f,.036f,.024f),"Amber").localRotation = Quaternion.Euler(0, 0, 33 * side);
            Shape("Wishlight", PrimitiveType.Quad, beacon, Vector3.zero, Vector3.one*.43f, "GlowHearth");
            beacon.localPosition = Vector3.up * .105f;
            trigger.beacon = beacon;
            return trigger;
        }

        // Polar coordinates shared by the terrain and every tendril that follows its slope.
        static Vector3 HollowPoint(float angle, float radius)
        {
            float y = radius <= .17f ? Landing :
                radius < .25f ? Mathf.Lerp(Landing, -.23f, (radius - .17f) / .08f) :
                radius < .55f ? Mathf.Lerp(-.23f, -.032f, (radius - .25f) / .30f) :
                Mathf.Lerp(-.032f, 0, (radius - .55f) / (HollowRim - .55f));
            float r = radius * (1 + .025f * Mathf.Sin(5 * angle) + .017f * Mathf.Sin(9 * angle + .5f));
            return new Vector3(Mathf.Sin(angle) * r, y, Mathf.Cos(angle) * r);
        }

        static Mesh ClearingMesh()
        {
            const int sectors = 96;
            var v = new List<Vector3> { Vector3.up * Landing };
            var indices = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            // The steepest part of the bowl is below 36 degrees. Any direction is a walkable exit.
            void Ring(float radius, int material, bool outer = false, float y = 0)
            {
                int start = v.Count;
                for (int i = 0; i < sectors; i++)
                {
                    float a = i * Mathf.PI * 2 / sectors;
                    v.Add(outer ? new Vector3(Mathf.Sin(a) * radius, y, Mathf.Cos(a) * radius) - HollowCentre : HollowPoint(a, radius));
                    int next = (i + 1) % sectors;
                    int here = start + i, there = start + next;
                    if (start == 1) indices[material].AddRange(new[] { 0, here, there });
                    else indices[material].AddRange(new[] { here - sectors, here, there, here - sectors, there, there - sectors });
                }
            }
            Ring(.17f, 0);
            Ring(.25f, 1);
            Ring(.55f, 2);
            Ring(HollowRim, 2);
            Ring(5.9f, 3, true);
            Ring(5.93f, 3, true, -.04f);
            Ring(6, 1, true, -.32f);
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.subMeshCount = indices.Length;
            for (int i = 0; i < indices.Length; i++) mesh.SetTriangles(indices[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static void HollowGarden(Transform hollow)
        {
            var garden = Group("Feather roots, golden seeds and lantern caps", hollow);
            var random = new System.Random(337);
            // Leave a clear channel through the rim, with paired lantern caps framing the exit to Pip.
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < 20; i++)
                {
                    float a = side * (.39f + i * .118f + Range(random, -.03f, .03f));
                    var tuft = Shape("Rim moss", PrimitiveType.Sphere, garden, HollowPoint(a, Range(random, .602f, .665f)),
                        new Vector3(Range(random, .10f, .19f), Range(random, .035f, .09f), Range(random, .09f, .14f)),
                        i % 3 == 1 ? "MossLight" : "Moss");
                    tuft.localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
                }
                for (int k = 0; k < 3; k++)
                {
                    float a = side * (.47f + k * .94f);
                    float h = (k == 1 ? .21f : .125f) * Range(random, .8f, 1.12f);
                    GlowMushroom(garden, HollowPoint(a, .677f), h, false, k + 5 * side, "GlowCapTrail");
                    GlowMushroom(garden, HollowPoint(a + side * .14f, .695f), .63f * h, false, k + 12);
                    var points = new Vector3[12];
                    var widths = new float[points.Length];
                    for (int j = 0; j < points.Length; j++)
                    {
                        float f = j / (points.Length - 1f);
                        float angle = a + side * (.4f * Mathf.Sin(f * 4) + f * .43f);
                        points[j] = HollowPoint(angle, Mathf.Lerp(.68f, .175f, f));
                        widths[j] = Mathf.Lerp(.032f, .003f, f);
                        if (j < 3 || j % 2 == 0) continue;
                        var tip = HollowPoint(angle + side * .16f, Mathf.Lerp(.68f, .175f, f)) + Vector3.up * .007f;
                        Tube("Golden vein", garden, points[j] + Vector3.up * .005f, tip, .002f, "Gold");
                        Shape("Honey spark", PrimitiveType.Sphere, garden, tip, Vector3.one * .012f, "Amber");
                    }
                    MeshShape("Feather root", RootMesh(points, widths), garden, Vector3.zero, Vector3.one, "RootWood");
                }
            }
            // A six-petal inlaid star, close enough to the floor for miniature boots.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                Vector3 centre = Vector3.up * (Landing + .002f);
                Vector3 tip = HollowPoint(a, i % 2 == 0 ? .143f : .095f) + Vector3.up * .002f;
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 mid = HollowPoint(a + side * .38f, .056f) + Vector3.up * .002f;
                    Tube("Inlaid petal", garden, centre, mid, .0016f, "GlowMoss");
                    Tube("Inlaid petal", garden, mid, tip, .0016f, "GlowMoss");
                }
                Shape("Seed", PrimitiveType.Sphere, garden, tip, new Vector3(.012f, .006f, .012f), "Amber");
            }
            CombineDecoration(garden, "HollowGarden");
        }
    }
}
