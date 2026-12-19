using UnityEngine;

namespace Underfoot
{
    // A banked hearth becomes a beacon when the river reaches the roots.
    public class UnderfootHomeGlow : MonoBehaviour
    {
        public Light[] lights;
        public Renderer[] glass;
        public float Welcome { get; set; }
        MaterialPropertyBlock block;
        Transform[] flames;
        Vector3[] sizes;

        void Awake()
        {
            flames = System.Array.FindAll(GetComponentsInChildren<Transform>(), t => t.name == "Hearth flame");
            sizes = System.Array.ConvertAll(flames, t => t.localScale);
        }

        void Update()
        {
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < flames.Length; i++)
            {
                var scale = sizes[i];
                scale.y *= 1 + .16f * Mathf.Sin(Time.time * (4 + i * .38f) + i * 8);
                flames[i].localScale = scale;
            }
            for (int i = 0; i < lights.Length; i++)
                lights[i].intensity = (i == 0 ? 1.4f : 1.1f) * Flicker(i) * Mathf.Lerp(.43f, 1.26f, Welcome);
            Color amber = new Color(1, .68f, .27f);
            for (int i = 0; i < glass.Length; i++)
            {
                block.SetColor("_Color", amber);
                // HDR emission, so the storybook bloom gives the window and lantern a soft halo.
                block.SetColor("_EmissionColor", amber * Mathf.Lerp(.65f, 3.15f, Welcome) * Flicker(i + 3));
                glass[i].SetPropertyBlock(block);
            }
        }

        static float Flicker(int seed) =>
            1 + (Mathf.PerlinNoise(Time.time * 2.7f + seed * 7.31f, seed * 1.7f) - .5f) * .08f;
    }
}
