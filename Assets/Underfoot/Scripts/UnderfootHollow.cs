using UnityEngine;

namespace Underfoot
{
    // The trigger is a column above the open bowl. Both walking and jumping across the lip work.
    public class UnderfootHollow : MonoBehaviour
    {
        public UnderfootDemo demo;
        public Transform seedLight, beacon;
        public bool Visited { get; private set; }
        public bool Shrinking { get; private set; }
        public bool Near => DistanceSquared() < 2.3f * 2.3f;
        const float Entry = .45f, Rearm = .69f;
        bool latched;
        float elapsed, fromFraction;

        float DistanceSquared()
        {
            Vector3 offset = demo.player.transform.position - transform.position;
            return offset.x * offset.x + offset.z * offset.z;
        }

        void Update()
        {
            if (demo.settings.Paused) return;
            var player = demo.player;
            float distance = DistanceSquared();
            if (!Shrinking && distance > Rearm * Rearm) latched = false;
            if (!latched && distance <= Entry * Entry)
            {
                latched = Visited = true;
                if (player.Height > player.minHeight + .0001f)
                {
                    Shrinking = true;
                    elapsed = 0;
                    fromFraction = Mathf.Log(player.Height / player.minHeight) / Mathf.Log(player.maxHeight / player.minHeight);
                }
            }
            if (!Visited)
            {
                float bob = demo.settings.ReducedMotion ? 0 : .015f * Mathf.Sin(Time.time * 2);
                beacon.localPosition = Vector3.up * (.105f + bob);
            }
            else if (beacon.gameObject.activeSelf) beacon.gameObject.SetActive(false);
            if (!Shrinking) return;

            // The normal transition eases in log height. Reduced motion skips the travelling zoom.
            elapsed += Time.deltaTime;
            float t = demo.settings.ReducedMotion ? 1 : Mathf.Clamp01(elapsed / .95f);
            demo.ApplyHeightFraction(Mathf.SmoothStep(fromFraction, 0, t));
            float pulse = demo.settings.ReducedEffects ? 0 : Mathf.Sin(Mathf.PI * t);
            seedLight.localScale = Vector3.one * (.35f + .42f * pulse);
            if (t >= 1) CancelShrink();
        }

        // Once the slider takes over, it owns the rest of this visit.
        public void CancelShrink()
        {
            if (DistanceSquared() <= Entry * Entry) latched = true;
            Shrinking = false;
            seedLight.localScale = Vector3.one * .35f;
        }

        public void ResetHollow()
        {
            CancelShrink();
            latched = Visited = false;
            beacon.gameObject.SetActive(true);
        }
    }
}
