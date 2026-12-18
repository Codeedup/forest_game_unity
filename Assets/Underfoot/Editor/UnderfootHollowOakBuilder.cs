using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Underfoot.Editor
{
    // The old guardian oak, rebuilt as a great hollow trunk with a river running through it.
    // At 1.7 m it is simply a very old, very large tree; at 8 cm its hollow is a cathedral and the river is wide.
    // Local oak frame: origin at the trunk centre on the ground, local -Z points out through the small door.
    public static partial class UnderfootBuilder
    {
        static readonly Vector3 OakCentre = new Vector3(.12f, 0, 3.6f);
        const float OakOuter = 2f, OakInner = 1.6f, OakHeight = 12.5f, OakDoorYaw = -40;
        const float DoorHalfWidth = .25f, DoorSpring = .5f, DoorFrame = .17f, DoorCutMargin = .06f;
        const float BankHeight = .14f, RiverBed = .02f, WaterLevel = .075f, BankSlope = .09f;
        const float HutAngle = -.733f; // the root home sits against the trunk here, in local oak angle
        static Quaternion OakRotation => Quaternion.Euler(0, OakDoorYaw, 0);
        static Vector3 OakPoint(Vector3 local) => OakCentre + OakRotation * local;
        static Vector3 OakDoorOutside => OakPoint(new Vector3(0, 0, -2.3f));
        // Around the tip of the right guardian root, clear of the leaf, mushrooms and stones.
        static readonly Vector3[] oakTrail = {
            new Vector3(.3f, 0, -.6f), new Vector3(1f, 0, -.72f), new Vector3(1.65f, 0, -.2f),
            new Vector3(1.98f, 0, .55f), new Vector3(1.9f, 0, 1.35f) };

        public static Vector3[] OakTrailForVerification()
        {
            var points = new List<Vector3>(oakTrail) { OakDoorOutside };
            return points.ToArray();
        }

        static void OakPalette()
        {
            Colour("CaveBark", "6B4E40"); Colour("CaveMoss", "40573B"); Colour("CaveStone", "6F7782");
            // The oak's own bark is a touch warmer and lighter than the ring trees, so it reads as the landmark.
            Colour("OakBark", "7A5A45"); Colour("RiverShade", "1D5568", true);
            palette["RiverShade"].SetColor("_EmissionColor", Hex("1D5568") * .25f);
            Colour("GlowCapTrail", "63D9D2", true); palette["GlowCapTrail"].SetColor("_EmissionColor", Hex("7FF3E8") * 2.8f);
            palette["GlowPool"] = Glow("GlowPool", "5FEDE0", .32f, 0);
            palette["GlowRiverCore"] = Glow("GlowRiverCore", "4FE0D8", .2f, 1);
            Colour("GlowCap", "63D9D2", true); palette["GlowCap"].SetColor("_EmissionColor", Hex("63E6DC") * 1.7f);
            Colour("GlowGill", "B8FFF4", true); palette["GlowGill"].SetColor("_EmissionColor", Hex("B8FFF4") * 2.4f);
            Colour("GlowStem", "D8EEE8", true); palette["GlowStem"].SetColor("_EmissionColor", Hex("A8E8E0") * .35f);
            Colour("Foam", "E8FBFF", true); palette["Foam"].SetColor("_EmissionColor", Hex("CFF6FF") * .9f);
            Colour("RiverWater", "17607A", true);
            var river = palette["RiverWater"];
            river.shader = Shader.Find("Underfoot/Spring Water");
            river.SetColor("_ShimmerColor", Hex("6FF0FF") * 1.2f);
            river.SetFloat("_ShimmerScale", 9); river.SetFloat("_ShimmerSpeed", 1.3f);
            // Low gloss: a shiny surface would mirror the bright dusk sky and wash the river out inside the trunk.
            river.SetFloat("_Glossiness", .25f);
            river.SetColor("_EmissionColor", Hex("1E95AA") * .32f);
            palette["GlowFalls"] = Glow("GlowFalls", "BFF6FF", .35f, 1);
            palette["GlowSkylight"] = Glow("GlowSkylight", "C8DAFF", 1.1f, 0);
            palette["GlowDoorSpill"] = Glow("GlowDoorSpill", "7FE6D8", .22f, 0);
        }

        // The rippled inner wall radius at a local oak angle and height (shared by the mesh and anything placed against it).
        static float InnerWall(float phi, float y)
        {
            float door = Smooth(.3f, .5f, Mathf.Abs(WrapAngle(phi)));
            // Broad undulations plus fine vertical grain, so the hall reads as the inside of living wood.
            float ripple = .028f * Mathf.Sin(7 * phi + .3f + y * .4f) + .014f * Mathf.Sin(17 * phi - y * 1.1f)
                + .011f * Mathf.Sin(43 * phi + y * .5f) + .007f * Mathf.Sin(77 * phi - y * .9f);
            return InnerRadius(y) * (1 + ripple * door);
        }

        static float OuterRadius(float phi, float y)
        {
            float r0 = OakOuter - .55f * Mathf.Pow(Mathf.Max(0, y) / OakHeight, 1.2f);
            float door = Smooth(.24f, .45f, Mathf.Abs(WrapAngle(phi)));
            float keep = Mathf.Min(door, Smooth(.35f, .6f, Mathf.Abs(WrapAngle(phi - HutAngle))));
            float flute = .035f * Mathf.Sin(9 * phi + .6f + y * .12f) + .018f * Mathf.Sin(23 * phi + y * 1.7f) + .01f * Mathf.Sin(41 * phi - y * 2.3f);
            // Five buttress roots flare out at the foot of the old oak.
            float flare = .75f * Mathf.Exp(-Mathf.Max(y, 0) * 1.6f) * Mathf.Pow(.5f + .5f * Mathf.Sin(5 * phi + 1.3f), 3);
            return r0 * (1 + flute * keep) + flare * keep;
        }

        // A point against the inner wall, in the direction of a local (x, z), pulled in by 'inset'.
        static Vector3 AgainstWall(float x, float z, float y, float inset, out Vector3 inward)
        {
            float phi = Mathf.Atan2(x, -z);
            Vector3 outward = new Vector3(Mathf.Sin(phi), 0, -Mathf.Cos(phi));
            inward = -outward;
            return outward * (InnerWall(phi, y) - inset) + Vector3.up * y;
        }

        static bool InsideOakFootprint(Vector3 p, float margin)
        {
            Vector3 d = p - OakCentre; d.y = 0;
            return d.magnitude < OakOuter + margin;
        }

        static bool NearOakTrail(Vector3 p, float distance)
        {
            var points = OakTrailForVerification();
            for (int i = 0; i < points.Length - 1; i++)
                if (DistanceToPath(p, points[i], points[i + 1]) < distance) return true;
            return false;
        }

        static float Smooth(float a, float b, float v) { float t = Mathf.Clamp01((v - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float WrapAngle(float a) => Mathf.Repeat(a + Mathf.PI, Mathf.PI * 2) - Mathf.PI;
        static float RiverCentre(float x) => .2f + .25f * Mathf.Sin(1.3f * x);
        static float RiverHalfWidth(float x) => .5f + .05f * Mathf.Sin(2 * x);

        static float InnerRadius(float y)
        {
            if (y <= 2.1f) return OakInner;
            if (y >= 5.2f) return .32f;
            float a = Mathf.Asin(Mathf.Clamp01((y - 2.1f) / 3.1f));
            return .34f + (OakInner - .34f) * Mathf.Cos(a);
        }

        static bool InDoor(float x, float y, float grow)
        {
            float hw = DoorHalfWidth + grow;
            if (Mathf.Abs(x) >= hw) return false;
            return y < DoorSpring || x * x + (y - DoorSpring) * (y - DoorSpring) < hw * hw;
        }

        // ---------------------------------------------------------------- trunk, door and canopy

        static void HollowTrunk(Transform parent)
        {
            var shell = Group("Hollow oak trunk", parent);
            shell.position = OakCentre; shell.rotation = OakRotation;
            var outer = MeshShape("Fluted outer bark", SaveMesh("OakOuterBark", TrunkSurface(true)), shell, Vector3.zero, Vector3.one, "OakBark");
            outer.gameObject.AddComponent<MeshCollider>().sharedMesh = outer.GetComponent<MeshFilter>().sharedMesh;
            var inner = MeshShape("Vaulted inner wall", SaveMesh("OakInnerWall", TrunkSurface(false)), shell, Vector3.zero, Vector3.one, "CaveBark");
            inner.gameObject.AddComponent<MeshCollider>().sharedMesh = inner.GetComponent<MeshFilter>().sharedMesh;
            inner.gameObject.layer = ShelteredLayer;

            // The small door: a smooth arched passage through the bark, framed by a curling root.
            var door = Group("Small arched door into the hollow", shell);
            var clear = DoorOutline(DoorHalfWidth);
            var wide = DoorOutline(DoorHalfWidth + DoorFrame);
            var tunnel = MeshShape("Door passage through the bark", SaveMesh("OakDoorTunnel",
                Strip(OnCylinder(clear, OakInner - .005f), OnCylinder(clear, OakOuter + .005f))), door, Vector3.zero, Vector3.one, "RootWood");
            tunnel.gameObject.AddComponent<MeshCollider>().sharedMesh = tunnel.GetComponent<MeshFilter>().sharedMesh;
            MeshShape("Outer door surround", SaveMesh("OakDoorFlangeOuter", Strip(OnCylinder(clear, OakOuter + .006f), OnCylinder(wide, OakOuter + .006f))),
                door, Vector3.zero, Vector3.one, "OakBark");
            OakBarkDressing(shell);
            MeshShape("Inner door surround", SaveMesh("OakDoorFlangeInner", Strip(OnCylinder(clear, OakInner - .006f), OnCylinder(wide, OakInner - .006f))),
                door, Vector3.zero, Vector3.one, "CaveBark").gameObject.layer = ShelteredLayer;
            DoorFrameRoot(door, "Curling root door frame", "OakDoorFrame", OakOuter + .035f, .065f, .035f, "BarkLight", true, 0);
            DoorFrameRoot(door, "Inner root door frame", "OakDoorFrameInner", OakInner - .025f, .04f, .015f, "BarkLight", true, ShelteredLayer);
            // Box backstops: nothing can slip between the passage and the cut edge of the bark.
            float mid = -(OakInner + OakOuter) * .5f;
            foreach (int side in new[] { -1, 1 })
                Backstop(door, "Door jamb backstop", new Vector3(side * (DoorHalfWidth + .1f), .45f, mid), new Vector3(.2f, .9f, .62f));
            Backstop(door, "Door lintel backstop", new Vector3(0, DoorSpring + DoorHalfWidth + .1f, mid), new Vector3((DoorHalfWidth + .2f) * 2, .2f, .62f));
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * (.18f + i * .13f);
                Vector2 p = new Vector2(Mathf.Cos(a) * (DoorHalfWidth + .08f), DoorSpring + Mathf.Sin(a) * (DoorHalfWidth + .08f));
                Shape("Moss on the door frame", PrimitiveType.Sphere, door, new Vector3(p.x, p.y + .05f, -Mathf.Sqrt(OakOuter * OakOuter - p.x * p.x) - .07f),
                    new Vector3(.09f, .035f, .07f), i % 2 == 0 ? "DarkMoss" : "Moss");
            }
        }

        // Burls, a moss skirt round the buttresses and moss on the north side: the old oak's own character (decoration only).
        static void OakBarkDressing(Transform shell)
        {
            var dressing = Group("Old oak burls and moss (combined)", shell);
            var random = new System.Random(13);
            bool Clear(float phi) => Mathf.Abs(WrapAngle(phi)) > .55f && Mathf.Abs(WrapAngle(phi - HutAngle)) > .55f;
            float[] burls = { 1.0f, 2.2f, 2.9f, 3.7f, 4.6f, 3.3f };
            for (int k = 0; k < burls.Length; k++)
            {
                float phi = 1.1f + k * 1.05f, y = burls[k];
                if (!Clear(phi)) continue;
                Vector3 outward = new Vector3(Mathf.Sin(phi), 0, -Mathf.Cos(phi));
                var burl = Shape("Round oak burl", PrimitiveType.Sphere, dressing, outward * (OuterRadius(phi, y) - .02f) + Vector3.up * y,
                    new Vector3(.5f, .4f, .2f) * Range(random, .7f, 1.15f), k % 2 == 0 ? "BarkLight" : "OakBark");
                burl.localRotation = Quaternion.LookRotation(outward);
                Shape("Burl knot", PrimitiveType.Sphere, dressing, outward * (OuterRadius(phi, y) + .06f) + Vector3.up * y,
                    new Vector3(.14f, .1f, .06f), "BarkCrease").localRotation = Quaternion.LookRotation(outward);
            }
            // North-facing moss (world +Z is about local angle 140 degrees).
            for (int i = 0; i < 26; i++)
            {
                float phi = Range(random, 1.9f, 3.0f), y = Range(random, .3f, 3.4f);
                Vector3 outward = new Vector3(Mathf.Sin(phi), 0, -Mathf.Cos(phi));
                Shape("North-side moss", PrimitiveType.Sphere, dressing, outward * (OuterRadius(phi, y) - .01f) + Vector3.up * y,
                    new Vector3(Range(random, .25f, .5f), Range(random, .3f, .7f), .06f), i % 3 == 0 ? "MossLight" : "Moss")
                    .localRotation = Quaternion.LookRotation(outward);
            }
            // A soft moss skirt hides the hard line where trunk meets ground.
            for (int i = 0; i < 64; i++)
            {
                float phi = i * Mathf.PI * 2 / 64 + Range(random, -.04f, .04f);
                if (!Clear(phi)) continue;
                Vector3 outward = new Vector3(Mathf.Sin(phi), 0, -Mathf.Cos(phi));
                Shape("Moss at the oak's foot", PrimitiveType.Sphere, dressing, outward * (OuterRadius(phi, .05f) - .03f) + Vector3.up * .02f,
                    new Vector3(Range(random, .3f, .5f), Range(random, .08f, .16f), .3f), i % 3 == 0 ? "MossLight" : i % 3 == 1 ? "DarkMoss" : "Moss")
                    .localRotation = Quaternion.LookRotation(outward);
            }
            CombineDecoration(dressing, "OakBarkDressing");
        }

        static void Backstop(Transform parent, string name, Vector3 at, Vector3 size)
        {
            var box = new GameObject(name, typeof(BoxCollider)).transform; box.SetParent(parent, false);
            box.localPosition = at; box.GetComponent<BoxCollider>().size = size;
        }

        static Mesh TrunkSurface(bool outer)
        {
            const int segments = 192;
            var rows = new List<Vector2>(); // (height, base radius)
            rows.Add(new Vector2(-.06f, outer ? OakOuter : OakInner));
            for (int i = 0; i <= 20; i++) rows.Add(new Vector2(i * .05f, 0));
            if (outer)
                foreach (float y in new[] { 1.15f, 1.35f, 1.6f, 1.9f, 2.3f, 2.8f, 3.4f, 4.1f, 4.9f, 5.8f, 6.8f, 7.9f, 9.1f, 10.4f, 11.6f, OakHeight })
                    rows.Add(new Vector2(y, 0));
            else
            {
                foreach (float y in new[] { 1.2f, 1.5f, 1.8f, 2.1f }) rows.Add(new Vector2(y, 0));
                for (int t = 1; t <= 10; t++) rows.Add(new Vector2(2.1f + 3.1f * Mathf.Sin(t * Mathf.PI / 20), 0));
                foreach (float y in new[] { 6.2f, 7.6f, 9f, 10.4f, 11.6f, OakHeight }) rows.Add(new Vector2(y, 0));
            }
            var v = new List<Vector3>(); var tris = new List<int>();
            foreach (var row in rows)
            {
                float y = row.x;
                for (int i = 0; i < segments; i++)
                {
                    float phi = i * Mathf.PI * 2 / segments;
                    float r = outer ? OuterRadius(phi, y) : InnerWall(phi, y);
                    v.Add(new Vector3(r * Mathf.Sin(phi), y, -r * Mathf.Cos(phi)));
                }
            }
            float baseRadius = outer ? OakOuter : OakInner;
            for (int j = 0; j < rows.Count - 1; j++)
                for (int i = 0; i < segments; i++)
                {
                    float phiCentre = (i + .5f) * Mathf.PI * 2 / segments, yCentre = (rows[j].x + rows[j + 1].x) * .5f;
                    if (Mathf.Cos(phiCentre) > 0 && InDoor(baseRadius * Mathf.Sin(phiCentre), yCentre, DoorCutMargin)) continue;
                    int i2 = (i + 1) % segments;
                    int a = j * segments + i, b = j * segments + i2, c = (j + 1) * segments + i2, d = (j + 1) * segments + i;
                    if (outer) tris.AddRange(new[] { a, d, c, a, c, b });
                    else tris.AddRange(new[] { a, c, d, a, b, c });
                }
            if (outer)
            {
                // A lid over the crown (only visible from above), so the chimney still reads as a skylight from inside.
                int top = (rows.Count - 1) * segments, centre = v.Count;
                v.Add(new Vector3(0, OakHeight, 0));
                for (int i = 0; i < segments; i++) tris.AddRange(new[] { centre, top + (i + 1) % segments, top + i });
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        static List<Vector2> DoorOutline(float halfWidth)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < 5; i++) o.Add(new Vector2(halfWidth, i * DoorSpring / 5));
            for (int i = 0; i <= 16; i++)
            {
                float a = i * Mathf.PI / 16;
                o.Add(new Vector2(Mathf.Cos(a) * halfWidth, DoorSpring + Mathf.Sin(a) * halfWidth));
            }
            for (int i = 4; i >= 0; i--) o.Add(new Vector2(-halfWidth, i * DoorSpring / 5));
            return o;
        }

        static List<Vector3> OnCylinder(List<Vector2> outline, float radius)
        {
            var points = new List<Vector3>();
            foreach (var p in outline) points.Add(new Vector3(p.x, p.y, -Mathf.Sqrt(radius * radius - p.x * p.x)));
            return points;
        }

        // A double-sided strip between two matching polylines.
        static Mesh Strip(List<Vector3> a, List<Vector3> b)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int k = 0; k < a.Count; k++) { v.Add(a[k]); v.Add(b[k]); }
            for (int k = 0; k < a.Count - 1; k++)
            {
                int i = k * 2;
                t.AddRange(new[] { i, i + 1, i + 3, i, i + 3, i + 2 });
            }
            int count = v.Count; v.AddRange(v.ToArray());
            int triangles = t.Count;
            for (int i = 0; i < triangles; i += 3) t.AddRange(new[] { t[i + 2] + count, t[i + 1] + count, t[i] + count });
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        static void DoorFrameRoot(Transform parent, string name, string meshName, float radius, float thin, float extra, string material, bool collision, int layer)
        {
            var outline = DoorOutline(DoorHalfWidth + .075f);
            var points = OnCylinder(outline, radius);
            points[0] += Vector3.down * .03f; points[points.Count - 1] += Vector3.down * .03f;
            var radii = new float[points.Count];
            for (int i = 0; i < radii.Length; i++) radii[i] = thin + extra * (1 - Mathf.Clamp01(outline[i].y / DoorSpring));
            var mesh = SaveMesh(meshName, RootMesh(points.ToArray(), radii));
            var frame = MeshShape(name, mesh, parent, Vector3.zero, Vector3.one, material);
            if (collision) frame.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            frame.gameObject.layer = layer;
        }

        // Five great limbs reaching from the trunk into the crown (decoration, combined with the canopy).
        static void OakBranches(Transform parent)
        {
            for (int k = 0; k < 5; k++)
            {
                float a = k * 1.26f + .4f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3[] points = { OakCentre + dir * 1.1f + Vector3.up * (7.8f + k * .35f), OakCentre + dir * 2.1f + Vector3.up * (9.1f + k * .2f),
                    OakCentre + dir * 3f + Vector3.up * (10.3f + k * .15f), OakCentre + dir * 3.5f + Vector3.up * 11.2f };
                MeshShape("Great oak limb", RootMesh(points, new[] { .42f, .26f, .13f, .03f }), parent, Vector3.zero, Vector3.one, k % 2 == 0 ? "Bark" : "BarkLight");
            }
        }

        // ---------------------------------------------------------------- the river hall

        static Transform HollowOakInterior(Transform world)
        {
            var cave = Group("Hollow oak - river hall", world);
            cave.position = OakCentre; cave.rotation = OakRotation;

            var floorMesh = SaveMesh("OakCaveFloor", CaveFloor());
            var floor = MeshShape("Mossy floor and river banks", floorMesh, cave, Vector3.zero, Vector3.one, "CaveMoss");
            floor.gameObject.AddComponent<MeshCollider>().sharedMesh = floorMesh;
            MeshShape("Wide glowing river", SaveMesh("OakRiver", RiverSurface(.03f, WaterLevel, false)), cave, Vector3.zero, Vector3.one, "RiverWater")
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // A soft brighter current down the middle, so the river seems lit from within.
            MeshShape("Glowing current", SaveMesh("OakRiverCore", RiverSurface(.26f, WaterLevel + .003f, true)), cave, Vector3.zero, Vector3.one, "GlowRiverCore")
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            RiverGuards(cave);
            RootBridge(cave);
            Waterfall(cave);
            RiverHallDressing(cave);

            // Cool lights reach only the sheltered interior layer, so nothing leaks through the bark onto the hut or clearing.
            var lights = Group("River hall lights", cave);
            CaveLight(lights, "Giant mushroom glow", new Vector3(-.35f, .45f, 1.05f), "7FE9E6", 1.6f, 1.8f);
            CaveLight(lights, "Waterfall glow", new Vector3(1.2f, .55f, .4f), "8FD8FF", 1.3f, 1.7f);
            CaveLight(lights, "Moonlit skylight", new Vector3(0, 3.8f, .2f), "9DB4FF", 1.1f, 4.2f);

            Particles("Glowing river motes", cave, new Vector3(0, .9f, .3f), 1.2f, 60, new Vector2(.008f, .02f), new Vector2(6, 10),
                Glow("GlowCaveMote", "9FF7EE", 3f, 0), .08f, true);
            for (int i = 0; i < 5; i++)
            {
                float x = -1.1f + i * .55f;
                RiverRipples(cave, cave.TransformPoint(new Vector3(x, WaterLevel + .004f, RiverCentre(x) + (i % 2 == 0 ? .12f : -.15f))), .11f);
            }
            foreach (var t in cave.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ShelteredLayer;

            OakTrail(world);
            return cave;
        }

        static void CaveLight(Transform parent, string name, Vector3 at, string hex, float intensity, float range)
        {
            var light = PointLight(name, parent, at, intensity, range);
            light.color = Hex(hex); light.cullingMask = 1 << ShelteredLayer;
        }

        static float FloorHeight(float x, float z)
        {
            // A gentle ramp up from the door sill to the raised banks, then a steep-sided channel for the river.
            float ramp = Smooth(-1.62f, -.85f, z), lateral = 1 - Smooth(.45f, .85f, Mathf.Abs(x));
            float h = BankHeight * (1 - (1 - ramp) * lateral);
            float half = RiverHalfWidth(x), bank = Smooth(half - BankSlope, half, Mathf.Abs(z - RiverCentre(x)));
            return Mathf.Max(Mathf.Lerp(RiverBed, h, bank), .004f);
        }

        static Mesh CaveFloor()
        {
            const float step = .04f, extent = 1.72f;
            int n = Mathf.CeilToInt(extent * 2 / step);
            var v = new List<Vector3>(); var t = new List<int>();
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = -extent + i * step, z = -extent + j * step;
                    v.Add(new Vector3(x, FloorHeight(x, z), z));
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float cx = -extent + (i + .5f) * step, cz = -extent + (j + .5f) * step;
                    if (cx * cx + cz * cz > 1.7f * 1.7f) continue;
                    int a = j * (n + 1) + i, b = a + 1, c = a + n + 2, d = a + n + 1;
                    t.AddRange(new[] { a, d, c, a, c, b });
                }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        // The river ribbon, inset from each bank by 'inset'. For the glow line, UV.x runs across and UV.y sits mid-beam.
        static Mesh RiverSurface(float inset, float level, bool glowLine)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            const int count = 84;
            for (int i = 0; i <= count; i++)
            {
                float x = -1.68f + i * 3.36f / count, half = RiverHalfWidth(x) - inset, z = RiverCentre(x);
                v.Add(new Vector3(x, level, z - half)); v.Add(new Vector3(x, level, z + half));
                uv.Add(new Vector2(0, .45f)); uv.Add(new Vector2(1, .45f));
                if (i == 0) continue;
                int a = (i - 1) * 2, b = i * 2, c = i * 2 + 1, d = (i - 1) * 2 + 1;
                t.AddRange(new[] { a, d, c, a, c, b });
            }
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(t, 0);
            if (glowLine) mesh.SetUVs(0, uv);
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        // Invisible rails along both bank lips (with a gap for the bridge) so a small wanderer never falls into the channel.
        static void RiverGuards(Transform cave)
        {
            var guards = Group("Invisible river-bank guards", cave);
            for (int side = -1; side <= 1; side += 2)
                for (int i = -17; i < 17; i++)
                {
                    if (i == -1 || i == 0) continue; // the root bridge crosses here
                    float x0 = i * .1f, x1 = (i + 1) * .1f;
                    Vector3 p0 = new Vector3(x0, 0, RiverCentre(x0) + side * (RiverHalfWidth(x0) + .012f));
                    Vector3 p1 = new Vector3(x1, 0, RiverCentre(x1) + side * (RiverHalfWidth(x1) + .012f));
                    if (Mathf.Min(new Vector2(p0.x, p0.z).magnitude, new Vector2(p1.x, p1.z).magnitude) > OakInner + .02f) continue;
                    var box = new GameObject("Bank guard", typeof(BoxCollider)).transform; box.SetParent(guards, false);
                    box.localPosition = (p0 + p1) * .5f + Vector3.up * (BankHeight + .25f);
                    box.localRotation = Quaternion.LookRotation(p1 - p0);
                    box.GetComponent<BoxCollider>().size = new Vector3(.02f, .5f, (p1 - p0).magnitude + .012f);
                }
            foreach (int side in new[] { -1, 1 })
            {
                var rail = new GameObject("Bridge side guard", typeof(BoxCollider)).transform; rail.SetParent(guards, false);
                rail.localPosition = new Vector3(side * .09f, BankHeight + .25f, .2f);
                rail.GetComponent<BoxCollider>().size = new Vector3(.02f, .5f, 1.08f);
            }
        }

        static void RootBridge(Transform cave)
        {
            var bridge = Group("Fallen root bridge", cave);
            // A round fallen root (slightly squashed, gently twisting) lying across the river; its walkable top meets the banks.
            // Cross-section half-width .14, half-height .098 (scaled .7), so the flat deck collider at bank height sits on its crown.
            const float squash = .7f, centreY = BankHeight + .012f - .14f * squash;
            // Full girth only over the water; both ends taper below the bank surface so nothing humps up at the walker's feet.
            float[] zs = { -.8f, -.6f, -.4f, -.25f, 0, .2f, .4f, .6f, .75f, 1f, 1.2f };
            var radii = new[] { .03f, .07f, .105f, .138f, .14f, .145f, .14f, .138f, .12f, .08f, .03f };
            var points = new Vector3[zs.Length];
            for (int i = 0; i < zs.Length; i++)
                points[i] = new Vector3(Mathf.Sin(i / (zs.Length - 1f) * 5.2f) * .012f, centreY / squash, zs[i]);
            var log = MeshShape("Mossy fallen root", SaveMesh("OakBridgeRoot", RootMesh(points, radii)), bridge, Vector3.zero, new Vector3(1, squash, 1), "RootWood");
            log.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            var deck = new GameObject("Bridge walking surface", typeof(BoxCollider)).transform; deck.SetParent(bridge, false);
            deck.localPosition = new Vector3(0, BankHeight - .02f, .2f);
            deck.GetComponent<BoxCollider>().size = new Vector3(.16f, .04f, 1.6f);
            var dressing = Group("Bridge bark and moss (combined)", bridge);
            // Bark grain spiralling slowly along the root.
            for (int line = 0; line < 7; line++)
                for (int i = 0; i < zs.Length - 1; i++)
                {
                    Vector3 Grain(int j)
                    {
                        float a = line * .9f - .6f + j * .09f, r = radii[j] * 1.01f;
                        return new Vector3(points[j].x + Mathf.Sin(a) * r, (points[j].y + Mathf.Cos(a) * r) * squash, zs[j]);
                    }
                    if (Mathf.Abs(line * .9f - .6f + i * .09f) > 1.7f) continue; // only the upper, visible side
                    Tube("Bark grain on the root", dressing, Grain(i), Grain(i + 1), .0035f, line % 2 == 0 ? "BarkCrease" : "BarkLight");
                }
            // Two small broken root stubs where it rests on each bank.
            foreach (var (from, to) in new[] { (new Vector3(.06f, .09f, -.62f), new Vector3(.2f, .03f, -.78f)), (new Vector3(-.05f, .09f, 1.02f), new Vector3(-.2f, .04f, 1.15f)) })
                MeshShape("Root stub", RootMesh(new[] { from, Vector3.Lerp(from, to, .5f) + Vector3.up * .015f, to }, new[] { .04f, .028f, .01f }), dressing, Vector3.zero, Vector3.one, "RootWood");
            // Irregular moss along the crown, some draping over the sides.
            var random = new System.Random(31);
            for (int i = 0; i < 16; i++)
            {
                float z = Range(random, -.45f, .85f), across = Range(random, -1.4f, 1.4f), r = .14f;
                float a = across, y = (centreY / squash + Mathf.Cos(a) * r) * squash;
                var pad = Shape("Moss on the root", PrimitiveType.Sphere, dressing, new Vector3(Mathf.Sin(a) * r, y, z),
                    new Vector3(Range(random, .05f, .1f), .012f, Range(random, .06f, .14f)), i % 3 == 0 ? "MossLight" : i % 3 == 1 ? "Moss" : "CaveMoss");
                pad.localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg * .8f);
                if (i % 4 == 1)
                    Shape("Glow tip on the root", PrimitiveType.Sphere, dressing, new Vector3(Mathf.Sin(a) * r * 1.05f, y + .008f, z), Vector3.one * .01f, "GlowMoss");
            }
            CombineDecoration(dressing, "OakBridgeMoss");
        }

        static void Waterfall(Transform cave)
        {
            // Built in a frame standing against the wall: local +Z faces into the hall, X runs along the wall.
            float top = 1.28f;
            Vector3 foot = AgainstWall(1.5f, RiverCentre(1.5f), .7f, .035f, out var inward); foot.y = 0;
            var falls = Group("Waterfall from a crack in the wall", cave);
            falls.localPosition = foot; falls.localRotation = Quaternion.LookRotation(inward);
            // Three overlapping ribbons that leave the lip narrow, arc out a little and spread at the foot.
            float drop = top - WaterLevel;
            (string name, float x, float topW, float footW, float bulge, string material)[] ribbons = {
                ("Falling water", 0, .16f, .32f, .07f, "RiverWater"), ("Shadowed fall streak", .06f, .06f, .12f, .085f, "RiverShade"),
                ("Bright fall streak", -.05f, .025f, .05f, .09f, "Foam") };
            foreach (var r in ribbons)
                MeshShape(r.name, SaveMesh("OakFalls" + r.material, FallsRibbon(r.topW, r.footW, drop, r.bulge)), falls,
                    new Vector3(r.x, WaterLevel, .012f), Vector3.one, r.material).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Shape("Waterfall shimmer", PrimitiveType.Quad, falls, new Vector3(0, (top + WaterLevel) * .5f, .07f), new Vector3(.3f, top + .1f, 1), "GlowFalls")
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // A split in the bark with a mossy stone lip where the water comes out.
            Shape("Dark crack in the bark", PrimitiveType.Sphere, falls, new Vector3(0, top + .07f, -.005f), new Vector3(.2f, .3f, .05f), "FaceShadow");
            foreach (int side in new[] { -1, 1 })
                Shape("Split bark edge", PrimitiveType.Sphere, falls, new Vector3(side * .13f, top + .08f, .0f), new Vector3(.08f, .36f, .07f), "BarkLight")
                    .localRotation = Quaternion.Euler(0, 0, side * -8);
            Shape("Mossy stone lip", PrimitiveType.Sphere, falls, new Vector3(0, top + .005f, .02f), new Vector3(.3f, .07f, .12f), "CaveStone");
            Shape("Moss on the lip", PrimitiveType.Sphere, falls, new Vector3(0, top + .035f, .025f), new Vector3(.26f, .03f, .09f), "DarkMoss");
            for (int i = 0; i < 12; i++)
            {
                float a = i * 2.3f, ring = .08f + (i % 3) * .05f;
                Shape("Foam cushion at the waterfall foot", PrimitiveType.Sphere, falls,
                    new Vector3(Mathf.Sin(a) * ring * 1.6f, WaterLevel + .008f, .1f + Mathf.Cos(a) * ring * .7f), new Vector3(.13f, .045f, .11f) * (1 - (i % 3) * .2f), "Foam");
            }
            GlowPool(falls, new Vector3(0, WaterLevel + .006f, .16f), .9f);
            Particles("Waterfall mist", falls, new Vector3(0, .2f, .12f), .16f, 24, new Vector2(.04f, .1f), new Vector2(2, 3.5f),
                Glow("GlowMist", "CDEFFF", .9f, 0), .05f, false);
            RiverRipples(falls, falls.TransformPoint(new Vector3(0, WaterLevel + .004f, .1f)), .16f);

            // Where the river slips away beneath the far wall, under an arching root.
            Vector3 outFoot = AgainstWall(-1.5f, RiverCentre(-1.5f), .1f, .005f, out var outInward); outFoot.y = 0;
            var outflow = Group("River outflow beneath the roots", cave);
            outflow.localPosition = outFoot; outflow.localRotation = Quaternion.LookRotation(outInward);
            Shape("Shadowy outflow beneath the roots", PrimitiveType.Sphere, outflow, new Vector3(0, .09f, 0), new Vector3(.78f, .2f, .06f), "FaceShadow");
            var arch = new Vector3[7]; var radii = new float[7];
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.PI * i / 6;
                arch[i] = new Vector3(-Mathf.Cos(a) * .48f, .02f + Mathf.Sin(a) * .32f, .04f + Mathf.Sin(a) * .03f);
                radii[i] = Mathf.Lerp(.08f, .05f, Mathf.Sin(a));
            }
            MeshShape("Root arching over the outflow", SaveMesh("OakOutflowArch", RootMesh(arch, radii)), outflow, Vector3.zero, Vector3.one, "RootWood");
        }

        static void RiverHallDressing(Transform cave)
        {
            // Arching roots climb the walls towards the skylight, like the ribs of a great hall.
            var ribs = Group("Arching roots up the hollow", cave);
            float[] angles = { 70, 125, 180, 235, 290 };
            float[] heights = { -.02f, .12f, .35f, .65f, 1f, 1.4f, 1.85f, 2.4f, 3f, 3.8f, 4.5f, 5.05f };
            for (int k = 0; k < angles.Length; k++)
            {
                float phi = angles[k] * Mathf.Deg2Rad + Mathf.Sin(k * 1.7f) * .05f;
                var points = new Vector3[heights.Length]; var radii = new float[heights.Length];
                for (int i = 0; i < heights.Length; i++)
                {
                    // Each rib springs from the floor a little way out, then bows back to the wall: an arch at gnome eye level.
                    float y = heights[i], bow = y < 1.85f ? .2f * Mathf.Pow(1 - Mathf.Max(0, y) / 1.85f, 1.5f) : 0;
                    float r = InnerRadius(y) - .06f - bow, twist = phi + Mathf.Sin(y * 1.3f + k) * .05f;
                    points[i] = new Vector3(r * Mathf.Sin(twist), y, -r * Mathf.Cos(twist));
                    radii[i] = Mathf.Lerp(.13f, .03f, Mathf.Pow(i / (heights.Length - 1f), .8f));
                }
                var mesh = SaveMesh("OakRib" + k, RootMesh(points, radii));
                MeshShape("Arching root rib", mesh, ribs, Vector3.zero, Vector3.one, k % 2 == 0 ? "RootWood" : "BarkLight")
                    .gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            // Glowing mushrooms: one giant on the far bank, clusters on both banks.
            var mushrooms = Group("Glowing mushrooms of the river hall", cave);
            Vector4[] spots = {
                new Vector4(-.35f, 0, 1.15f, .55f), new Vector4(-.58f, 0, 1.0f, .14f), new Vector4(.45f, 0, 1.12f, .3f),
                new Vector4(.66f, 0, 1.2f, .16f), new Vector4(.28f, 0, 1.25f, .1f), new Vector4(-.85f, 0, .92f, .08f), new Vector4(.95f, 0, 1.15f, .12f),
                new Vector4(-.75f, 0, -.95f, .18f), new Vector4(-.95f, 0, -.72f, .1f), new Vector4(.72f, 0, -1.0f, .14f),
                new Vector4(.88f, 0, -.8f, .09f), new Vector4(-.48f, 0, -1.22f, .07f), new Vector4(.52f, 0, -1.28f, .06f), new Vector4(-.2f, 0, .98f, .06f),
                new Vector4(.14f, 0, 1.05f, .07f),
                // Small glowing clusters on the near bank, so the first view from the door has light underfoot.
                new Vector4(-.3f, 0, -.72f, .05f), new Vector4(-.34f, 0, -.66f, .035f), new Vector4(.3f, 0, -.62f, .045f), new Vector4(.36f, 0, -.68f, .03f),
                new Vector4(-.6f, 0, -.48f, .04f), new Vector4(.62f, 0, -.42f, .05f), new Vector4(.45f, 0, -1.12f, .045f), new Vector4(-.22f, 0, -1.12f, .04f),
                new Vector4(-.25f, 0, -.45f, .03f), new Vector4(.22f, 0, -.42f, .035f) };
            int index = 0;
            foreach (var s in spots)
            {
                float x = s.x, z = s.z, h = s.w;
                if (x * x + z * z > 1.5f * 1.5f || Mathf.Abs(z - RiverCentre(x)) < RiverHalfWidth(x) + .06f) continue;
                Vector3 at = new Vector3(x, FloorHeight(x, z) - .005f, z);
                GlowMushroom(mushrooms, at, h, h >= .1f, index++);
                GlowPool(mushrooms, at + Vector3.up * .007f, h * (h > .3f ? 2.2f : 3.2f));
            }

            // Moss cushions along the bank lips, pebbles on the steep banks and tiny glow tips.
            var dressing = Group("River hall dressing (combined)", cave);
            var random = new System.Random(23);
            for (int side = -1; side <= 1; side += 2)
                for (float x = -1.5f; x < 1.5f; x += Range(random, .05f, .16f))
                {
                    float half = RiverHalfWidth(x), centre = RiverCentre(x);
                    Vector3 lip = new Vector3(x, BankHeight + .001f, centre + side * (half + Range(random, .02f, .07f)));
                    if (new Vector2(lip.x, lip.z).magnitude > 1.52f || (Mathf.Abs(x) < .14f)) continue;
                    float s = Range(random, .6f, 1.4f);
                    double roll = random.NextDouble();
                    Shape("Bank moss cushion", PrimitiveType.Sphere, dressing, lip, new Vector3(.085f * s, .024f * s, .06f * s),
                        roll < .3 ? "MossLight" : roll < .8 ? "Moss" : "DarkMoss").localRotation = Quaternion.Euler(0, Range(random, 0, 180), 0);
                    if (random.NextDouble() < .3)
                        Shape("Bank pebble", PrimitiveType.Sphere, dressing, new Vector3(x + Range(random, -.02f, .02f), Range(random, .085f, .11f), centre + side * (half - Range(random, .03f, .06f))),
                            new Vector3(.06f, .035f, .05f) * Range(random, .6f, 1.3f), random.NextDouble() < .5 ? "CaveStone" : "Stone");
                    if (random.NextDouble() < .3)
                        for (int k = 0; k < 3; k++)
                            Shape("Glow-moss tip", PrimitiveType.Sphere, dressing, lip + new Vector3((k - 1) * .014f, .012f + (k % 2) * .003f, (k % 2) * .01f),
                                Vector3.one * .006f, k == 1 ? "Amber" : "GlowMoss");
                }
            // Moss streaks and glowing lichen on the inner wall make it read as living wood.
            for (int k = 0; k < 22; k++)
            {
                float phi = .6f + k * .24f + Range(random, -.05f, .05f);
                if (Mathf.Abs(WrapAngle(phi)) < .55f) continue;
                float y = Range(random, .3f, 1.6f);
                Vector3 outward = new Vector3(Mathf.Sin(phi), 0, -Mathf.Cos(phi));
                Vector3 at = outward * (InnerWall(phi, y) - .012f) + Vector3.up * y;
                Shape("Wall moss streak", PrimitiveType.Sphere, dressing, at, new Vector3(Range(random, .1f, .2f), Range(random, .3f, .7f), .03f),
                    k % 3 == 0 ? "MossLight" : "Moss").localRotation = Quaternion.LookRotation(-outward);
                if (k % 2 == 0)
                    for (int g = 0; g < 4; g++)
                        Shape("Glowing wall lichen", PrimitiveType.Sphere, dressing, at + Vector3.up * (g * .05f - .12f) + Quaternion.LookRotation(-outward) * Vector3.right * ((g % 2) * .04f - .02f) - outward * .005f,
                            new Vector3(.025f, .025f, .008f), g == 2 ? "Amber" : "GlowMoss").localRotation = Quaternion.LookRotation(-outward);
            }
            // Hanging moss from the vault, high above a small wanderer's head.
            for (int k = 0; k < 9; k++)
            {
                float a = k * .70f + .3f, y = 3.7f + (k % 3) * .35f, r = InnerRadius(y) - .08f;
                var strand = MeshShape("Hanging moss from the vault", cone, dressing, new Vector3(r * Mathf.Sin(a), y, -r * Mathf.Cos(a)),
                    new Vector3(.06f, .5f + (k % 4) * .18f, .05f), k % 2 == 0 ? "Moss" : "DarkMoss");
                strand.localRotation = Quaternion.Euler(180, k * 37, 0);
            }
            CombineDecoration(dressing, "OakRiverHall");

            // A soft cool beam from the skylight and a glow where the chimney opens to the sky.
            var shaft = new GameObject("Skylight beam", typeof(MeshFilter), typeof(MeshRenderer)).transform; shaft.SetParent(cave, false);
            shaft.localPosition = new Vector3(.05f, .1f, .3f); shaft.localScale = new Vector3(.7f, 5.1f, .7f);
            shaft.GetComponent<MeshFilter>().sharedMesh = SaveMesh("OakSkylightBeam", CrossedQuad(.5f, 1));
            var beam = shaft.GetComponent<MeshRenderer>(); beam.sharedMaterial = Glow("GlowCaveShaft", "9CC8FF", .14f, 1);
            beam.shadowCastingMode = ShadowCastingMode.Off; beam.receiveShadows = false;
            var sky = Shape("Skylight glow", PrimitiveType.Quad, cave, new Vector3(0, 5.3f, 0), new Vector3(.9f, .9f, 1), "GlowSkylight");
            sky.localRotation = Quaternion.Euler(90, 0, 0);
            sky.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // The doorway spills a little cool light outwards, so the door reads from the clearing.
            Shape("Doorway spill glow", PrimitiveType.Quad, cave, new Vector3(0, .34f, -2.06f), new Vector3(.6f, .7f, 1), "GlowDoorSpill")
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // A double-sided ribbon of falling water: narrow at the lip, arcing out and spreading at the foot (y from 0 up to height).
        static Mesh FallsRibbon(float topWidth, float footWidth, float height, float bulge)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const int rows = 10;
            for (int i = 0; i <= rows; i++)
            {
                float f = i / (float)rows, w = Mathf.Lerp(topWidth, footWidth, Mathf.Pow(f, 1.3f)) * .5f;
                float y = height * (1 - f), z = bulge * (1 - (1 - f) * (1 - f));
                v.Add(new Vector3(-w, y, z)); v.Add(new Vector3(w, y, z));
                if (i == 0) continue;
                int a = (i - 1) * 2;
                t.AddRange(new[] { a, a + 2, a + 3, a, a + 3, a + 1 });
            }
            int count = v.Count; v.AddRange(v.ToArray());
            int triangles = t.Count;
            for (int i = 0; i < triangles; i += 3) t.AddRange(new[] { t[i + 2] + count, t[i + 1] + count, t[i] + count });
            var mesh = new Mesh(); mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        // A soft flat pool of glow on the ground or water (additive, no real-time light).
        static void GlowPool(Transform parent, Vector3 localAt, float size)
        {
            var pool = Shape("Soft glow pool", PrimitiveType.Quad, parent, localAt, new Vector3(size, size, 1), "GlowPool");
            pool.localRotation = Quaternion.Euler(90, 0, 0);
            pool.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void GlowMushroom(Transform parent, Vector3 at, float h, bool collision, int seed, string capMaterial = "GlowCap")
        {
            var m = Group("Glowing mushroom", parent); m.localPosition = at;
            m.localRotation = Quaternion.Euler(Mathf.Sin(seed * 2.1f) * 6, seed * 67, Mathf.Cos(seed * 1.3f) * 6);
            Shape("Pale glowing stem", PrimitiveType.Capsule, m, new Vector3(0, h * .36f, 0), new Vector3(h * .17f, h * .36f, h * .17f), "GlowStem");
            MeshShape("Luminous cap", cap, m, new Vector3(0, h * .62f, 0), new Vector3(h * .95f, h * .5f, h * .95f), capMaterial);
            Shape("Bright gills", PrimitiveType.Sphere, m, new Vector3(0, h * .63f, 0), new Vector3(h * .8f, h * .05f, h * .8f), "GlowGill");
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * .4f + seed;
                Shape("Pale cap spot", PrimitiveType.Sphere, m, new Vector3(Mathf.Cos(a) * h * .25f, h * .86f, Mathf.Sin(a) * h * .25f),
                    new Vector3(h * .1f, h * .02f, h * .08f), "Cream");
            }
            if (!collision) return;
            var capsule = m.gameObject.AddComponent<CapsuleCollider>();
            capsule.height = h; capsule.radius = h * .12f; capsule.center = Vector3.up * h * .5f;
        }

        // Little lantern mushrooms lead from the stepping stones, around the big root, to the oak door.
        static void OakTrail(Transform world)
        {
            var trail = Group("Glowing mushroom trail to the oak door", world);
            var points = OakTrailForVerification();
            float total = 0;
            for (int i = 0; i < points.Length - 1; i++) total += Vector3.Distance(points[i], points[i + 1]);
            const int count = 14;
            for (int k = 0; k < count; k++)
            {
                float along = (k + .5f) / count * total, walked = 0;
                for (int i = 0; i < points.Length - 1; i++)
                {
                    float length = Vector3.Distance(points[i], points[i + 1]);
                    if (walked + length < along) { walked += length; continue; }
                    Vector3 dir = (points[i + 1] - points[i]).normalized, side = Vector3.Cross(Vector3.up, dir);
                    Vector3 at = Vector3.Lerp(points[i], points[i + 1], (along - walked) / length) + side * (k % 2 == 0 ? .09f : -.09f);
                    // Little clusters of two or three, each with a soft pool of light at its feet, read as a path.
                    float h = .035f + (k % 3) * .012f;
                    GlowMushroom(trail, at, h, false, k + 40, "GlowCapTrail");
                    GlowMushroom(trail, at + dir * .03f + side * (k % 2 == 0 ? .025f : -.025f), h * .6f, false, k + 70, "GlowCapTrail");
                    if (k % 2 == 0) GlowMushroom(trail, at - dir * .028f + side * (k % 4 == 0 ? .02f : -.02f), h * .45f, false, k + 90, "GlowCapTrail");
                    GlowPool(trail, at + Vector3.up * .004f, .16f);
                    break;
                }
            }
            foreach (int side in new[] { -1, 1 })
            {
                GlowMushroom(trail, OakPoint(new Vector3(side * .55f, 0, -2.16f)), side < 0 ? .16f : .11f, true, side + 60, "GlowCapTrail");
                GlowPool(trail, OakPoint(new Vector3(side * .55f, .005f, -2.16f)), .45f);
            }
            var spill = new GameObject("Door spill light", typeof(Light)).GetComponent<Light>();
            spill.transform.SetParent(trail, false); spill.transform.position = OakDoorOutside + Vector3.up * .25f;
            spill.type = LightType.Point; spill.color = Hex("8FE3DA"); spill.intensity = .9f; spill.range = .9f;
            spill.renderMode = LightRenderMode.ForcePixel; spill.cullingMask = ~(1 << ShelteredLayer);
            Sign(trail, new Vector3(.42f, 0, -.8f), "OLD OAK  >", .13f);
        }

        static void Sign(Transform parent, Vector3 at, string label, float height)
        {
            var sign = Group(label + " sign", parent); sign.position = at;
            Tube("Little sign post", sign, Vector3.zero, Vector3.up * height, .006f, "Bark");
            Shape("Rounded wooden signboard", PrimitiveType.Cube, sign, Vector3.up * height, new Vector3(.19f, .043f, .012f), "Wood");
            var text = new GameObject(label, typeof(TextMesh)).GetComponent<TextMesh>(); text.transform.SetParent(sign, false);
            text.transform.localPosition = new Vector3(0, height, -.007f);
            text.text = label; text.fontSize = 56; text.characterSize = .0065f; text.anchor = TextAnchor.MiddleCenter;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.color = Hex("FFF0C6");
            Vector3 bounds = text.GetComponent<Renderer>().bounds.size;
            float fit = bounds.x > .001f && bounds.y > .001f ? Mathf.Min(.17f / bounds.x, .030f / bounds.y) : .42f;
            text.transform.localScale = Vector3.one * fit;
            text.gameObject.AddComponent<UnderfootSignText>().depthShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Materials/WorldSignText.shader");
        }

        static void RiverRipples(Transform parent, Vector3 at, float size)
        {
            var obj = new GameObject("Ripple rings", typeof(ParticleSystem)); obj.transform.SetParent(parent, true);
            obj.transform.SetPositionAndRotation(at, Quaternion.identity); obj.transform.localScale = Vector3.one;
            var ps = obj.GetComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.loop = true; main.playOnAwake = true; main.maxParticles = 4;
            main.startLifetime = 1.8f; main.startSpeed = 0; main.startSize = size;
            main.simulationSpace = ParticleSystemSimulationSpace.World; main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = ps.emission; emission.rateOverTime = 1.3f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = size * .3f;
            var growth = ps.sizeOverLifetime; growth.enabled = true; growth.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .3f, 1, 1.7f));
            var fade = ps.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, .15f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Glow("GlowRipple", "7FF2E0", .75f, 2); renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            renderer.maxParticleSize = 1;
        }
    }
}
