using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underfoot.Editor
{
    public static partial class UnderfootBuilder
    {
        static UnderfootGuide BuildGuide(UnderfootDemo demo)
        {
            var guide = demo.gameObject.AddComponent<UnderfootGuide>();
            guide.demo = demo;
            var trail = new List<Vector3>(OakTrailForVerification()) { OakPoint(new Vector3(0, 0, -1.3f)) };
            guide.trail = trail.ToArray();
            var moth = guide.moth = Group("Pip's lantern moth", demo.transform);
            Shape("Thorax", PrimitiveType.Sphere, moth, Vector3.zero, new Vector3(.04f,.14f,.04f), "Glint");
            guide.left = Shape("Left wing", PrimitiveType.Sphere, moth, new Vector3(-.08f,.04f,0), new Vector3(.18f,.092f,.02f), "MoonGold");
            guide.right = Shape("Right wing", PrimitiveType.Sphere, moth, new Vector3(.08f,.04f,0), new Vector3(.18f,.092f,.02f), "MoonGold");
            Shape("Halo", PrimitiveType.Quad, moth, Vector3.zero, Vector3.one * .55f,"GlowHearth");
            moth.gameObject.SetActive(false);
            return guide;
        }

        static void RiverPalette()
        {
            Colour("SingingRiver", "106A71");
            palette["SingingRiver"].shader = Shader.Find("Underfoot/Singing River");
            Colour("MoonSlate", "494460"); Colour("VioletSlate", "674F66"); Colour("BlueSlate", "3F5866");
            Colour("Bronze", "B68543"); Colour("MoonGold", "FFE4A1", true);
            Colour("RootVeins", "93633A", true);
            palette["RootVeins"].SetColor("_EmissionColor", Hex("FFB552") * 1.6f);
            palette["MoonGold"].SetColor("_EmissionColor", Hex("FFBB57") * 1.6f);
            palette["MoonDust"] = Glow("MoonDust", "FFDB85", 3.3f, 0);
            const string path = Root + "/Materials/OakRadiance.mat";
            var light = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!light)
            {
                light = new Material(Shader.Find("Underfoot/Oak Radiance"));
                AssetDatabase.CreateAsset(light, path);
            }
            palette["OakRadiance"] = light;
        }

        static Renderer Rosette(Transform parent, Vector3 centre, float diameter)
        {
            var halo = Shape("Crown of light", PrimitiveType.Quad, parent, centre,
                new Vector3(diameter, diameter, 1), "OakRadiance").GetComponent<Renderer>();
            halo.shadowCastingMode = ShadowCastingMode.Off;
            halo.receiveShadows = false;
            halo.enabled = false;
            return halo;
        }

        static UnderfootRiver BuildRiverSong(UnderfootDemo demo, UnderfootHomeGlow home)
        {
            Transform cave = demo.cave;
            var river = demo.gameObject.AddComponent<UnderfootRiver>();
            river.demo = demo;
            river.home = home;
            var score = demo.soundscape;
            score.harmony = Group("Three answers from the oak", demo.transform).gameObject.AddComponent<AudioSource>();
            score.harmony.playOnAwake = false;
            score.firstLight = FeedbackClip("Underfoot_FirstLight.wav");
            score.secondLight = FeedbackClip("Underfoot_SecondLight.wav");
            score.awakening = FeedbackClip("Underfoot_Awakening.wav");
            river.water = cave.Find("Wide glowing river").GetComponent<Renderer>();
            river.hand = demo.player.rightArm.Find("RightHand");
            if (!river.hand) river.hand = demo.player.rightArm;
            river.lamps = cave.Find("River hall lights").GetComponentsInChildren<Light>();
            var r = new List<ParticleSystem>();
            foreach (Transform t in cave) if (t.name == "Ripple rings") r.Add(t.GetComponent<ParticleSystem>());
            river.ripples = r.ToArray();
            var song = Group("The oak's song", cave);
            river.crown = Rosette(song, new Vector3(.98f, .56f, .36f), 2.65f);
            river.crown.transform.localRotation = Quaternion.Euler(0, 50, 0);
            river.wisp = PointLight("Travelling spell light", song, Vector3.zero, 0, 1.22f);
            river.wisp.color = Hex("FFD584");
            river.wisp.cullingMask = 1 << ShelteredLayer;
            river.wisp.enabled = false;
            var stones = new UnderfootRiver.Stone[3];
            string[] names = { "Leaf", "Star", "Moon" };
            string[] slate = { "VioletSlate", "MoonSlate", "BlueSlate" };
            Vector3[] sockets = { new Vector3(1.16f, .75f, -.13f), new Vector3(1.19f, 1.55f, .34f), new Vector3(.95f, .87f, .82f) };
            Vector3[] starts = { new Vector3(.68f, .19f, .025f), new Vector3(.72f, .26f, .38f), new Vector3(.66f, .2f, .767f) };
            for (int i = 0; i < stones.Length; i++)
            {
                Transform stone = Group(names[i] + " runestone", song);
                stone.localPosition = starts[i];
                stone.localRotation = Quaternion.Euler(0, -137 + i * 9, 0);
                var rock = MeshShape("Hewn slate", SaveMesh("Slate" + i, Slate(i)), stone, Vector3.zero, Vector3.one, slate[i]);
                var collider = rock.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = rock.GetComponent<MeshFilter>().sharedMesh;
                collider.convex = true;
                var body = stone.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true; body.useGravity = false;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                Renderer rune = Inscription(stone, i);
                Transform focus = Group("Floating compass points", stone);
                for (int side = -1; side <= 1; side += 2)
                    for (int j = -1; j <= 1; j += 2)
                        Tube("Gold bracket", focus, new Vector3(.098f * side, j * .053f, .176f),
                            new Vector3(.127f * side, 0, .176f), .005f, "Glint");
                CombineDecoration(focus, "RuneBrackets" + i);
                focus.gameObject.SetActive(false);
                stones[i] = new UnderfootRiver.Stone { title = names[i], body = body, focus = focus, bed = starts[i], socket = sockets[i],
                    rune = rune, corona = Rosette(stone, Vector3.forward * .045f, 1.23f) };
                // A concave cradle of curled wood holds each lifted stone just above the channel.
                var wood = Group(names[i] + " cradle", song);
                wood.localPosition = sockets[i];
                wood.localRotation = Quaternion.LookRotation(new Vector3(-sockets[i].x, 0, -sockets[i].z));
                float y = i == 1 ? -.23f : -.175f;
                MeshShape("Crook", SaveMesh("Crook" + i, RootMesh(new[] {
                    new Vector3(0,y-.26f,-.54f), new Vector3(0,y-.09f,-.22f), new Vector3(0,y,0), new Vector3(.1f,y+.02f,.12f)
                }, new[] { .125f, .083f, .061f, .009f })), wood, Vector3.zero, Vector3.one, "RootWood");
            }
            river.stones = stones;
            var strand = Group("Thread of light", song).gameObject.AddComponent<LineRenderer>();
            strand.positionCount = 25; strand.useWorldSpace = true;
            strand.startWidth = .004f; strand.endWidth = .002f;
            strand.sharedMaterial = palette["MoonGold"];
            strand.shadowCastingMode = ShadowCastingMode.Off;
            strand.enabled = false;
            river.thread = strand;
            river.sparks = Burst(song, "Spindrift", 38, .1f, .7f);
            river.swarm = Burst(song, "Lantern swarm", 70, .76f, 4.2f);
            river.swarm.transform.localPosition = new Vector3(0, .44f, .23f);

            var blooms = new List<Renderer>();
            foreach (var renderer in cave.Find("Glowing mushrooms of the river hall").GetComponentsInChildren<MeshRenderer>())
                if (renderer.sharedMaterial.HasProperty("_EmissionColor") || renderer.sharedMaterial == palette["GlowPool"])
                    blooms.Add(renderer);
            // Fine amber veins echo the moving current along both banks and up the wall roots.
            for (int i = 0; i < 5; i++)
            {
                var rib = cave.Find("Arching roots up the hollow").GetChild(i).GetComponent<MeshFilter>().sharedMesh;
                Vector3[] v = rib.vertices;
                var strands = Group("Golden sap", song);
                for (int branch = -1; branch <= 1; branch += 2)
                {
                    var pts = new Vector3[7];
                    for (int k = 0; k < pts.Length; k++)
                    {
                        Vector3 centre = Vector3.zero;
                        int n = v.Length / 12;
                        for (int j = 0; j < n; j++) centre += v[(k+1)*n+j] / n;
                        Vector3 normal = Vector3.ProjectOnPlane(centre, Vector3.up).normalized;
                        pts[k] = centre - normal * Mathf.Lerp(.13f, .072f, (k+1)/11f)
                            + Vector3.Cross(normal, Vector3.up) * (.04f * branch * Mathf.Sin(k * 1.6f));
                    }
                    MeshShape("Vein", RootMesh(pts, new[] { .005f, .008f, .005f, .004f, .006f, .004f, .001f }), strands,
                        Vector3.zero, Vector3.one, "RootVeins");
                }
                CombineDecoration(strands, "Sap" + i);
                blooms.Add(strands.GetComponentInChildren<Renderer>());
            }
            river.blooms = blooms.ToArray();
            var shingle = Group("Pebble beds", song);
            var random = new System.Random(2901);
            for (int i = 0; i < 180; i++)
            {
                float x = Range(random, -1.46f, .65f);
                float side = (i % 2 == 0 ? -1 : 1) * Range(random,.09f,.41f);
                Shape("Pebble", PrimitiveType.Sphere, shingle, new Vector3(x, .026f, RiverCentre(x) + side),
                    new Vector3(.072f, .022f, .045f) * Range(random, .35f, 1.54f), i % 3 == 0 ? "CaveStone" : "DryBed")
                    .localRotation = Quaternion.Euler(0, Range(random,-22,22), 0);
            }
            CombineDecoration(shingle, "Bed");
            foreach (Transform t in song.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ShelteredLayer;
            return river;
        }

        static ParticleSystem Burst(Transform parent, string name, int max, float radius, float seconds)
        {
            Particles(name, parent, Vector3.zero, radius, max, new Vector2(.006f,.022f),
                new Vector2(seconds * .72f, seconds), palette["MoonDust"], .09f, true);
            var ps = parent.Find(name).GetComponent<ParticleSystem>();
            var main = ps.main; main.prewarm = false; main.loop = false; main.playOnAwake = false;
            var emission = ps.emission; emission.enabled = false;
            return ps;
        }

        static Mesh Slate(int seed)
        {
            // Flat-shaded, irregular polygonal rings with a broad face for the gold inlay.
            var random = new System.Random(seed + 981);
            var vertices = new List<Vector3>(); var indices = new List<int>();
            var rings = new Vector3[5, 9];
            float[] radius = { .115f, .201f, .193f, .145f, .049f };
            float[] heights = { -1.1f, -.53f, .43f, .78f, 1 };
            for (int j = 0; j < 5; j++)
                for (int i = 0; i < 9; i++)
                {
                    float angle = (i+.5f)*Mathf.PI*2/9;
                    float r = radius[j] * Range(random, .87f, 1.06f);
                    rings[j,i] = new Vector3(r * Mathf.Sin(angle) + (seed-1)*j*.008f,
                        (seed == 1 ? .255f : .2f) * heights[j] + Range(random, -.018f, .018f), r * Mathf.Cos(angle) * .83f);
                }
            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                int n = vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            }
            for (int i = 0; i < 9; i++)
            {
                int k = (i+1)%9;
                for (int j = 0; j < 4; j++)
                {
                    Face(rings[j,i],rings[j,k],rings[j+1,k]);
                    Face(rings[j,i],rings[j+1,k],rings[j+1,i]);
                }
                Face(rings[0,k], rings[0,i], Vector3.down * .2f);
                Face(rings[4,i], rings[4,k], Vector3.up * (seed == 1 ? .27f : .222f));
            }
            var result = new Mesh();
            result.SetVertices(vertices); result.SetTriangles(indices,0); result.RecalculateNormals(); return result;
        }

        static Renderer Inscription(Transform parent, int seed)
        {
            var face = Group("Enamel seal", parent);
            face.localPosition = new Vector3(0, .01f, .146f);
            Shape("Engraved rim", PrimitiveType.Cylinder, face, Vector3.zero, new Vector3(.204f,.019f,.204f),"Bronze").localRotation = Quaternion.Euler(90,0,0);
            Shape("Obsidian disc", PrimitiveType.Cylinder, face, Vector3.forward*.008f, new Vector3(.186f,.014f,.186f),"MoonSlate").localRotation = Quaternion.Euler(90,0,0);
            var gold = Group("Inlaid rune",face);
            gold.localPosition = Vector3.forward * .026f;
            void Trace(float x,float y,float u,float v) => Tube("Fine gold",gold,new Vector3(x,y,0),new Vector3(u,v,0),.004f,"MoonGold");
            Vector2 Point(int i)
            {
                float a = Mathf.PI * i / 8;
                if (seed == 0) return new Vector2(Mathf.Sin(a)*.042f, Mathf.Cos(a)*.072f + Mathf.Sin(a)*.017f);
                if (seed == 1) return new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(i%2==1 ? .029f : i%4==0 ? .075f : .051f);
                return new Vector2(Mathf.Sin(a)*.061f*(i < 8 ? .42f : 1) + (i < 8 ? -.044f : 0)*Mathf.Sin(a), Mathf.Cos(a)*.067f);
            }
            for (int i = 0; i < 16; i++)
            {
                Vector2 a = Point(i), b = Point(i+1);
                Trace(a.x,a.y,b.x,b.y);
            }
            if (seed == 0) { Trace(0,-.072f,0,.048f); Trace(0,-.019f,-.036f,.012f); Trace(0,.004f,.033f,.037f); }
            if (seed == 2) { Trace(.015f,.026f,.059f,.026f); Trace(.037f,.005f,.037f,.047f); }
            CombineDecoration(gold, "Inscription"+seed);
            return gold.GetComponentInChildren<Renderer>();
        }
    }
}
