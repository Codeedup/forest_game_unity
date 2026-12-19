using UnityEngine;
using UnityEngine.Rendering;

namespace Underfoot.Editor
{
    public static partial class UnderfootBuilder
    {
        static void MiniatureGarden(UnderfootDetails details, Transform world)
        {
            var garden = Group("Tiny garden - the honey visitors", world);
            details.garden = garden.gameObject;
            var blooms = Group("Wood anemones", garden);
            var leaf = FoldedLeaf();
            var bumblebee = HoneyBee();
            // Bed centres follow the actual bowl slope. Keep the centre, rim and footpath clear.
            Vector3[] beds = {
                HollowCentre + HollowPoint(-.78f,.15f), HollowCentre + HollowPoint(.56f,.268f),
                HollowCentre + HollowPoint(-.28f,.56f), new(.706f,0,-.85f),
                new(1.62f,0,.093f), new(2.116f,0,1.246f)
            };
            float[] yaw = { -27, 28, -12, 116, -46, 39 };
            details.bees = new UnderfootDetails.Bee[beds.Length];
            for (int i = 0; i < beds.Length; i++)
            {
                Quaternion turn = Quaternion.Euler(0,yaw[i],0);
                Vector3 top = beds[i] + turn * new Vector3(.004f, i == 0 ? .042f : .06f, 0);
                Vector3 mid = (beds[i] + top) * .5f - turn * Vector3.right * .009f;
                MeshShape("Swaying stem",RootMesh(new[] { beds[i] - Vector3.up*.006f,mid,top },
                    new[] { .003f,.002f,.0018f }),blooms,Vector3.zero,Vector3.one,"Clover");
                foreach (int side in new[] { -1,1 })
                    MeshShape("Basil leaf", leaf, blooms, mid, new Vector3(.05f,.035f,.037f), "FernLight")
                        .localRotation = turn * Quaternion.Euler(-13, 101 * side, -28 * side);
                for (int j = 0; j < 10; j++)
                {
                    bool inner = j % 2 == 0;
                    float size = inner ? .021f : .028f;
                    MeshShape("Cupped petal",leaf,blooms,top,new Vector3(1.6f,1,1)*size,
                        inner ? "Cream" : (i % 2 == 0 ? "Rosy" : "ForgetMeNot"))
                        .localRotation = turn * Quaternion.Euler(19,0,0) *
                        Quaternion.Euler(inner ? -24 : -6,j * 36,6);
                }
                MeshShape("Golden stamens",cap,blooms,top,new Vector3(.023f,.021f,.023f),"Amber");
                var perch = Group("Bee over anemone",garden);
                perch.position = top;
                perch.rotation = turn;
                var bee = Object.Instantiate(bumblebee,perch,false);
                bee.localPosition = Vector3.up * .024f;
                details.bees[i] = new UnderfootDetails.Bee {
                    body = bee, leftWing = bee.Find("Left wings"), rightWing = bee.Find("Right wings") };
            }
            CombineDecoration(blooms,"Anemones");
            Object.DestroyImmediate(bumblebee.gameObject);
            Object.DestroyImmediate(foldedLeaf);
            foreach (var renderer in garden.GetComponentsInChildren<MeshRenderer>())
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            garden.gameObject.SetActive(false);
        }

        // Author a single bee in millimetres. All six share the same body and wing meshes.
        static Transform HoneyBee()
        {
            var bee = Group("Honey visitor");
            bee.localScale = Vector3.one * .001f;
            var round = Lathe(new Vector2[] {
                new(0,-.5f),new(.3f,-.4f),new(.46f,-.2f),new(.5f,0),
                new(.46f,.2f),new(.3f,.4f),new(0,.5f) },12);
            void Bead(string name, Vector3 at, Vector3 scale, string colour) =>
                MeshShape(name,round,bee,at,scale,colour);
            Bead("Velvet coat",new(0,0,3),new(22,21,29),"Buttercup");
            Bead("Licorice stripe",new(0,0,5),new(23,22,8),"FaceShadow");
            Bead("Tail",new(0,0,13),new(17,16,9),"FaceShadow");
            Bead("Honey ruff",new(0,0,-4),new(24,24,12),"Amber");
            Bead("Face",new(0,1,-9),new(22,20,16),"FaceShadow");
            foreach (int s in new[] { -1,1 })
            {
                Bead("Button eye",new(s*5,2,-16),new(5,6,4),"EyeGloss");
                Bead("Catchlight",new(s*5,3,-18),Vector3.one*1.9f,"Glint");
                Bead("Dimple",new(s*7,-2,-14),new(4,2,2),"Rosy");
                var feeler = new Vector3(s*7,15,-12);
                Tube("Feeler",bee,new Vector3(s*4,8,-9),feeler,.65f,"FaceShadow");
                Bead("Pollen",feeler,Vector3.one*3.2f,"Amber");
            }
            CombineDecoration(bee,"HoneyBee");
            Object.DestroyImmediate(round);
            foreach (int s in new[] { -1,1 })
            {
                var wings = Group(s < 0 ? "Left wings" : "Right wings",bee);
                wings.localPosition = new Vector3(s*6,8,-2);
                Shape("Silk forewing",PrimitiveType.Sphere,wings,new Vector3(s*9,0,-2),new Vector3(23,2.5f,10),"Dew")
                    .localRotation = Quaternion.Euler(0,14*s,0);
                Shape("Silk hindwing",PrimitiveType.Sphere,wings,new Vector3(s*6,0,5),new Vector3(16,2,8),"Cream")
                    .localRotation = Quaternion.Euler(0,-32*s,0);
            }
            return bee;
        }
    }
}
