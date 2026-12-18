using UnityEngine;

namespace Underfoot
{
    // The root home is always lit: warm lights and lantern glass with a gentle candle flicker (within about 4%).
    public class UnderfootHomeGlow : MonoBehaviour
    {
        public Light[] lights;
        public Renderer[] glass;
        MaterialPropertyBlock block;

        void Update()
        {
            if (block == null) block = new MaterialPropertyBlock();
            for (int i = 0; i < lights.Length; i++)
                lights[i].intensity = (i == 0 ? 1.4f : 1.1f) * Flicker(i);
            Color amber = new Color(1, .68f, .27f);
            for (int i = 0; i < glass.Length; i++)
            {
                block.SetColor("_Color", amber);
                // HDR emission, so the storybook bloom gives the window and lantern a soft halo.
                block.SetColor("_EmissionColor", amber * 2.6f * Flicker(i + 3));
                glass[i].SetPropertyBlock(block);
            }
        }

        static float Flicker(int seed) =>
            1 + (Mathf.PerlinNoise(Time.time * 2.7f + seed * 7.31f, seed * 1.7f) - .5f) * .08f;
    }
}
