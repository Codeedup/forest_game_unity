using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Underfoot.Editor
{
    public static partial class UnderfootBuilder
    {
        static Transform StorybookCharacter(Transform parent, bool pip, out Transform[] feet, out Transform[] arms, out Transform hand)
        {
            const string cloth = "StorybookCloth";
            if (!palette.ContainsKey(cloth))
            {
                string path = Root + "/Materials/" + cloth + ".mat";
                var fabric = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!fabric)
                {
                    fabric = new Material(Shader.Find("Underfoot/Storybook Cloth"));
                    AssetDatabase.CreateAsset(fabric, path);
                }
                fabric.SetTexture("_Ink", palette["OakBark"].GetTexture("_Ink"));
                EditorUtility.SetDirty(fabric);
                palette.Add(cloth, fabric);
            }
            var body = Group(pip ? "Friendly gnome model" : "Hooded wanderer model", parent);
            var model = new Tailor(pip);
            model.Coat();
            model.Finish("Coat", body, Vector3.zero);
            model.Portrait();
            model.Finish(pip ? "Head and hat" : "Head and hood", body, new Vector3(0, 640, 0));
            arms = new Transform[2];
            feet = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? -1 : 1;
                string side = s < 0 ? "Left" : "Right";
                model.Boot();
                feet[i] = model.Finish(side + " boot", body, new Vector3(s * 97, 200, 0), relative: true);
                model.Sleeve(s);
                arms[i] = model.Finish(side + " arm", body, new Vector3(s * 178, 550, 0), relative: true);
            }
            hand = Group("RightHand", arms[1]);
            hand.localPosition = new Vector3(.056f, -.232f, .024f);
            if (!pip)
            {
                model.AcornLamp();
                model.Finish("Hand lantern", arms[0], new Vector3(-76, -245, 32), relative: true);
            }
            return body;
        }

        // Coordinates are thousandths of the character's base height. One baked mesh per
        // animated part keeps the embroidery, curls and tiny facial features inexpensive.
        sealed class Tailor
        {
            const int Plum = 0x703A78, Orchid = 0xAD6596, Mulberry = 0x472443;
            const int Teal = 0x277874, Jade = 0x52A898, Pine = 0x184748;
            const int Poppy = 0xC44232, Cherry = 0x81243A, Tangerine = 0xF57834;
            const int Oat = 0xFFE7B8, Flax = 0xDDA66F, Gold = 0xFFE18A, Brass = 0xD98433;
            const int Chestnut = 0x753925, Leather = 0xAC552B, Sole = 0x3C2225;
            const int Peach = 0xFFBE91, Blush = 0xF87967, Eye = 0x200F21, Spark = 0xFFF9DC, Lamp = 0xFFB446;
            readonly bool pip;
            readonly List<Vector3> points = new();
            readonly List<Vector2> uv = new();
            readonly List<Color32> paints = new();
            readonly List<int> indices = new();
            public Tailor(bool pip) { this.pip = pip; }

            public Transform Finish(string name, Transform parent, Vector3 pivot, bool relative = false)
            {
                for (int i = 0; i < points.Count; i++)
                {
                    if (!relative) points[i] -= pivot;
                    points[i] *= .001f;
                }
                var mesh = new Mesh();
                mesh.SetVertices(points);
                mesh.SetTriangles(indices, 0);
                mesh.SetUVs(0, uv);
                mesh.SetColors(paints);
                mesh.RecalculateNormals();
                string key = (pip ? "Pip" : "Walker") + name.Replace(" ", "");
                var obj = MeshShape(name, SaveMesh(key, mesh), parent, pivot * .001f, Vector3.one, "StorybookCloth");
                points.Clear(); indices.Clear(); paints.Clear(); uv.Clear();
                return obj;
            }

            // Stitch neighbouring cross sections, sharing the seam for smooth normals.
            void Ring(int color, Vector3 center, Vector3 right, Vector3 forward, int n, bool first, float shade)
            {
                byte gloss = color == Spark || color == Lamp ? (byte)255 : color == Eye ? (byte)154 :
                    color == Gold || color == Brass ? (byte)83 : (byte)0;
                byte Channel(int shift) => (byte)Mathf.Min(255, Mathf.RoundToInt(((color >> shift) & 255) * shade));
                var pigment = new Color32(Channel(16), Channel(8), Channel(0), gloss);
                int start = points.Count;
                for (int i = 0; i < n; i++)
                {
                    float a = (2 * Mathf.PI / n) * i;
                    var p = center + right * Mathf.Cos(a) + forward * Mathf.Sin(a);
                    points.Add(p);
                    uv.Add(new Vector2(p.x + .68f * p.z, p.y - .43f * p.z) * .0016f);
                    paints.Add(pigment);
                    if (first) continue;
                    int j = start + i, k = start + (i + 1) % n;
                    indices.Add(j - n); indices.Add(j); indices.Add(k);
                    indices.Add(j - n); indices.Add(k); indices.Add(k - n);
                }
            }

            void Oval(int color, float x, float y, float z, float w, float h, float d, float tilt = 0, float turn = 0, int n = 12)
            {
                var rotation = Quaternion.Euler(0, turn, tilt);
                var center = new Vector3(x, y, z);
                for (int i = 0; i <= n / 2; i++)
                {
                    float a = Mathf.PI * (2f * i / n - .5f), r = Mathf.Max(.003f, Mathf.Cos(a));
                    Ring(color, center + rotation * new Vector3(0, Mathf.Sin(a) * h, 0),
                        rotation * new Vector3(w * r, 0, 0), rotation * new Vector3(0, 0, d * r),
                        n, i == 0, .95f + .11f * Mathf.Sin(a));
                }
            }

            void Cloth(int color, params (float y, float w, float d, float z)[] rows)
            {
                for (int i = 0; i < rows.Length; i++)
                {
                    var r = rows[i];
                    Ring(color, new Vector3(0, r.y, r.z), Vector3.right * r.w, Vector3.forward * r.d,
                        32, i == 0, .82f + .2f * i / (rows.Length - 1));
                }
            }

            // A sweep with a variable radius, used for piping, wisps of hair and curling felt.
            void Curl(int color, params (float x, float y, float z, float r)[] knots)
            {
                Vector3 At(int i) => new(knots[i].x, knots[i].y, knots[i].z);
                Vector3 right = Vector3.right;
                for (int i = 0; i < knots.Length; i++)
                {
                    var axis = (At(Mathf.Min(i + 1, knots.Length - 1)) - At(Mathf.Max(0, i - 1))).normalized;
                    if (i == 0 && Mathf.Abs(axis.x) > .8f) right = Vector3.up;
                    var forward = Vector3.Cross(right, axis).normalized;
                    right = Vector3.Cross(axis, forward);
                    float r = knots[i].r;
                    Ring(color, At(i), right * r, forward * r, color == Poppy ? 24 : 10, i == 0, .97f);
                }
            }

            public void Boot()
            {
                Oval(Sole, 0, -18, -4, 63, 69, 64);
                Oval(Sole, 0,-179,39, 77,21,111, n:16);
                Oval(Chestnut, 0,-147,36, 77,50,110, n:16);
                Oval(Leather, 0,-140,82, 72,42,71);
                Oval(Chestnut, 0,-80,-3, 66,99,67);
                Oval(Leather, 0,-66,-3, 76,29,73);
                Oval(Flax, 0,-48,-3, 72,13,69);
                Oval(Gold, 0,-69,69, 12,12,6);
            }

            public void Sleeve(int side)
            {
                int main = pip ? Teal : Plum;
                Oval(main, 14*side,-77,0, 65,131,70, 12*side);
                Oval(pip ? Jade : Orchid, 35*side,-147,8, 65,62,68, 12*side);
                Oval(pip ? Pine : Mulberry, 43*side,-186,14, 57,32,59, 12*side);
                Oval(Gold, 43*side,-178,14, 58,9,61, 12*side);
                Oval(Peach, 56*side,-232,24, 47,57,49);
                Oval(Peach, 26*side,-225,54, 26,30,20, -14*side);
            }

            public void AcornLamp()
            {
                Curl(Brass, (-31,-58,0,5), (-30,-22,0,6), (0,3,0,6), (30,-22,0,6), (31,-58,0,5));
                Oval(Lamp, 0,-99,0, 45,52,45);
                Oval(Chestnut, 0,-56,0, 56,26,54);
                Oval(Gold, 0,-67,0, 57,8,55);
                Oval(Brass, 0,-141,0, 36,15,35);
                for (int i = 0; i < 4; i++)
                {
                    float a = .7854f + 1.5708f * i;
                    Oval(Brass, Mathf.Cos(a)*44,-100,Mathf.Sin(a)*44, 5,40,5);
                }
            }

            public void Coat()
            {
                // Flared lining and a second, scalloped shoulder mantle over the sleeves.
                Cloth(pip ? Pine : Mulberry, (153,1,1,0), (154,223,172,0), (167,229,178,0), (189,220,171,0));
                Cloth(pip ? Teal : Plum, (164,205,157,0), (173,235,181,0), (196,234,181,0),
                    (274,214,171,0), (374,171,145,0), (480,172,139,0), (546,195,142,0), (611,142,104,0), (640,4,4,0));
                Cloth(pip ? Jade : Orchid, (180,237,184,0), (195,237,184,0), (222,232,181,0), (225,223,176,0));
                Cloth(Gold, (181,238,185,0), (189,238,185,0));
                for (int i = 0; i < 28; i++)
                {
                    float a = 360f * i / 28;
                    Oval(Oat, Mathf.Sin(a * Mathf.Deg2Rad)*234,208,Mathf.Cos(a * Mathf.Deg2Rad)*183,
                        7,9,4, 30,a,8);
                }

                if (pip)
                {
                    Cloth(Sole, (337,185,154,0), (347,189,156,0), (389,179,151,0), (396,169,139,0));
                    Oval(Brass, 0,365,154, 47,38,12);
                    Oval(Gold, 0,368,165, 30,24,8);
                    Oval(Pine, 0,368,171, 15,16,5);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Oval(Leather, s*127,304,121, 56,67,31, s*8,s*28);
                        Oval(Chestnut, s*129,327,135, 58,36,29, s*8,s*28);
                        Oval(Gold, s*142,315,159, 11,11,6);
                    }
                }
                else
                {
                    // The sun and two gold boughs embroidered on the traveller's back.
                    Oval(Brass, 0,360,-152, 48,46,11);
                    Oval(Gold, 0,360,-161, 36,35,9);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Curl(Gold, (0,249,-178,5), (s*52,273,-170,6), (s*95,310,-147,6),
                            (s*113,365,-119,5), (s*109,407,-113,1));
                        Oval(Oat, s*47,287,-171, 11,26,7,s*9,-s*10);
                        Oval(Gold, s*83,279,-161, 26,11,8,s*6,-s*15);
                        Oval(Gold, s*80,330,-149, 12,27,9,s*30,-s*20);
                        Oval(Oat, s*122,326,-125, 27,11,9,s*31,-s*29);
                        Oval(Gold, s*103,383,-125, 12,25,8,s*25,-s*34);
                    }
                    for (int i = 0; i < 3; i++)
                        Oval(Brass, 0,275+i*74,169-i*12, 14,14,11);
                    // Cross-body satchel and scalloped flap.
                    Curl(Chestnut, (-107,568,97,20), (-67,489,136,20), (31,418,141,20), (150,353,98,20), (187,329,41,20));
                    Oval(Chestnut, 195,312,10, 72,101,84, -13);
                    Oval(Leather, 223,342,4, 54,61,80, -11);
                    Oval(Gold, 272,317,8, 9,14,13);
                }

                int trim = pip ? Pine : Mulberry;
                Cloth(trim, (456,188,148,0), (467,219,167,0), (502,200,155,0), (591,167,131,0));
                Cloth(pip ? Jade : Orchid, (471,220,167,0), (497,220,166,0), (571,205,163,0), (630,148,120,0), (665,3,3,0));
                Cloth(Gold, (475,222,169,0), (484,222,169,0));
                for (int s = -1; s <= 1; s += 2)
                {
                    Oval(pip ? Teal : Plum, 31*s,535,-164, 14,45,9, -s*51,-s*8);
                    Oval(Flax, 36*s,534,-171, 6,26,6, -s*51,-s*8);
                }
                Oval(pip ? Pine : Mulberry, 0,562,-164, 15,36,9);
                Oval(Gold, 0,519,-171, 11,11,7);

                if (pip) return;
                // Wide wool scarf gathered at the shoulder. The knot and hanging end
                // are offset so a glimpse of warm vermilion shows on both sides.
                Oval(Poppy, 0,610,8, 195,60,191, 4,0,22);
                Oval(Tangerine, 0,628,6, 201,49,198, -6,0,22);
                Oval(Poppy, -124,594,135, 63,62,66);
                Curl(Tangerine, (-121,602,153,39), (-150,551,158,40), (-140,491,170,36), (-160,426,151,32));
                Oval(Gold, -160,427,151, 35,13,34);
                for (int i = 0; i < 4; i++) Oval(Flax, -187+17*i,410,153, 7,20,8);
                Oval(Brass, -125,606,188, 38,36,16);
                Oval(Gold, -125,606,201, 26,25,9);
                Oval(Teal, -125,606,210, 16,16,9);
            }

            public void Portrait()
            {
                if (pip) Hat();
                else Hood();
                // Warm cheeks, tiny freckles and dark glass eyes with paired catchlights.
                Oval(Peach, 0,764,95, 166,144,125, n:28);
                foreach (int s in new[] { -1, 1 })
                {
                    Oval(Blush, s*105,743,187, 38,22,11, 8*s, 32*s);
                    for (int i = 0; i < 3; i++)
                        Oval(Chestnut, s*(84+14*i), (i == 1 ? 755 : 748), 211-7*i, 3,3,3,n:8);
                    Oval(Eye, s*70,785,205, 22,30,15, -6*s, 19*s, 18);
                    Oval(Spark, s*70-5,796,219, 6,7,4, n:10);
                    Oval(Flax, s*70+7,774,218, 4,4,3, n:8);
                }
                if (pip) Beard();
                else
                {
                    Oval(0xF89475, 0,750,218, 17,13,12);
                    Curl(Cherry, (-29,727,213,2), (-18,716,213,4), (0,713,215,4), (17,716,213,4), (28,727,213,2));
                    // Side-swept chestnut fringe beneath the hood.
                    Oval(Chestnut, -43,870,180, 105,34,26, 17);
                    Oval(Leather, -64,873,191, 75,15,17, 18);
                    Oval(Chestnut, 92,860,167, 67,32,30, -26);
                    for (int s = -1; s <= 1; s += 2)
                        Curl(Chestnut, (s*120,856,146,24), (s*141,813,152,18), (s*144,773,154,10), (s*132,765,160,2));
                }
            }

            void Hood()
            {
                Oval(Plum, 0,804,-11, 215,192,202, n:30);
                Curl(Plum, (10,840,-65,133), (6,869,-122,109), (-25,890,-184,82),
                    (-79,866,-244,55), (-113,816,-264,28), (-119,771,-249,6));
                Oval(Brass, -119,763,-249, 25,27,24);
                Oval(Gold, -119,772,-249, 25,7,25);
                // A blanket-stitched seam curves from the nape into the cowlick.
                for (int i = 0; i < 21; i++)
                {
                    float a = (i - 10) * .147f;
                    float t = Mathf.Sin(a);
                    float y = 716 + 56*t*t;
                    float radius = Mathf.Sqrt(1 - Mathf.Pow((y-804)/192, 2));
                    Oval(Orchid, t*radius*216, y, -11-Mathf.Cos(a)*radius*203,
                        10,5,4, t*12, -a*Mathf.Rad2Deg, 8);
                }
                // An elliptical quilted border frames the face, with small blanket stitches.
                Oval(Mulberry, 0,791,98, 194,173,78, n:30);
                for (int i = 0; i < 40; i++)
                {
                    float a = i * 9f;
                    float x = Mathf.Sin(a * Mathf.Deg2Rad), y = Mathf.Cos(a * Mathf.Deg2Rad);
                    Oval(Orchid, x*179,790+y*154,111, 38,45,46, -a);
                    if (i % 2 == 0) Oval(Gold, x*181,790+y*157,156, 5,11,4,-a+17,0,8);
                }
                // A tiny brass oak sprig pinned where the hood folds back.
                Oval(Gold, 167,879,146, 15,54,9, -26);
                Oval(Flax, 195,870,139, 15,39,9, -60);
                Oval(Brass, 153,845,157, 24,25,12);
                Oval(Teal, 153,845,168, 14,15,9);
            }

            void Hat()
            {
                Oval(Flax, 0,746,-23, 192,159,169, n:22);
                for (int i = -4; i <= 4; i++)
                {
                    float a = i * .31f;
                    Oval(i % 2 == 0 ? 0xEFC690 : 0xE5B77F,
                        Mathf.Sin(a)*146,731+Mathf.Abs(i)*7,-21-Mathf.Cos(a)*134, 43,112,46, 9, -a*Mathf.Rad2Deg, 14);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    Oval(Peach, 178*s,753,22, 62,43,32,s*44, 12*s);
                    Oval(Blush, 187*s,762,48, 35,28,15,s*44, 12*s);
                    Oval(Oat, s*151,728,113, 42,107,45, -12*s);
                }
                // A folded toadstool-red felt hat with a drooping brass bell.
                Curl(Poppy, (0,868,0,192), (0,934,0,169), (12,1015,-10,135),
                    (43,1083,-21,97), (106,1124,-32,63), (178,1117,-34,40),
                    (216,1085,-35,24), (224,1049,-34,9));
                Oval(Brass, 224,1036,-34, 36,35,36);
                Oval(Gold, 224,1035,-34, 40,9,41);
                Oval(Cherry, 0,862,0, 242,40,220, -4,0,30);
                Oval(Poppy, 0,879,0, 248,40,225, -4,0,30);
                Cloth(Cherry, (899,160,150,0), (901,197,186,0), (908,204,194,0), (952,181,175,0), (955,142,138,0));
                Cloth(Gold, (910,205,195,0), (919,202,193,0));
                // Two oak leaves and an acorn tucked into the band.
                Curl(Brass, (-104,917,177,6), (-175,1001,115,6), (-223,1060,82,2));
                Oval(Jade, -178,1017,116, 36,104,19, 32,-33);
                Oval(Teal, -211,990,103, 32,83,18, 62,-32);
                Oval(Gold, -114,920,175, 28,37,26, 23);
                Oval(Chestnut, -123,943,175, 34,21,29, 23);
            }

            void Beard()
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Oval(Oat, s*75,826,191, 44,14,14, s*-7,s*22);
                    Curl(Flax, (s*126,718,114,45), (s*104,641,143,61), (s*79,566,152,48), (s*31,527,181,6));
                }
                Oval(Oat, 0,612,139, 131,120,83, n:20);
                Curl(Oat, (-24,605,177,63), (-20,546,180,54), (3,493,169,33), (41,481,156,9), (49,490,152,1));
                for (int s = -1; s <= 1; s += 2)
                {
                    Curl(Oat, (s*101,679,172,41), (s*86,618,177,41), (s*68,577,189,26), (s*46,566,198,3));
                    Curl(Flax, (s*66,655,210,6), (s*56,607,218,7), (s*30,563,230,2));
                }
                Oval(Cherry, 0,670,217, 36,24,8);
                Oval(Blush, 0,657,222, 19,10,5);
                for (int s = -1; s <= 1; s += 2)
                    Curl(Oat, (s*4,704,230,19), (s*44,697,229,33), (s*88,681,213,30),
                        (s*130,684,194,18), (s*150,705,177,3));
                Oval(0xFC9473, 0,737,229, 60,47,53, n:20);
                Oval(Peach, -14,759,272, 17,9,5);
            }
        }
    }
}
