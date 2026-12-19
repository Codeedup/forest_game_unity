using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underfoot.Editor
{
    // All detailing is baked with the scene. No collision, runtime mesh construction or additional lights.
    public static partial class UnderfootBuilder
    {
        static void ArtPass(Transform world, Transform cave, Transform home)
        {
            var sun = RenderSettings.sun;
            sun.transform.rotation = Quaternion.Euler(39, 38, 0);
            sun.color = Hex("FFCD8C");
            sun.intensity = 1.08f;
            sun.shadowStrength = .83f;
            RenderSettings.ambientSkyColor = Hex("9CA7D6");
            RenderSettings.ambientEquatorColor = Hex("B28A91");
            RenderSettings.ambientGroundColor = Hex("657357");
            RenderSettings.fogColor = Hex("435963");
            RenderSettings.fogDensity = .06f;

            var tile = PigmentTile();
            var shader = Shader.Find("Underfoot/Painted Woodland");
            void Paint(string name, float scale, float wood, float outside)
            {
                Material material = palette[name];
                Color colour = material.color;
                material.shader = shader;
                material.color = colour;
                material.SetTexture("_Ink", tile);
                material.SetFloat("_Scale", scale);
                material.SetFloat("_Bark", wood);
                material.SetFloat("_Sunlight", outside);
                EditorUtility.SetDirty(material);
            }
            Paint("OakBark", .77f, 1, 1);
            Paint("CaveBark", 1.37f, 1, 0);
            Paint("RootWood", 4.1f, 1, 0);
            Paint("Wood", 6, .92f, 0);
            Paint("Bark", 1.65f, 1, .8f);
            Paint("BarkLight", 2.55f, .93f, .42f);
            Paint("BarkCrease", 2.7f, .9f, .45f);
            foreach (string stone in new[] { "MoonSlate", "VioletSlate", "BlueSlate" })
                Paint(stone, 5.7f, .15f, 0);
            Paint("CaveStone", 4.2f, 0, 0);
            Paint("CaveMoss", 2.15f, .06f, 0);
            Paint("Stone", 3.74f, .12f, .5f);
            Paint("Leaf", 3.3f, .04f, .65f);
            Paint("Earth", 1.8f, .18f, 1);
            Paint("Path", 2.3f, .03f, 1);
            Paint("PathWorn", 2.1f, .03f, 1);
            Paint("EarthPatch", 1.7f, .05f, 1);
            foreach (string name in new[] { "Moss", "DarkMoss", "MossLight", "Clover", "Canopy", "CanopyLight", "Sage" })
                Paint(name, 1.5f, .06f, .87f);
            Colour("FernShadow", "387063");
            Colour("FernLight", "A3BA57");
            Colour("HoneyLeaf", "D9953F");
            Colour("OldBrass", "D79043");
            Colour("FireSeed", "FFD174", true);
            palette["FireSeed"].SetColor("_EmissionColor", Hex("FFAD46") * 2.85f);
            palette["GlowHoney"] = Glow("GlowHoney", "FF9C37", .58f, 0);

            var grove = Group("The oak's low boughs", world);
            LowBoughs(grove);
            CombineDecoration(grove, "Boughs");
            var arch = Group("The swallowtail gate", world);
            arch.position = cave.position;
            arch.rotation = cave.rotation;
            Gate(arch);
            CombineDecoration(arch, "OakGate");
            var ground = Group("Worn path and ferns", world);
            PathAndFerns(ground);
            CombineDecoration(ground, "OakPath");
            var vault = Group("Vault branches, seed lights and sedges", cave);
            VaultBranches(vault);
            CombineDecoration(vault, "OakVault");
            Object.DestroyImmediate(foldedLeaf);
            foreach (var renderer in vault.GetComponentsInChildren<MeshRenderer>())
                renderer.gameObject.layer = ShelteredLayer;
            foreach (var group in new[] { grove, arch, ground, vault })
                foreach (var renderer in group.GetComponentsInChildren<MeshRenderer>())
                    if (renderer.sharedMaterial == palette["GlowHoney"] || group == ground || group == vault)
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // A seamless four-channel tile: combed grain, mottled pigment, broken canopy, dry-brush flecks.
        // The wrap blend and the mip chain are computed once at authoring time.
        static Texture2D PigmentTile()
        {
            const int n = 512;
            string path = Root + "/Materials/WoodlandPigments.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!tile)
            {
                tile = new Texture2D(n, n, TextureFormat.RGBA32, true, true) { name = "WoodlandPigments" };
                AssetDatabase.CreateAsset(tile, path);
            }
            var pixels = new Color32[n * n];
            var random = new System.Random(70);
            for (int row = 0; row < n; row++)
                for (int col = 0; col < n; col++)
                {
                    float x = col / (float)n, y = row / (float)n;
                    float Noise(float sx, float sy, float offset = 0)
                    {
                        float a = x * sx + 63.51f + offset, b = y * sy + 63.16f;
                        float low = Mathf.Lerp(Mathf.PerlinNoise(a, b), Mathf.PerlinNoise(a - sx, b), Smooth(0, 1, x));
                        float high = Mathf.Lerp(Mathf.PerlinNoise(a, b - sy), Mathf.PerlinNoise(a - sx, b - sy), Smooth(0, 1, x));
                        return Mathf.Lerp(low, high, Smooth(0, 1, y));
                    }
                    float m = Noise(6, 8);
                    float l = Noise(17, 19);
                    float f = Noise(53, 68);
                    float b = m * 1.32f + Noise(19, 5) * .45f;
                    float groove = Noise(22, 4, b);
                    float grain = Noise(77, 11, b * 3.5f);
                    float cut = Smooth(.25f, .48f, groove);
                    float wood = Mathf.Clamp01(.52f + .91f * (groove - .5f) + .74f * (grain - .5f)
                        + .22f * (f - .5f) - .3f * (1 - cut) + .1f * cut * (1 - Smooth(.48f, .54f, groove)));
                    float paint = .5f + (m - .5f) * .43f + (l - .5f) * .61f + (f - .5f) * .76f;
                    float sun = Smooth(.36f, .63f, m * .69f + l * .31f);
                    float flecks = Smooth(.66f, .86f, f + Range(random, -.11f, .11f));
                    pixels[row * n + col] = new Color(wood, Mathf.Clamp01(paint), sun, flecks);
                }
            tile.SetPixels32(pixels);
            tile.wrapMode = TextureWrapMode.Repeat;
            tile.filterMode = FilterMode.Trilinear;
            tile.anisoLevel = 3;
            tile.Apply(true);
            EditorUtility.SetDirty(tile);
            return tile;
        }

        // Pointed folded leaf; the ridge catches light. Both faces are drawn for the tiny walker.
        static Mesh foldedLeaf;
        static Mesh FoldedLeaf()
        {
            if (foldedLeaf) return foldedLeaf;
            var v = new Vector3[] { Vector3.zero, new(-.23f,.12f,.39f), new(0,.21f,.44f),
                new(.23f,.12f,.39f), new(-.15f,.13f,.73f), new(.15f,.13f,.73f), new(0,.04f,1) };
            int[] t = { 0, 1, 2, 0, 2, 3, 1, 4, 2, 2, 5, 3, 2, 4, 6, 2, 6, 5 };
            var vertices = new List<Vector3>(v);
            vertices.AddRange(v);
            var triangles = new List<int>(t);
            for (int i = t.Length - 1; i >= 0; i--) triangles.Add(t[i] + v.Length);
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            foldedLeaf = mesh;
            return foldedLeaf;
        }

        static void Frond(Transform group, Mesh leaf, Vector3 origin, float angle, float size, string shade)
        {
            var turn = Quaternion.Euler(0, angle, 0);
            Vector3 Stem(float t) => origin + turn * new Vector3(.1f * t * t, t * (1.65f - 1.28f * t), t) * size;
            MeshShape("Curved fern spine", RootMesh(new[] { Stem(0), Stem(.28f), Stem(.5f), Stem(.78f), Stem(1) },
                new[] { size * .022f, size * .015f, size * .011f, size * .008f, size * .003f }), group, Vector3.zero, Vector3.one, shade);
            for (int i = 0; i < 7; i++)
                foreach (int side in new[] { -1, 1 })
                {
                    float t = .21f + i * .112f + side * .018f;
                    float length = size * (.33f - .16f * t) * (i == 0 ? .76f : 1);
                    MeshShape("Paired pinna", leaf, group, Stem(t), new Vector3(.8f, 1, 1) * length,
                        i >= 5 && shade == "Moss" ? "FernLight" : shade)
                        .localRotation = turn * Quaternion.Euler(-32 + t * 48, side * (76 - t * 42), -side * 15);
                }
        }

        // Lower scaffold branches bring the oak's silhouette into the opening at human eye level.
        static void LowBoughs(Transform group)
        {
            var leaf = FoldedLeaf();
            var random = new System.Random(117);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 Bough(float x, float y, float z) => new Vector3(side * x, y + .32f * side, z);
                Vector3[] limb = { Bough(.91f,1.39f,2.0f), Bough(1.41f,1.76f,1.85f), Bough(1.77f,2.33f,1.6f),
                    Bough(2.25f,2.61f,1.37f), Bough(2.71f,2.66f,1.19f), Bough(3.17f,3.01f,.86f),
                    Bough(3.52f,3.19f,.7f), Bough(3.92f,3.05f,.42f) };
                MeshShape("Old reaching arm", RootMesh(limb, new[] { .42f,.37f,.29f,.22f,.18f,.12f,.073f,.014f }),
                    group, Vector3.zero, Vector3.one, "OakBark");
                for (int i = 2; i < limb.Length - 1; i++)
                {
                    var from = limb[i];
                    var tip = from + new Vector3(side * (i % 2 == 0 ? .27f : -.18f), Range(random,.45f,1),
                        Range(random,-.7f,.35f));
                    var stem = new[] { from, Vector3.Lerp(from,tip,.5f) + Vector3.left * .11f, tip };
                    MeshShape("Branch fork", RootMesh(stem, new[] { .102f,.067f,.023f }),
                        group, Vector3.zero, Vector3.one, "Bark");
                    for (int j = 0; j < 4; j++)
                    {
                        Vector3 heart = tip + new Vector3(Range(random,-.43f,.43f),Range(random,0,.3f),Range(random,-.36f,.36f));
                        string hue = j == 0 ? "HoneyLeaf" : j == 1 ? "CanopyLight" : "Canopy";
                        Shape("Dappled leaf cluster", PrimitiveType.Sphere, group, heart, new Vector3(.93f,.48f,.79f), hue)
                            .localRotation = Quaternion.Euler(Range(random,-24,24),j * 63,Range(random,-16,19));
                        for (int k = 0; k < 23; k++)
                        {
                            float angle = 360 * k / 23f;
                            var turn = Quaternion.Euler(Range(random,-31,34),angle,Range(random,-33,32));
                            MeshShape("Leaf feather", leaf, group, heart + turn * Vector3.forward * .29f,
                                Vector3.one * Range(random,.13f,.36f), k % 3 == 0 ? "CanopyLight" : hue).localRotation = turn;
                        }
                    }
                    Ivy(group, leaf, Vector3.Lerp(limb[i], limb[i + 1], .4f), Range(random,.49f,1.2f), i * 27);
                }
            }
            // Fluting sweeps round the old wood in the otherwise bare strip above the house.
            for (int i = -9; i <= 10; i++)
            {
                float start = -.7f + i * .15f;
                var points = new Vector3[13];
                var radii = new float[points.Length];
                for (int j = 0; j < points.Length; j++)
                {
                    float y = 1.07f + .22f * Mathf.Sin(i * 4.32f) + j * .36f;
                    float phi = start + .07f * Mathf.Sin(y * 1.8f + i * 3.75f);
                    Vector3 n = new Vector3(Mathf.Sin(phi), 0, -Mathf.Cos(phi));
                    points[j] = OakPoint(n * (OuterRadius(phi, y) - .028f) + Vector3.up * y);
                    radii[j] = .026f + .075f * Mathf.Sin(Mathf.PI * j / (points.Length - 1));
                }
                MeshShape("Bark seam", RootMesh(points,radii), group, Vector3.zero, Vector3.one,
                    i % 3 == 0 ? "Bark" : "OakBark");
            }
        }

        static void Ivy(Transform parent, Mesh leaf, Vector3 top, float length, float phase)
        {
            const int count = 12;
            float r = Mathf.Min(length, .72f);
            var points = new Vector3[count];
            var radii = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                points[i] = top + new Vector3(Mathf.Sin(t * 5 + phase) * t * r * .13f, -t * length, t * r * .046f);
                radii[i] = (.009f - t * .007f) * r;
                if (i < 1) continue;
                var turn = Quaternion.Euler(30 + 28 * t, phase + i * 127, Mathf.Cos(phase + i) * 25);
                MeshShape("Trailing ivy", leaf, parent, points[i], new Vector3(1.4f,1,1) * ((.19f - .091f * t) * r),
                    i % 4 == 0 ? "HoneyLeaf" : i % 3 == 1 ? "FernShadow" : "MossLight").localRotation = turn;
            }
            MeshShape("Hanging vine", RootMesh(points, radii), parent, Vector3.zero, Vector3.one, "DarkMoss");
        }

        // A line of tiny gilt oak leaves and hanging seed lanterns around the portal.
        static void Gate(Transform parent)
        {
            var leaf = FoldedLeaf();
            var random = new System.Random(312);
            var rim = OnCylinder(DoorOutline(.325f), OakOuter + .1f);
            var radii = new float[rim.Count];
            for (int i = 0; i < rim.Count; i++)
            {
                rim[i] -= Vector3.forward * Mathf.Max(0, (.5f - rim[i].y) * .07f);
                radii[i] = .007f;
                if (i == 0) continue;
                for (int k = 0; k < 4; k++)
                {
                    Vector3 at = Vector3.Lerp(rim[i-1], rim[i], k * .25f);
                    Vector3 tangent = (rim[i] - rim[i-1]).normalized;
                    var blade = Quaternion.LookRotation(tangent, Vector3.back) * Quaternion.Euler(-15, k % 2 == 0 ? 52 : -52, 0);
                    MeshShape("Gilded oak leaf", leaf, parent, at, Vector3.one * .056f,
                        (k + i) % 3 == 0 ? "OldBrass" : k == 0 ? "HoneyLeaf" : "Gold").localRotation = blade;
                }
                if (i % 3 == 1) Shape("Seed pearl", PrimitiveType.Sphere, parent, rim[i], Vector3.one * .019f, "FireSeed");
            }
            MeshShape("Inlaid gold vine", RootMesh(rim.ToArray(), radii), parent, Vector3.zero, Vector3.one, "OldBrass");
            foreach (int side in new[] { -1, 1 })
            {
                var tip = new Vector3(side * .399f, .625f, -2.173f);
                MeshShape("Lantern bracket", RootMesh(new[] { new Vector3(side*.42f,.55f,-1.91f),
                    tip + new Vector3(side*.047f,0,.12f), tip + new Vector3(0,.028f,.038f), tip },
                    new[] { .044f,.025f,.016f,.006f }), parent, Vector3.zero, Vector3.one, "BarkLight");
                Tube("Silk", parent, tip, tip + Vector3.down * .16f, .003f, "OldBrass");
                SeedLantern(parent, tip + Vector3.down * .19f, .078f);
                for (int i = 0; i < 6; i++)
                {
                    Vector3 at = new Vector3(side * (.34f + i * .042f), .006f, -2.108f + .09f * i / 5);
                    Frond(parent,leaf,at,side * Range(random,75,173),Range(random,.08f,.2f),i % 2 == 0 ? "Moss" : "FernShadow");
                }
                for (int i = 0; i < 7; i++)
                {
                    float phi = side * (.205f + i * .027f);
                    float y = Range(random,.76f,1.1f);
                    var at = new Vector3(Mathf.Sin(phi),0,-Mathf.Cos(phi)) * (OuterRadius(phi,y) + .012f) + Vector3.up * y;
                    Shape("Moss shelf",PrimitiveType.Sphere,parent,at,new Vector3(.159f,.077f,.22f),"Moss");
                    Ivy(parent,leaf,at + Vector3.back * .055f,Range(random,.16f,.47f),i * 47);
                }
            }
            // A bold amber star set in the ancient knot, legible even from the initial clearing.
            var star = new Vector3(0,1.13f,-2.11f);
            Shape("Heart knot",PrimitiveType.Sphere,parent,star + Vector3.forward*.105f,new Vector3(.48f,.58f,.20f),"BarkCrease");
            for (int i = 0; i < 8; i++)
            {
                Quaternion turn = Quaternion.Euler(0,0,45 * i);
                var spoke = turn * Vector3.up;
                var across = turn * Vector3.right;
                float reach = (i % 2 == 0 ? .214f : .145f);
                var edge = new[] { star + spoke * .056f, star + spoke * .107f + across * .025f, star + spoke * reach,
                    star + spoke * .107f - across * .025f, star + spoke * .056f };
                MeshShape("Star point",RootMesh(edge,new[] {.009f,.012f,.006f,.012f,.009f}),parent,Vector3.zero,Vector3.one,"OldBrass");
            }
            Shape("Golden heart",PrimitiveType.Sphere,parent,star,new Vector3(.105f,.137f,.073f),"FireSeed");
            Shape("Crest halo",PrimitiveType.Quad,parent,star + Vector3.back*.033f,new Vector3(.63f,.73f,1),"GlowHoney");
        }

        static void SeedLantern(Transform group, Vector3 at, float size)
        {
            Shape("Honey seed",PrimitiveType.Sphere,group,at,new Vector3(.68f,1,.68f)*size,"FireSeed");
            MeshShape("Acorn crown",cap,group,at + Vector3.up * (.24f*size),new Vector3(.92f,.72f,.92f) * size,"OldBrass");
            Shape("Brass finial",PrimitiveType.Sphere,group,at - Vector3.up*(.5f*size),Vector3.one*(.21f*size),"OldBrass");
            for (int i = 0; i < 4; i++)
            {
                Vector3 side = Quaternion.Euler(0,90*i,0) * Vector3.forward;
                var rib = new[] { at + (side*.27f + Vector3.up*.33f)*size, at + side*(.37f*size),
                    at + (side*.3f - Vector3.up*.32f)*size, at - Vector3.up*(.5f*size) };
                MeshShape("Wire basket",RootMesh(rib,new[]{.031f*size,.031f*size,.031f*size,.031f*size}),
                    group,Vector3.zero,Vector3.one,"OldBrass");
            }
            Shape("Honey halo",PrimitiveType.Quad,group,at + Vector3.back * (.36f*size),new Vector3(4.4f,4.4f,1)*size,"GlowHoney");
        }

        static void PathAndFerns(Transform group)
        {
            var leaf = FoldedLeaf();
            var random = new System.Random(272);
            var path = TrailCurve();
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            // The darkest clover patches are .0031 m high. The ribbon needs to clear
            // every patch, but still tuck under the .004 m stone floor in the arch.
            const float surface = .0037f;
            float walked = 0, sprig = .16f;
            for (int j = 0; j < path.Count; j++)
            {
                Vector3 p = path[j];
                Vector3 tangent = (path[Mathf.Min(j+1, path.Count-1)] - path[Mathf.Max(0,j-1)]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up,tangent);
                int i = j / TrailSteps, k = j % TrailSteps;
                float width = Mathf.Lerp(.06f,.116f,j / (float)TrailSteps) + Range(random,-.008f,.008f);
                int n = vertices.Count;
                vertices.Add(p - side * width + Vector3.up * surface);
                vertices.Add(p + side * (width + .01f * Mathf.Sin(j * .38f)) + Vector3.up * surface);
                if (j > 0)
                {
                    triangles.AddRange(new[] { n-2,n,n+1,n-2,n+1,n-1 });
                    walked += Vector3.Distance(p, path[j-1]);
                }
                // A gold leaf motif, like the hood embroidery, points into the oak.
                if (walked >= sprig && j < path.Count-4)
                {
                    var centre = p + Vector3.up * (surface + .0005f) - tangent * (walked - sprig);
                    var turn = Quaternion.LookRotation(tangent);
                    for (int stem = -1; stem <= 1; stem++)
                        MeshShape("Gold leaf trail", leaf, group, centre + side * (.004f * stem),
                            new Vector3(.021f,.007f,stem == 0 ? .036f : .025f), stem == 0 ? "Amber" : "Gold")
                            .localRotation = turn * Quaternion.Euler(0, stem * 42, 0);
                    sprig += .172f;
                }
                if (k % 3 != 0 || i == 0 || j == path.Count-1) continue;
                int sign = (i+k)%2 == 0 ? 1 : -1;
                for (int g = 0; g < 3; g++)
                {
                    Vector3 chip = p + side * (sign * Range(random,.104f,.143f)) + tangent * Range(random,-.024f,.024f);
                    Shape("Path gravel",PrimitiveType.Sphere,group,chip,new Vector3(.033f,.013f,.026f)*Range(random,.4f,1.2f),
                        g == 0 ? "PathWorn" : "Stone");
                }
                if (j < path.Count - 1 - TrailSteps && k % 2 == 0)
                    Frond(group,leaf,p + side * (sign * .165f),Range(random,0,360),Range(random,.042f,.106f),k == 0 ? "Moss" : "FernShadow");
            }
            var road = new Mesh();
            road.SetVertices(vertices);
            road.SetTriangles(triangles,0);
            road.RecalculateNormals();
            MeshShape("Amber footpath",road,group,Vector3.zero,Vector3.one,"PathWorn");

            // The main vegetation reads at human height. Small ferns lead into the change of scale.
            for (int i = 0; i < 70; i++)
            {
                float angle = i * 2.39996f;
                float distance = Range(random,2.5f,4.7f);
                Vector3 p = new Vector3(Mathf.Cos(angle)*distance,0,Mathf.Sin(angle)*distance);
                if (InsideOakFootprint(p,.47f) || NearOakTrail(p,.65f) || (Mathf.Abs(p.x)<1.4f && p.z < -1)) continue;
                float size = Range(random,.17f,.54f);
                for (int k = 0; k < 5; k++)
                    Frond(group,leaf,p,Range(random,-18,18)+k*72,size*Range(random,.64f,1.24f),
                        k == 2 ? "FernLight" : k % 2 == 0 ? "Moss" : "FernShadow");
            }
            foreach (int side in new[] {-1,1})
                for (int i = 0; i < 7; i++)
                {
                    var p = HollowCentre + new Vector3(side*(.72f+.07f*Mathf.Sin(i*.6f)),0,(i-3)*.21f);
                    for (int j = 0; j < 3; j++)
                        Frond(group,leaf,p,120*j + Range(random,0,45),Range(random,.094f,.242f),j==0 ? "Moss" : "FernShadow");
                }
        }

        static void VaultBranches(Transform group)
        {
            var leaf = FoldedLeaf();
            var random = new System.Random(602);
            // Forking limbs bow in from the side walls below the existing ribs.
            for (int i = 0; i < 9; i++)
            {
                float phi = (.56f + i * .65f);
                float baseY = .49f + Range(random,0,.55f);
                if (phi > 1.48f && phi < 2.42f) baseY += .85f; // keep the waterfall clear
                foreach (int side in new[]{ -1,1 })
                {
                    var points = new Vector3[10];
                    var radii = new float[10];
                    for (int j = 0; j < points.Length; j++)
                    {
                        float t = j / (points.Length - 1f);
                        float y = baseY + .83f*t + .49f*Mathf.Sin(t * 2.73f) + side*.13f*t;
                        float a = phi + side*(t*t*.45f) + .07f*Mathf.Sin(4*t);
                        var n = new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a));
                        float inset = -.04f + .37f * Mathf.Sin(Mathf.PI*t);
                        points[j] = n*(InnerWall(a,y)-inset) + Vector3.up*y;
                        radii[j] = .092f - .077f*t;
                        if (j >= 3 && j <= 7)
                        {
                            Shape("Velvet moss",PrimitiveType.Sphere,group,points[j]+Vector3.up*radii[j],
                                new Vector3(.203f,.091f,.17f),j % 3 == 1 ? "Moss" : "DarkMoss");
                            Ivy(group,leaf,points[j],Range(random,.24f,.79f),j*75+i*27);
                        }
                    }
                    MeshShape("Vault fork",RootMesh(points,radii),group,Vector3.zero,Vector3.one,side==1 ? "RootWood" : "CaveBark");
                    if (side == 1 && i != 2)
                    {
                        Vector3 low = points[6] + Vector3.down * Range(random,.24f,.62f);
                        Tube("Pendant stem",group,points[6],low,.003f,"OldBrass");
                        SeedLantern(group,low,.068f);
                    }
                }
                // A spiral of small bracts catches the high skylight.
                var crown = new Vector3[14];
                var taper = new float[14];
                for (int j = 0; j < crown.Length; j++)
                {
                    float y = 2.48f + j*.202f, a = phi + j*.072f;
                    var n = new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a));
                    crown[j] = n*(InnerWall(a,y)-Mathf.Sin(j*.24f)*.18f) + Vector3.up*y;
                    taper[j] = .07f-.004f*j;
                    if (j%2 == 1)
                        MeshShape("Vault bract",leaf,group,crown[j],new Vector3(.62f,.3f,.34f),j%3 == 0 ? "HoneyLeaf" : "FernShadow")
                            .localRotation = Quaternion.LookRotation(-n + Vector3.up*.67f);
                }
                MeshShape("Vault spiral",RootMesh(crown,taper),group,Vector3.zero,Vector3.one,"BarkLight");
            }

            foreach (int side in new[] { -1,1 })
            {
                // Woven rails mirror the real bridge guards. Low enough to see the action from the bank.
                var rail = new Vector3[29];
                var width = new float[rail.Length];
                for (int i = 0; i < rail.Length; i++)
                {
                    float t = i/(rail.Length-1f);
                    var post = new Vector3(side*.089f,BankHeight-.03f,-.36f+t*1.12f);
                    rail[i] = post + Vector3.up * (.072f + .011f*Mathf.Cos(t * Mathf.PI * 8));
                    width[i] = .004f;
                    if (i % 7 != 0) continue;
                    Tube("Bridge stem",group,post,rail[i],.007f,"BarkLight");
                    Shape("Bronze knot",PrimitiveType.Sphere,group,rail[i],Vector3.one*.019f,"OldBrass");
                    Shape("Dew lantern",PrimitiveType.Sphere,group,rail[i]+Vector3.up*.008f,Vector3.one*.011f,"FireSeed");
                }
                MeshShape("Plaited bridge vine",RootMesh(rail,width),group,Vector3.zero,Vector3.one,"BarkLight");

                // Tangled reed tufts on drier parts of the banks. The central walk remains clear.
                for (int i = 0; i < 64; i++)
                {
                    float x = Range(random,-1.42f,1.42f);
                    float z = RiverCentre(x) + side * (RiverHalfWidth(x) + Range(random,.012f,.102f));
                    if (Mathf.Abs(x)<.165f || x*x+z*z > 2.15f) continue;
                    var at = new Vector3(x,FloorHeight(x,z)-.005f,z);
                    float height = Range(random,.017f,.067f);
                    for (int j = 0; j < 7; j++)
                        MeshShape("Sedge",leaf,group,at,new Vector3(.27f,.5f,1)*height*Range(random,.61f,1.19f),
                            j % 2 == 0 ? "FernShadow" : "MossLight")
                            .localRotation = Quaternion.Euler(Range(random,-76,-32),j*137,0);
                    if (i % 4 == 0)
                    {
                        var tip = at + Vector3.up * height;
                        Tube("Reed stem",group,at,tip,.001f,"Moss");
                        Shape("Reed seed",PrimitiveType.Sphere,group,tip,new Vector3(.005f,.012f,.005f),"HoneyLeaf");
                    }
                }
            }
        }
    }
}
