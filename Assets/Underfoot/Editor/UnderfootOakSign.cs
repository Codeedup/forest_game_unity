using System.Collections.Generic;
using UnityEngine;

namespace Underfoot.Editor
{
    public static partial class UnderfootBuilder
    {
        static void OakSign(Transform trail)
        {
            var post = Group("Old Oak - painted fingerpost", trail);
            post.position = new Vector3(.336f, 0, -.427f);
            post.rotation = Quaternion.Euler(0, 56, 0);
            // Millimetres make the little hand-lettered strokes and worn edges easier to place.
            post.localScale = Vector3.one * .001f;
            MeshShape("Crooked hazel post", RootMesh(new Vector3[] {
                new(-15,-5,3), new(-16,22,1), new(-20,71,0), new(-11,138,2), new(-9,165,1) },
                new float[] { 16,11,9,11,8 }), post, Vector3.zero, Vector3.one, "Bark");
            MeshShape("Acorn finial",cap,post,new Vector3(-9,162,1),new Vector3(37,31,37),"Gold");
            Shape("Acorn stem",PrimitiveType.Sphere,post,new Vector3(-6,181,1),new Vector3(6,13,6),"Bark")
                .localRotation = Quaternion.Euler(0,0,-19);
            var board = Group("Carved arrow", post);
            board.localPosition = new Vector3(0,116,-18);
            board.localRotation = Quaternion.Euler(5,0,3);
            // Irregular arrow silhouette with a lip of exposed sapwood around the stained face.
            Vector2[] edge = { new(-114,28), new(-105,34), new(-50,32), new(-4,36), new(77,32),
                new(79,42), new(88,41), new(135,5), new(135,0), new(84,-40), new(78,-39),
                new(77,-30), new(25,-33), new(-48,-31), new(-111,-36), new(-117,-22), new(-113,4) };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i < edge.Length; i++)
            {
                Vector3 a = edge[i], b = edge[(i+1) % edge.Length];
                int n = vertices.Count;
                vertices.Add(a + Vector3.back*8); vertices.Add(b + Vector3.back*8);
                vertices.Add(a + Vector3.forward*10); vertices.Add(b + Vector3.forward*10);
                vertices.Add(Vector3.back*8); vertices.Add(Vector3.forward*10);
                triangles.AddRange(new[] { n,n+2,n+1, n+1,n+2,n+3, n+4,n,n+1, n+5,n+3,n+2 });
            }
            var plank = new Mesh();
            plank.SetVertices(vertices); plank.SetTriangles(triangles,0); plank.RecalculateNormals();
            MeshShape("Cut edge",plank,board,Vector3.zero,Vector3.one,"Wood");
            MeshShape("Chestnut stain",plank,board,Vector3.back*2,new Vector3(.974f,.872f,1),"BarkCrease");
            foreach (int y in new[] { -17, 16 })
                Shape("Brass tack",PrimitiveType.Sphere,board,new Vector3(-105,y,-10),new Vector3(6,6,4),"Gold");

            // Variable pressure and a wandering baseline, painted directly on the board.
            // No font, dynamic atlas or overlay: even tiny letters obey the scene depth.
            var ink = new List<Vector3>();
            var indices = new List<int>();
            void Stroke(params Vector2[] line)
            {
                for (int i = 0; i < line.Length; i++)
                {
                    var tangent = (line[Mathf.Min(i+1,line.Length-1)] - line[Mathf.Max(0,i-1)]).normalized;
                    float weight = 2.15f + .72f * Mathf.Abs(tangent.y);
                    Vector2 side = new Vector2(-tangent.y,tangent.x) * weight;
                    int n = ink.Count;
                    ink.Add(line[i]+side); ink.Add(line[i]-side);
                    if (i > 0) indices.AddRange(new[] { n-2,n,n-1, n,n+1,n-1 });
                }
            }
            void CapitalO(int x)
            {
                Stroke(new(x,18), new(x-6,16), new(x-11,9), new(x-13,-2), new(x-11,-11),
                    new(x-6,-16), new(x+1,-17), new(x+8,-13), new(x+12,-5), new(x+12,6),
                    new(x+9,14), new(x+4,18), new(x-3,18), new(x-6,14), new(x-5,9));
            }
            CapitalO(-84);
            Stroke(new(-66,17),new(-60,20),new(-63,-5),new(-62,-14),new(-58,-16),new(-54,-13));
            Stroke(new(-31,3),new(-38,7),new(-45,5),new(-48,-3),new(-47,-12),new(-42,-16),new(-35,-14),new(-30,-7));
            Stroke(new(-29,21),new(-31,-3),new(-30,-14),new(-25,-15));
            CapitalO(3);
            Stroke(new(40,4),new(33,7),new(26,4),new(23,-4),new(24,-12),new(29,-16),new(35,-13),new(39,-7));
            Stroke(new(41,7),new(39,-8),new(40,-14),new(45,-15));
            Stroke(new(49,17),new(54,19),new(53,1),new(51,-17));
            Stroke(new(52,-5),new(69,8));
            Stroke(new(58,-1),new(65,-13),new(71,-16));
            var lettering = new Mesh();
            lettering.SetVertices(ink); lettering.SetTriangles(indices,0); lettering.RecalculateNormals();
            MeshShape("Old Oak",lettering,board,new Vector3(0,0,-10.6f),Vector3.one,"Pollen");
            foreach (int side in new[] { -1, 1 })
            {
                Tube("Mint chevron",board,new Vector3(90,side*15,-10),new Vector3(109,1,-10),2.3f,"GlowCapTrail");
                Shape("Moss along the grain",PrimitiveType.Sphere,board,new Vector3(-72+side*14,32,-3),
                    new Vector3(43,12+side*4,22),"Moss");
            }
            CombineDecoration(post,"OldOakSign");
        }
    }
}
